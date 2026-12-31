using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Meta;
using Gamebox.Plain;
using Gamebox.Tiles.Rules;
using Gamebox.UI;
using UnityEngine;
using VContainer;

namespace Gamebox.Tiles
{
    // The tile game's scene: the route, a level, the windows between them, and what all that costs and pays.
    public partial class TilesScreen : MonoBehaviour
    {
        const string SaveId = "tiles";

        [SerializeField] TilesAsset _asset;
        [SerializeField] RouteView _route;
        [SerializeField] LevelView _level;

        Windows _windows;
        Scenes _scenes;
        Signals _signals;
        Inventory _inventory;
        IRefill _lives;
        Rewards _rewards;
        Story _story;
        Toasts _toasts;
        SaveFile _save;
        CheatList _cheats;
        Clock _clock;
        TilesCareer _career;
        bool _playing; // the level is in front, not the route
        bool _ended; // it is over and has been shown
        bool _busy; // windows come one after another
        int _boosters; // used in this level, as far as the quests know

        // For TilesScreen.Cheats.cs, which a release build has not.
        partial void AddCheats();
        partial void RemoveCheats();
        partial void CheatsStarted();
        partial void CheatsFrame();
        partial void CheatsRead(TilesEvent e);
        partial void CheatsEnding();
        partial void CheatsBack(ref bool taken); // the back button was for them

        [Inject]
        public void Construct(Windows windows, Scenes scenes, SoundPlayer sounds, Haptics haptics, Signals signals, Inventory inventory, Refills refills, Boosters boosters, Rewards rewards,
            Story story, Toasts toasts, Settings settings, CheatList cheats, SaveFile save, Clock clock)
        {
            (_windows, _scenes, _signals, _inventory, _lives, _rewards, _story, _toasts, _save, _cheats, _clock) = (windows, scenes, signals, inventory, refills.Lives, rewards, story, toasts, save, cheats, clock);
            _asset.Config.Config.Validate();
            _career = new TilesCareer(_asset.Config.Config, Array.ConvertAll(_asset.Levels, l => l.Level), _asset.Letters.Letters, save.Part<TilesProgress>(SaveId), () => clock.Today, save.Changed);
            _level.Use(_asset.Look, sounds, haptics, settings, inventory, boosters, windows);
            _level.Ended += _ => _ended = true;
            _level.HomePressed += GoHome;
            _level.GiveUpPressed += () => Do(GiveUp);
            _level.Happened += Read;
            _route.Setup(_asset, _career, sounds, windows.Click);
            _route.HomePressed += GoHome;
            _route.SettingsPressed += () => Do(() => _windows.Show<SettingsWindow>());
            _route.MainPressed += () => Do(() => Main.Level > 0 ? Begin(Main.Level) : OpenLetter());
            _route.AlbumPressed += () => Do(OpenAlbum);
            _route.LetterPressed += () => Do(() => OpenLetter());
            _route.HouseTapped += level => Do(() => TapHouse(level));
            windows.BackPressed += GoBack;
            foreach (var clip in _asset.StarSounds.Concat(_asset.StepSounds).Append(_asset.AlbumStamp).Append(_asset.PageFull).Append(_asset.HouseOpen)) clip.LoadAudioData(); // or the first one comes late
            AddCheats();
            // A new player sees the first level at once.
            if (_career.Next == 1) Enter(_career.Play(1));
            else ShowRoute();
        }

        TilesConfig Config => _asset.Config.Config;
        TilesWordsAsset Words => _asset.Words;
        bool CanAct => !_busy && !_windows.AnyOpen && !_scenes.IsBusy;
        bool LetterIsOpen => _career.Letter is LetterState.New or LetterState.Waiting;

        // What the route's main button does. Level 0 = the letter.
        (string Text, int Level) Main =>
            _career.Waiting > 0 ? (string.Format(Words.GoOn, _career.Waiting), _career.Waiting)
            : _career.Next > 0 ? (string.Format(Words.Play, _career.Next), _career.Next)
            : LetterIsOpen ? (Words.Letter, 0)
            : (Words.CollectStars, LevelWithFewStars());

        int LevelWithFewStars()
        {
            for (int level = 1; level <= _career.Count; level++) if (_career[level].Stars < TileLevel.MostStars) return level;
            return _career.Count;
        }

        // One thing at a time, however fast the fingers are.
        void Do(Func<Task> work)
        {
            if (CanAct) Background.Run(Run(work));
        }

        async Task Run(Func<Task> work)
        {
            _busy = true;
            try { await work(); }
            finally { _busy = false; }
        }

        void Update()
        {
            if (_career == null) return;
            CheatsFrame();
            if (_playing && _ended) Do(AfterLevel);
        }

        void GoBack()
        {
            bool taken = false;
            CheatsBack(ref taken);
            if (!taken) GoHome();
        }

        // From a level by the pause window, from the route to the hub.
        void GoHome() => Do(_playing ? Pause : _scenes.OpenHub);

        // What is open waits. A new player has no route yet.
        async Task Pause()
        {
            var pause = await _windows.Show<PauseWindow>(w => w.Setup(Words.Pause, _career.Next == 1 ? null : Words.ToRoute));
            if (this == null) return;
            if (pause.Choice == PauseChoice.Leave) ShowRoute();
            else if (pause.Choice == PauseChoice.Games) await _scenes.OpenHub();
        }

        // ---- The route

        void ShowRoute()
        {
            _playing = false;
            _level.Close();
            _toasts.IsHeld = false;
            _route.SetShown(true);
            RefreshRoute();
            _route.PlacePostman();
        }

        void RefreshRoute() => _route.Refresh(Main.Text, AlbumWindow.NewPage(_career, _asset, _story) >= 0);

        Task TapHouse(int level)
        {
            if (_career.IsOpen(level)) return Begin(level);
            _toasts.Show(string.Format(Words.HouseLocked, level - 1));
            return Task.CompletedTask;
        }

        async Task OpenAlbum()
        {
            int page = AlbumWindow.NewPage(_career, _asset, _story);
            await _windows.Show<AlbumWindow>(w => w.Setup(_career, _asset, Mathf.Max(0, page)));
            if (this != null) RefreshRoute();
        }

        async Task OpenLetter(bool noLives = false)
        {
            if (_career.Letter == LetterState.Locked)
            {
                _toasts.Show(string.Format(Words.LetterLocked, Config.LetterOpensAfter));
                return;
            }
            var card = await _windows.Show<LetterWindow>(w => w.Setup(_career, _asset, noLives));
            if (this == null) return;
            if (card.Plays && LetterIsOpen) Enter(_career.PlayLetter());
            else RefreshRoute();
        }

        // A level of the route. What waits there has to end first, and a new try needs a life.
        async Task Begin(int level)
        {
            int waiting = _career.Waiting;
            if (waiting > 0 && waiting != level)
            {
                if (_career.WaitingCostsLife && _lives.Count <= 1) // giving it up would leave none to start with
                {
                    var stay = await _windows.Show<MessageWindow>(w => w.Setup(string.Format(Words.WaitingTitle, waiting), Words.WaitingLastLife, Words.GiveUpNo, Words.WaitingNo));
                    if (this != null && stay.Confirmed) Enter(_career.Play(waiting));
                    return;
                }
                if (_career.WaitingCostsLife)
                {
                    var ask = await _windows.Show<MessageWindow>(w => w.Setup(string.Format(Words.WaitingTitle, waiting), Words.WaitingText, Words.WaitingYes, Words.WaitingNo, mainIsNo: true));
                    if (this == null || !ask.Confirmed) return;
                }
                if (_career.Play(waiting).Result == Result.Won) // closed before its reward
                {
                    Enter(_career.Game);
                    return;
                }
                var end = End();
                if (!_playing) RefreshRoute();
                await ShowLost(end);
                if (this == null) return;
            }
            if (_career.Waiting != level && _lives.Count == 0)
            {
                await _windows.Show<NoLivesWindow>();
                if (this == null) return;
                if (_lives.Count == 0)
                {
                    if (LetterIsOpen) await OpenLetter(noLives: true);
                    return;
                }
            }
            Enter(_career.Play(level));
        }

        // ---- A level

        void Enter(TilesGame game)
        {
            (_playing, _boosters) = (true, game.Boosters);
            _toasts.IsHeld = true; // they would lie on the top bar
            _route.SetShown(false);
            _level.Open(_career, intro: !HasBegun(game));
            _ended = game.Result != Result.Playing; // the app was closed in the window after it: the same one comes again
            CheatsStarted();
        }

        void Read(TilesEvent e)
        {
            CheatsRead(e);
            if (e.Kind == TilesEventKind.Cleared) _signals.Send(SignalKind.BundleTied, SaveId);
            // Each use brings one or more of these; going on after a loss is a take out.
            Booster? used = e.Kind switch
            {
                TilesEventKind.Undone => Booster.Undo,
                TilesEventKind.PutOut => Booster.TakeOut,
                TilesEventKind.Shuffled => Booster.Shuffle,
                TilesEventKind.Cleared when e.Value == 0 => Booster.Magnet,
                _ => null,
            };
            if (used is not { } booster || _career.Game == null || _career.Game.Boosters <= _boosters) return;
            _boosters = _career.Game.Boosters;
            _signals.Send(SignalKind.BoosterUsed, _asset.Boosters[(int)booster].Id);
        }

        async Task GiveUp()
        {
            if (!_playing || _career.Game.Result != Result.Playing) return;
            if (HasBegun(_career.Game))
            {
                var ask = await _windows.Show<MessageWindow>(w => w.Setup(Words.GiveUpTitle, _career.IsLetter ? Words.GiveUpLetterText : Words.GiveUpText, Words.GiveUpYes, Words.GiveUpNo, mainIsNo: true));
                if (this == null || !ask.Confirmed) return;
            }
            await ShowLost(End());
            if (this != null) ShowRoute();
        }

        static bool HasBegun(TilesGame game) => game.Taps > 0 || game.Boosters > 0;

        async Task AfterLevel()
        {
            _ended = false;
            var game = _career.Game;
            if (game.Result == Result.Lost)
            {
                var full = await _windows.Show<ShelfFullWindow>(w => w.Setup(game, Words, _asset.Boosters[(int)Booster.TakeOut], _inventory, _career.IsLetter));
                if (this == null) return;
                if (full.WentOn)
                {
                    _save.ChangedUrgently();
                    _level.Continued();
                    return;
                }
                bool letter = _career.IsLetter;
                int level = _career.Level;
                await ShowLost(End());
                if (this == null) return;
                await Leave(!full.Again ? null : letter ? () => { if (LetterIsOpen) Enter(_career.PlayLetter()); return Task.CompletedTask; } : () => Begin(level));
                return;
            }
            if (game.Result != Result.Won) return;
            var end = End();
            _toasts.IsHeld = false; // the result has room for them
            var result = await _windows.Queue<TilesResultWindow>(w => w.Setup(end, ItemsOf(end), _career, _asset));
            if (this == null) return;
            if (end.Pages.Count > 0) await _windows.Queue<AlbumWindow>(w => w.Setup(_career, _asset, end.Pages[0]));
            if (this != null) await Leave(result.WantsNext && _career.Next > 0 ? () => Begin(_career.Next) : null);
        }

        // The level is over: on to another one, or to the route if there is none or the player cannot start it.
        async Task Leave(Func<Task> next)
        {
            _playing = false;
            if (next != null) await next();
            if (this != null && !_playing) ShowRoute();
        }

        // A lost level can fill a page of the album too.
        async Task ShowLost(LevelEnd end)
        {
            var items = ItemsOf(end);
            if (end.Coins > 0) items.Insert(0, new ItemAmount { Item = _asset.Coins, Count = end.Coins });
            if (items.Count > 0) await _windows.Queue<RewardWindow>(w => w.Setup(Words.PageFull, items));
        }

        List<ItemAmount> ItemsOf(LevelEnd end) => end.Items.ConvertAll(i => new ItemAmount { Item = _asset.Boosters[(int)i.Booster], Count = i.Count });

        string Reason => _career.IsLetter ? "a letter" : $"level {_career.Level}"; // for the log

        // Takes and gives everything in the same frame, before any window: closing the app loses nothing and pays nothing twice.
        LevelEnd End()
        {
            CheatsEnding();
            string reason = Reason;
            bool begun = HasBegun(_career.Game);
            var end = _career.End();
            if (end.TakesLife) _lives.TrySpend(1, reason);
            if (end.Coins > 0) _inventory.Add(_asset.Coins, end.Coins, reason);
            _rewards.Give(ItemsOf(end), reason);
            _save.ChangedUrgently();
            if (end.Won || begun) _signals.Send(end.Won ? SignalKind.LevelWon : SignalKind.LevelLost, SaveId);
            foreach (int _ in end.Pages) _signals.Send(SignalKind.PageFilled, SaveId);
            return end;
        }

        void OnDestroy()
        {
            RemoveCheats();
            if (_toasts != null) _toasts.IsHeld = false;
            if (_windows != null) _windows.BackPressed -= GoBack;
        }
    }
}
