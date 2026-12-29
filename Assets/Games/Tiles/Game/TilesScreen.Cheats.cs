#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using Gamebox.Cheats;
using Gamebox.Plain;
using Gamebox.Tiles.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Gamebox.Tiles
{
    // The tile game's cheats: its log on the left of a wide window, and what to do to a stamp on the right.
    public partial class TilesScreen
    {
        const string Owner = "Special Delivery";
        const float RobotPause = 0.25f; // seconds of game time between two taps
        const int NearlyFull = 6;

        readonly System.Random _random = new();
        readonly Robot[] _robots = { Robot.Careless, Robot.Average, Robot.Careful };
        readonly string[] _robotNames = { "careless", "average", "careful" };
        TilesLog _log;
        LogConsole _console;
        StateFile<SavedPile> _file;
        TilesMarks _marks;
        string _brushName; // what a click does to a stamp, null = it takes it as in the game
        Func<TilesGame, int, bool> _brush;
        Robot _robot = Robot.Careful;
        bool _autoplay, _endless, _lends;
        int[] _counts; // of the boosters, while they are endless
        bool[] _lent;
        float _robotWaits;

        TilesGame Game => _playing ? _career.Game : null;
        bool CanCheat => CanAct && Game != null;

        partial void AddCheats()
        {
            _log = new TilesLog(Config);
            _file = new StateFile<SavedPile>("tiles-pile.json", "pile", _log);
            (_counts, _lent) = (new int[_asset.Boosters.Length], new bool[_asset.Boosters.Length]);
            _marks = new GameObject("Marks").AddComponent<TilesMarks>();
            _marks.transform.SetParent(transform, false);
            _marks.Use(_level, _asset.Look.Faces);

            InLevel(CommonCheat.NewSeed, "Again, from a new seed", () => Enter(_career.Restart((uint)UnityEngine.Random.Range(1, int.MaxValue))));
            InLevel(CommonCheat.Restart, "Again, with the seed in the field", StartWithSeed);
            Own(CommonCheat.Seed, "Again, from the level's next seed", () => Enter(_career.RestartWithNextSeed()), "step");
            InLevel(CommonCheat.Win, "Win", () => Game.Win());
            InLevel(CommonCheat.Lose, "Lose", () => Game.Lose());
            _cheats.Add(Owner, CommonCheat.Next, "Next level", () => Jump(Game == null || _career.IsLetter ? Mathf.Max(1, _career.Next) : _career.Level % _career.Count + 1));
            InLevel(CommonCheat.Hint, "Show the next tap of the winning order", ShowHint);
            _cheats.Add(Owner, CommonCheat.Autoplay, "Autoplay", () => _autoplay = !_autoplay, () => _autoplay);
            _cheats.Add(Owner, CommonCheat.Level, "Today's letter", () => { if (CanAct) Enter(_career.JumpToLetter()); }, "forget");
            _cheats.Add(Owner, CommonCheat.More, "+1 of each booster", () => { foreach (var item in _asset.Boosters) _inventory.Add(item, 1); });
            _cheats.Add(Owner, CommonCheat.Endless, "Endless boosters", () => _endless = !_endless, () => _endless);
            _cheats.Add(Owner, CommonCheat.NoWaiting, "A new day, with its letter", () => MoveDays(1));
            _cheats.Add(Owner, CommonCheat.Runs, "A day back", () => MoveDays(-1), "day");

            InLevel(CommonCheat.Clear, "Clear the gold stamps", () => { if (!Game.ClearGold()) _log.Warning("No gold stamps are left"); });
            InLevel(CommonCheat.Shuffle, "Shuffle", () => Game.Shuffle());
            InLevel(CommonCheat.Bonus, "Magnet", () => Game.Magnet());
            _cheats.Add(Owner, CommonCheat.Reveal, "Show hidden faces", () => _marks.Faces = !_marks.Faces, () => _marks.Faces);
            Own(CommonCheat.Board, "Undo", () => Game.Undo(), "minus", Key.U);
            Own(CommonCheat.Board, $"Fill the shelf to {NearlyFull}", () => Game.Fill(NearlyFull), "plus", Key.F);
            Own(CommonCheat.Board, "Take stamps out of the shelf", () => Game.TakeOut(), "items");
            Own(CommonCheat.Board, "Express +1", () => Game.RaiseExpress(), "coins");
            _cheats.Add(Owner, CommonCheat.Board, "Show what lies beside a seal", () => _marks.Seals = !_marks.Seals, "quests", Key.None, () => _marks.Seals);
            _cheats.Add(Owner, CommonCheat.Board, "Show how many stamps lie on each", () => _marks.Counts = !_marks.Counts, "board", Key.None, () => _marks.Counts);
            InLevel(CommonCheat.Save, "Save the pile", () => _file.Save(new SavedPile { Level = _career.Level, IsLetter = _career.IsLetter, State = State }));
            _cheats.Add(Owner, CommonCheat.Load, "Load the saved pile, also of another level", () => { if (CanAct) _file.Load(saved => Enter(_career.Load(saved.IsLetter, saved.Level, saved.State))); });

            for (int i = 1; i <= _career.Count; i++)
            {
                int level = i;
                _cheats.AddChip(Owner, "Level: go to", $"{level}", () => Jump(level), () => _playing && !_career.IsLetter && _career.Level == level);
            }
            for (int i = 0; i < _robots.Length; i++)
            {
                var robot = _robots[i];
                _cheats.AddChip(Owner, "Autoplay as", _robotNames[i], () => _robot = robot, () => _robot == robot);
            }

            Town("All levels are open", () => _career.OpenAll(), "nolimit");
            Town("All stars", () => _career.OpenAll(3), "star");
            Town("Fill the next album page (pays after the next level)", () => _career.FillPage(Mathf.Max(0, Enumerable.Range(0, Words.Pages.Length).FirstOrDefault(p => !_career.IsPageFull(p)))), "board");
            Town("Forget the album", () => _career.ForgetAlbum(), "forget");
            Town("Forget the last rewarded letter", () => _career.ForgetLetter(), "clear");

            _console = new LogConsole(_cheats, Owner, _log, LogFlag.All, () => { if (Game != null) _log.Pile(Game); }, () => { if (Game != null) LogConsole.Save(_log, "tiles", _log.Export(Game)); });
            AddStamps();

            void InLevel(CommonCheat common, string name, Action run) => _cheats.Add(Owner, common, name, () => { if (CanCheat) run(); });
            void Own(string group, string name, Action run, string icon, Key key = Key.None) => _cheats.Add(Owner, group, name, () => { if (CanCheat) run(); }, icon, key);
            void Town(string name, Action run, string icon) => _cheats.Add(Owner, "Town", name, () => { run(); if (!_playing) RefreshRoute(); }, icon);
        }

        // What a click may do to a stamp: only beside the game.
        void AddStamps()
        {
            var sides = _cheats.Sides;
            var blockers = CheatSides.Section(sides.Game, "Click one, then a stamp");
            foreach (Blocker blocker in Enum.GetValues(typeof(Blocker)))
                sides.Chip(blockers, blocker == Blocker.None ? "no blocker" : $"{blocker}".ToLowerInvariant(), () => Pick($"{blocker}", (game, tile) => game.SetBlocker(tile, blocker)), () => _brushName == $"{blocker}");
            var faces = CheatSides.Section(sides.Game, "New face");
            for (int i = 0; i < _asset.Look.Faces.Length; i++)
            {
                int picture = i;
                string name = Config.Pictures[i];
                var button = sides.Add(faces, name, () => PickFace(picture), Key.None, () => _brushName == name);
                button.name = name;
                button.AddToClassList("piece");
                CheatSides.Box(button, "icon").style.backgroundImage = new StyleBackground(_asset.Look.Faces[i]);
            }
            sides.MoreKeys.Add(("Right click", "Copy the face of a stamp"));
            sides.MoreKeys.Add(("Esc", "Put the stamp away"));
        }

        partial void RemoveCheats()
        {
            if (_console == null) return;
            _cheats.Remove(Owner);
            _console.Dispose();
            _cheats.Sides.Game.Clear();
            _cheats.Sides.MoreKeys.Clear();
        }

        partial void CheatsStarted()
        {
            var game = _marks.Game = _career.Game; // at once: the view has the new pile already
            _log.Clear(_log.Time);
            _console.Frame();
            Hold(null, null);
            _log.Info($"{(_career.IsLetter ? "letter of day" : "level")} {_career.Level}, seed {game.Seed}");
            _cheats.Seed = $"{game.Seed}";
        }

        // The log reads all events of a frame at once, the view tells them one by one: at the first one.
        partial void CheatsRead(TilesEvent e)
        {
            // The shown tap is old.
            if (e.Kind is TilesEventKind.Took or TilesEventKind.Undone or TilesEventKind.PutOut or TilesEventKind.Shuffled && _console is { HasFramedLine: false, Framed: { Count: > 0 } }) _console.Frame();
            var game = _career.Game;
            if (game == null) return;
            if (game.Events.Count > 0 && e == game.Events[0]) _log.Read(game);
        }

        partial void CheatsEnding() => _log.End(_career.Game, _career.Level, _career.IsLetter ? 1 : _career[_career.Level].Losses + 1);

        // Escape or back only puts the stamp away.
        partial void CheatsBack(ref bool taken)
        {
            if (_brush == null) return;
            Hold(null, null);
            taken = true;
        }

        partial void CheatsFrame()
        {
            var sides = _cheats.Sides;
            _log.Time = Time.timeSinceLevelLoad;
            _console.Refresh();
            (_marks.Game, _marks.Frames) = (Game, _console.Framed);
            sides.KeepBetween((RectTransform)_route.transform);
            LendBoosters(_endless && Game != null && !_scenes.IsBusy);
            UseMouse(sides.IsOpen && sides.Fits && Game is { Result: Result.Playing });
            if (!_autoplay || !CanCheat || Game.Result != Result.Playing || (_robotWaits += Time.deltaTime) < RobotPause) return;
            _robotWaits = 0;
            Game.Tap(_robot.Choose(Game, _random));
        }

        // A held stamp blocks the level, so it goes away with the sides.
        void UseMouse(bool can)
        {
            if (!can && _brush != null) Hold(null, null);
            if (!can || !CanCheat || Mouse.current is not { } mouse) return;
            bool copies = mouse.rightButton.wasPressedThisFrame;
            if (!copies && (_brush == null || !mouse.leftButton.wasPressedThisFrame)) return;
            int tile = _level.TileAt(mouse.position.ReadValue());
            if (tile < 0) return;
            if (copies) HoldFace(Game.PictureOf(tile));
            else Change(tile);
        }

        // What is used comes back. An empty one gets one lent, because the game opens the shop there; it goes back with the switch or the level.
        // shortcut: an app that is killed in a level keeps what is lent, a switch in LevelView.UseBooster would lend nothing.
        void LendBoosters(bool on)
        {
            if (!on && !_lends) return;
            for (int i = 0; i < _counts.Length; i++)
            {
                var item = _asset.Boosters[i];
                if (!on)
                {
                    if (_lent[i]) _inventory.TryTakeBack(item, 1);
                    _lent[i] = false;
                    continue;
                }
                int count = _inventory.Count(item), used = _lends ? _counts[i] - count : 0;
                if (used > 0) _inventory.Add(item, used);
                else if (count == 0)
                {
                    _inventory.Add(item, 1);
                    _lent[i] = true;
                }
                _counts[i] = _inventory.Count(item);
            }
            _lends = on;
        }

        void MoveDays(int days)
        {
            _clock.Shift += TimeSpan.FromDays(days);
            if (!_playing) RefreshRoute();
        }

        void Jump(int level)
        {
            if (CanAct) Enter(_career.Jump(level));
        }

        void StartWithSeed()
        {
            if (uint.TryParse(_cheats.Seed, out uint seed) && seed > 0) Enter(_career.Restart(seed));
            else _log.Warning($"Bad seed '{_cheats.Seed}': it is a whole number from 1 to {uint.MaxValue}");
        }

        void ShowHint()
        {
            int tile = Game.Hint();
            if (tile < 0) { _log.Warning("The winning order was left: shuffle for a new one"); return; }
            _log.Hint(Game, tile);
            _console.Frame(new Cell(tile, 0));
        }

        // The same one again puts it down.
        void Pick(string name, Func<TilesGame, int, bool> brush)
        {
            if (_brushName == name) Hold(null, null);
            else Hold(name, brush);
        }

        void PickFace(int picture)
        {
            if (_brushName == Config.Pictures[picture]) Hold(null, null);
            else HoldFace(picture);
        }

        void HoldFace(int picture) => Hold(Config.Pictures[picture], (game, tile) => SetPicture(game, tile, picture));

        void Hold(string name, Func<TilesGame, int, bool> brush)
        {
            (_brushName, _brush) = (name, brush);
            _level.Blocked = brush != null;
        }

        void Change(int tile)
        {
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
    }
}
#endif
