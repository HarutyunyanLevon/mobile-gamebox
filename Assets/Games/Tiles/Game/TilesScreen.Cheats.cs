#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gamebox.Cheats;
using Gamebox.Meta;
using Gamebox.Plain;
using Gamebox.Tiles.Rules;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using VContainer;
using Background = Gamebox.Core.Background;

namespace Gamebox.Tiles
{
    // The tile game's cheats: its log on the left of a wide window, and what to do to a stamp on the right.
    public partial class TilesScreen
    {
        const string Owner = Id; // of the sheet
        const string NextSeed = "nextseed", LetterLevel = "letter", DayBack = "dayback", UndoTap = "undo", FillShelf = "fillshelf", TakeOut = "takeout", Express = "express", Seals = "seals", Counts = "counts",
            AutoplayAs = "autoplayas", OpenLevels = "openlevels", AllStars = "allstars", FillPage = "fillpage", ForgetAlbum = "forgetalbum", ForgetLetter = "forgetletter", BlockerBrush = "blocker", NoBlocker = "noblocker", FaceBrush = "face";
        const float RobotPause = 0.25f; // seconds of game time between two taps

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
        bool _autoplay;
        float _robotWaits;

        TilesGame Game => _playing ? _career.Game : null;
        bool CanCheat => CanAct && Game != null;

        partial void AddCheats()
        {
            _log = new TilesLog(Config);
            _file = new StateFile<SavedPile>("tiles-pile.json", "pile", _log);
            _marks = new GameObject("Marks").AddComponent<TilesMarks>();
            _marks.transform.SetParent(transform, false);
            _marks.Use(_level, _asset.Look.Faces);

            _cheats.Open(Owner, _log);
            InLevel(CommonCheat.NewSeed, () => Enter(_career.Restart((uint)UnityEngine.Random.Range(1, int.MaxValue))));
            InLevel(CommonCheat.Restart, StartWithSeed);
            InLevel(NextSeed, () => Enter(_career.RestartWithNextSeed()));
            InLevel(CommonCheat.Win, () => Game.Win());
            InLevel(CommonCheat.Lose, () => Game.Lose());
            _cheats.Bind(Owner, CommonCheat.Next, () => Jump(Game == null || _career.IsLetter ? Mathf.Max(1, _career.Next) : _career.Level % _career.Count + 1));
            InLevel(CommonCheat.Hint, ShowHint);
            _cheats.Bind(Owner, CommonCheat.Autoplay, () => _autoplay = !_autoplay, () => _autoplay);
            _cheats.Bind(Owner, LetterLevel, () => { if (CanAct) Enter(_career.JumpToLetter()); }, () => _playing && _career.IsLetter);
            _cheats.BindAmount(Owner, CommonCheat.More, n => { if (n > 0) foreach (var item in _asset.Boosters) _boosters.Give(item, n, CheatList.Reason); });
            _cheats.Bind(Owner, CommonCheat.Endless, () => _level.HasFreeBoosters = !_level.HasFreeBoosters, () => _level.HasFreeBoosters);
            _cheats.Bind(Owner, CommonCheat.NoWaiting, () => MoveDays(1));
            _cheats.Bind(Owner, DayBack, () => MoveDays(-1));

            InLevel(CommonCheat.Clear, () => { if (!Game.ClearGold()) _log.Warning("No gold stamps are left"); });
            InLevel(CommonCheat.Shuffle, () => Game.Shuffle());
            InLevel(CommonCheat.Bonus, () => Game.Magnet());
            _cheats.Bind(Owner, CommonCheat.Reveal, () => _marks.Faces = !_marks.Faces, () => _marks.Faces);
            InLevel(UndoTap, () => Game.Undo());
            _cheats.BindAmount(Owner, FillShelf, n => { if (CanCheat) Game.Fill(n); });
            InLevel(TakeOut, () => Game.TakeOut());
            InLevel(Express, () => Game.RaiseExpress());
            _cheats.Bind(Owner, Seals, () => _marks.Seals = !_marks.Seals, () => _marks.Seals);
            _cheats.Bind(Owner, Counts, () => _marks.Counts = !_marks.Counts, () => _marks.Counts);
            InLevel(CommonCheat.Save, () => _file.Save(new SavedPile { Level = _career.Level, IsLetter = _career.IsLetter, State = State }));
            _cheats.Bind(Owner, CommonCheat.Load, () => { if (CanAct) _file.Load(saved => Enter(_career.Load(saved.IsLetter, saved.Level, saved.State))); });
            _cheats.BindChoices(Owner, CommonCheat.Level, () => Enumerable.Range(1, _career.Count).Select(level => new CheatList.Choice($"{level}", () => Jump(level), () => _playing && !_career.IsLetter && _career.Level == level)));
            _cheats.BindChoices(Owner, CommonCheat.Window, SampleWindows);
            _cheats.BindChoices(Owner, AutoplayAs, () => _robots.Select((robot, i) => new CheatList.Choice(_robotNames[i], () => _robot = robot, () => _robot == robot)));

            Town(OpenLevels, () => _career.OpenAll());
            Town(AllStars, () => _career.OpenAll(3));
            Town(FillPage, () => _career.FillPage(Mathf.Max(0, Enumerable.Range(0, Words.Pages.Length).FirstOrDefault(p => !_career.IsPageFull(p)))));
            Town(ForgetAlbum, () => _career.ForgetAlbum());
            Town(ForgetLetter, () => _career.ForgetLetter());

            if (_cheats.Sides == null) return;
            _console = new LogConsole(_cheats, Owner, () => { if (Game != null) _log.Pile(Game); }, () => Game == null ? null : _log.Export(Game));
            AddStamps();

            void InLevel(string id, Action run) => _cheats.Bind(Owner, id, () => { if (CanCheat) run(); });
            void Town(string id, Action run) => _cheats.Bind(Owner, id, () => { run(); if (!_playing) RefreshRoute(); });
        }

        // With a career of their own, that nobody saves.
        IEnumerable<CheatList.Choice> SampleWindows()
        {
            yield return Sample<TilesResultWindow>((w, career) =>
            {
                career.Play(1).Win();
                var end = career.End();
                w.Setup(end, ItemsOf(end), career, _asset);
            });
            yield return Sample<ShelfFullWindow>((w, career) =>
            {
                var game = career.Jump(1);
                game.Lose();
                w.Setup(game, Words, _asset.Boosters[(int)Booster.TakeOut], false, false, "");
            });
            yield return Sample<LetterWindow>((w, career) =>
            {
                career.OpenAll();
                w.Setup(career, _asset, false);
            });
            yield return Sample<AlbumWindow>((w, career) =>
            {
                career.FillPage(0);
                w.Setup(career, _asset, 0);
            });

            CheatList.Choice Sample<T>(Action<T, TilesCareer> setup) where T : Gamebox.UI.Window => new(typeof(T).Name, () => Background.Run(_windows.ShowSample<T>((w, samples) =>
                setup(w, new TilesCareer(Config, Array.ConvertAll(_asset.Levels, l => l.Level), _asset.Letters.Letters, new TilesProgress(), new TilesRecords(samples.Resolve<Progress>(), _asset.Levels), () => _clock.Today)))));
        }

        // What a click may do to a stamp: only beside the game.
        void AddStamps()
        {
            var sides = _cheats.Sides;
            var blockers = CheatSides.Section(sides.Game, _cheats.NameOf(Owner, BlockerBrush));
            foreach (Blocker blocker in Enum.GetValues(typeof(Blocker)))
                sides.Chip(blockers, blocker == Blocker.None ? _cheats.NameOf(Owner, NoBlocker) : $"{blocker}".ToLowerInvariant(), () => Pick($"{blocker}", (game, tile) => game.SetBlocker(tile, blocker)), () => _brushName == $"{blocker}");
            var faces = CheatSides.Section(sides.Game, _cheats.NameOf(Owner, FaceBrush));
            for (int i = 0; i < _asset.Look.Faces.Length; i++)
            {
                int picture = i;
                string name = Config.Pictures[i];
                var button = sides.Add(faces, name, () => PickFace(picture), () => _brushName == name);
                button.name = name;
                button.AddToClassList("piece");
                CheatSides.Box(button, "icon").style.backgroundImage = new StyleBackground(_asset.Look.Faces[i]);
            }
        }

        partial void RemoveCheats()
        {
            _cheats?.Remove(Owner);
            if (_console == null) return;
            _console.Dispose();
            _cheats.Sides.Game.Clear();
        }

        partial void CheatsStarted()
        {
            var game = _marks.Game = _career.Game; // at once: the view has the new pile already
            _log.Clear(_log.Time);
            _console?.Frame();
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
            _log.Time = Time.timeSinceLevelLoad;
            _marks.Game = Game;
            if (_console != null)
            {
                var sides = _cheats.Sides;
                _console.Refresh();
                _marks.Frames = _console.Framed;
                sides.KeepBetween((RectTransform)_route.transform);
                UseMouse(sides.IsOpen && sides.Fits && Game is { Result: Result.Playing });
            }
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
            _console?.Frame(new Cell(tile, 0));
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

        TilesState State => _save.Part<TilesProgress>(Id) is var all && _career.IsLetter ? all.Letter.Game : all.Route.Game;
    }
}
#endif
