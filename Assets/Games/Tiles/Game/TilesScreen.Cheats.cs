#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Plain;
using Gamebox.Tiles.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Gamebox.Tiles
{
    // The tile game's cheats: its log on the left of a wide window; seeds, levels and what to do to a stamp on the right.
    public partial class TilesScreen
    {
        const string LevelCheats = "Level", PileCheats = "Pile", TownCheats = "Special Delivery";
        const float RobotPause = 0.25f; // seconds of game time between two taps
        const float PhoneWidth = 1080; // of the canvas
        const int NearlyFull = 6;

        readonly System.Random _random = new();
        readonly Robot[] _robots = { Robot.Careless, Robot.Average, Robot.Careful };
        readonly string[] _robotNames = { "careless", "average", "careful" };
        TilesLog _log;
        LogConsole _console;
        CheatSides _sides;
        TextField _seedField;
        TilesMarks _marks;
        string _brushName; // what a click does to a stamp, null = it takes it as in the game
        Func<TilesGame, int, bool> _brush;
        Robot _robot = Robot.Careful;
        bool _autoplay, _endless;
        float _robotWaits;

        static string PileFile => Path.Combine(SaveFile.Folder, "tiles-pile.json");

        TilesGame Game => _playing ? _career.Game : null;
        bool CanCheat => CanAct && Game != null;

        partial void AddCheats()
        {
            _log = new TilesLog(Config);
            _marks = new GameObject("Marks").AddComponent<TilesMarks>();
            _marks.transform.SetParent(transform, false);
            _marks.Use(_level, _asset.Look.Faces);
            Add(LevelCheats, "Win", () => Game.Win(), "win", Key.W);
            Add(LevelCheats, "Lose", () => Game.Lose(), "lose", Key.E);
            _cheats.Add(LevelCheats, "Next level", () => Jump(Game == null || _career.IsLetter ? Mathf.Max(1, _career.Next) : _career.Level % _career.Count + 1), "more", Key.N);
            Add(LevelCheats, "Again, from the level's next seed", () => Enter(_career.RestartWithNextSeed()), "restart", Key.R);
            Add(LevelCheats, "Again, from a new seed", () => Enter(_career.Restart((uint)UnityEngine.Random.Range(1, int.MaxValue))), "generate", Key.G);
            _cheats.Add(LevelCheats, "Today's letter", () => { if (CanAct) Enter(_career.JumpToLetter()); }, "quests");
            _cheats.Add(LevelCheats, "Clock -1 day", () => { _clock.Shift -= TimeSpan.FromDays(1); if (!_playing) RefreshRoute(); }, "day");
            _cheats.Add(LevelCheats, "Autoplay", () => _autoplay = !_autoplay, "auto", Key.A, () => _autoplay);

            Add(PileCheats, "Undo", () => Game.Undo(), "minus", Key.U);
            Add(PileCheats, "Take stamps out of the shelf", () => Game.TakeOut(), "items", Key.T);
            Add(PileCheats, "Shuffle", () => Game.Shuffle(), "reshuffle", Key.S);
            Add(PileCheats, "Magnet", () => Game.Magnet(), "star", Key.B);
            _cheats.Add(PileCheats, "Endless boosters", () => _endless = !_endless, "nolimit", Key.None, () => _endless);
            Add(PileCheats, "Clear the gold stamps", () => { if (!Game.ClearGold()) _log.Warning("No gold stamps are left"); }, "coins", Key.Y);
            Add(PileCheats, "Express +1", () => Game.RaiseExpress(), "plus", Key.X);
            Add(PileCheats, $"Fill the shelf to {NearlyFull}", () => Game.Fill(NearlyFull), "limit", Key.F);
            Add(PileCheats, "Next tap of the winning order", Hint, "hint", Key.H);
            _cheats.Add(PileCheats, "Show hidden faces", () => _marks.Faces = !_marks.Faces, "board", Key.V, () => _marks.Faces);
            _cheats.Add(PileCheats, "Show how many stamps lie on each", () => _marks.Counts = !_marks.Counts, "items", Key.None, () => _marks.Counts);
            _cheats.Add(PileCheats, "Show what lies beside a seal", () => _marks.Seals = !_marks.Seals, "destroy", Key.O, () => _marks.Seals);
            Add(PileCheats, "Save the pile", SavePile, "save", Key.K);
            Add(PileCheats, "Load the saved pile", LoadPile, "load", Key.L);

            Town("All levels are open", () => _career.OpenAll(), "nolimit");
            Town("All stars", () => _career.OpenAll(3), "star");
            Town("Fill the next album page (pays after the next level)", () => _career.FillPage(Mathf.Max(0, Enumerable.Range(0, Words.Pages.Length).FirstOrDefault(p => !_career.IsPageFull(p)))), "board");
            Town("Forget the album", () => _career.ForgetAlbum(), "forget");
            Town("Forget the last rewarded letter", () => _career.ForgetLetter(), "clear");

            _sides = _cheats.Sides;
            if (_sides == null) return;
            _console = new LogConsole(_sides, _log, LogFlag.All, () => { if (Game != null) _log.Pile(Game); }, () => _log.Clear(), () => { if (Game != null) LogConsole.Save(_log, "tiles", _log.Export(Game)); });
            var seed = CheatSides.Section(_sides.Game, "Seed");
            _seedField = new TextField { isDelayed = true };
            _seedField.AddToClassList("seed");
            seed.Add(_seedField);
            _sides.Icon(seed, "restart", "Again, with the seed in the field", StartWithSeed);
            var levels = CheatSides.Section(_sides.Game, "Level");
            for (int i = 1; i <= _career.Count; i++)
            {
                int level = i;
                Chip(levels, $"{level}", () => Jump(level), () => _playing && !_career.IsLetter && _career.Level == level);
            }
            var robots = CheatSides.Section(_sides.Game, "Autoplay as");
            for (int i = 0; i < _robots.Length; i++)
            {
                var robot = _robots[i];
                Chip(robots, _robotNames[i], () => _robot = robot, () => _robot == robot);
            }
            var stamp = CheatSides.Section(_sides.Game, "Click one, then a stamp");
            foreach (Blocker blocker in Enum.GetValues(typeof(Blocker))) Chip(stamp, blocker == Blocker.None ? "no blocker" : $"{blocker}".ToLowerInvariant(), () => Hold($"{blocker}", (game, tile) => game.SetBlocker(tile, blocker)), () => _brushName == $"{blocker}");
            var faces = CheatSides.Section(_sides.Game, "New face");
            for (int i = 0; i < _asset.Look.Faces.Length; i++)
            {
                int picture = i;
                string name = Config.Pictures[i];
                var button = _sides.Add(faces, name, () => Hold(name, (game, tile) => SetPicture(game, tile, picture)), Key.None, () => _brushName == name);
                button.AddToClassList("piece");
                CheatSides.Box(button, "icon").style.backgroundImage = new StyleBackground(_asset.Look.Faces[i]);
            }

            void Add(string group, string name, Action run, string icon, Key key) => _cheats.Add(group, name, () => { if (CanCheat) run(); }, icon, key);
            void Town(string name, Action run, string icon) => _cheats.Add(TownCheats, name, () => { run(); if (!_playing) RefreshRoute(); }, icon);

            void Chip(VisualElement row, string name, Action run, Func<bool> isOn)
            {
                var chip = _sides.Add(row, name, run, Key.None, isOn);
                (chip.name, chip.text) = (name, name);
                chip.AddToClassList("chip");
            }
        }

        partial void RemoveCheats()
        {
            foreach (string group in new[] { LevelCheats, PileCheats, TownCheats }) _cheats?.Remove(group);
            if (_sides == null) return;
            _console.Dispose();
            _sides.Game.Clear();
        }

        partial void CheatsStarted()
        {
            var game = _marks.Game = _career.Game; // at once: the view has the new pile already
            _log.Clear();
            _console?.Frame();
            Hold(null, null);
            _log.Info($"{(_career.IsLetter ? "letter of day" : "level")} {_career.Level}, seed {game.Seed}");
            _seedField?.SetValueWithoutNotify($"{game.Seed}");
        }

        // The log reads all events of a frame at once, the view tells them one by one: at the first one.
        partial void CheatsRead(TilesEvent e)
        {
            var game = _career.Game;
            if (game == null) return;
            if (game.Events.Count > 0 && e == game.Events[0]) _log.Read(game);
        }

        partial void CheatsEnding() => _log.End(_career.Game, _career.Level, _career.IsLetter ? 1 : _career[_career.Level].Losses + 1);

        partial void CheatsFrame()
        {
            _log.Time = Time.timeSinceLevelLoad;
            _console?.Refresh();
            _marks.Game = Game;
            if (_console != null) _marks.Frames = _console.Framed;
            if (_brush != null && CanCheat && Mouse.current is { leftButton: { wasPressedThisFrame: true } } mouse) Change(_level.TileAt(mouse.position.ReadValue()));
            KeepBetweenSides();
            if (_endless && CanCheat) foreach (var item in _asset.Boosters) if (_inventory.Count(item) == 0) _inventory.Add(item, 1);
            if (!_autoplay || !CanCheat || Game.Result != Result.Playing || (_robotWaits += Time.deltaTime) < RobotPause) return;
            _robotWaits = 0;
            Game.Tap(_robot.Choose(Game, _random));
        }

        // The route of a wide window reaches under the open sides, so it gets the width of a phone.
        void KeepBetweenSides()
        {
            var route = (RectTransform)_route.transform;
            float edge = _sides != null && _sides.IsOpen && _sides.Fits ? 0.5f : 0;
            if (route.anchorMin.x == edge) return;
            (route.anchorMin, route.anchorMax) = (new Vector2(edge, 0), new Vector2(1 - edge, 1));
            route.sizeDelta = new Vector2(edge > 0 ? PhoneWidth : 0, 0);
        }

        void Jump(int level)
        {
            if (CanAct) Enter(_career.Jump(level));
        }

        void StartWithSeed()
        {
            if (!CanCheat) return;
            if (uint.TryParse(_seedField.value, out uint seed) && seed > 0) Enter(_career.Restart(seed));
            else _log.Warning($"Bad seed '{_seedField.value}': it is a whole number from 1 to {uint.MaxValue}");
        }

        void Hint()
        {
            int tile = Game.Hint();
            if (tile >= 0) Game.Tap(tile);
            else _log.Warning("The winning order was left: shuffle for a new one");
        }

        // The same one again puts it down.
        void Hold(string name, Func<TilesGame, int, bool> brush)
        {
            (_brushName, _brush) = _brushName == name ? (null, null) : (name, brush);
            _level.Blocked = _brush != null;
        }

        void Change(int tile)
        {
            if (tile < 0) return;
            if (_brush(Game, tile)) _log.Info($"Stamp {tile}: {_brushName}", LogFlag.Pile, new Cell(tile, 0));
            else _log.Warning($"Stamp {tile} cannot be changed like that");
        }

        static bool SetPicture(TilesGame game, int tile, int picture)
        {
            for (int other = 0; other < game.Pile.Count; other++)
                if (game.PictureOf(other) == picture) return game.SetKind(tile, game.KindOf(other));
            return false; // not in this level
        }

        [Serializable]
        class SavedPile
        {
            public int Level;
            public bool IsLetter;
            public TilesState State;
        }

        TilesState State => _save.Part<TilesProgress>(SaveId) is var all && _career.IsLetter ? all.Letter.Game : all.Route.Game;

        void SavePile()
        {
            File.WriteAllText(PileFile, JsonUtility.ToJson(new SavedPile { Level = _career.Level, IsLetter = _career.IsLetter, State = State }, true));
            _log.Info($"Pile saved to {PileFile}");
        }

        void LoadPile()
        {
            try
            {
                if (!File.Exists(PileFile)) { _log.Warning("No pile is saved yet"); return; }
                var saved = JsonUtility.FromJson<SavedPile>(File.ReadAllText(PileFile));
                if (saved.IsLetter != _career.IsLetter || saved.Level != _career.Level) _log.Warning($"The saved pile is of {(saved.IsLetter ? "the letter of day" : "level")} {saved.Level}: open that first");
                else Enter(_career.Load(saved.State));
            }
            catch (Exception e) when (e is IOException or ArgumentException) { _log.Error($"The saved pile cannot be loaded: {e.Message}"); }
        }
    }
}
#endif
