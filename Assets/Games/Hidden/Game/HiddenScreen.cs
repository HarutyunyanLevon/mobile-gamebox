using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Hidden.Rules;
using Gamebox.Meta;
using Gamebox.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using VContainer;

namespace Gamebox.Hidden
{
    // The lost property office: the station screen, a visit, and the way between them. Each frame it reads what happened and shows it.
    public partial class HiddenScreen : MonoBehaviour
    {
        const string SaveId = "hidden", KindLesson = "hidden.kind.", EveningLesson = "hidden.evening";
        const float LongestFrame = 0.1f, FirstTimeStay = 5; // seconds

        [SerializeField] HiddenAsset _asset;
        [SerializeField] StationView _station;
        [SerializeField] VisitView _view;
        [SerializeField] StationSound _loop;

        readonly SceneLoader _loader = new();
        Windows _windows;
        Scenes _scenes;
        Signals _signals;
        Inventory _inventory;
        SaveFile _save;
        IRefill _sniffs;
        Rewards _rewards;
        Story _story;
        Progress _progress;
        Toasts _toasts;
        CheatList _cheats;
        HiddenGame _game;
        Lessons _lessons;
        SceneAsset _pictures; // null while they load
        string _scene; // the chosen one
        bool _busy; // something is shown that must end first
        bool _stale; // the station shows something old
        int _ranks, _rankCoins; // new ones that the player has not been told about

        // For HiddenScreen.Cheats.cs, which a release build has not.
        partial void AddCheats();
        partial void RemoveCheats();
        partial void CheatsStarted();
        partial void CheatsFrame(float dt); // of play
        partial void CheatsRead(); // the events, before they are cleared
        partial void CheatsWish(int slot, PointerEventData.InputButton button, ref bool taken);

        [Inject]
        public void Construct(Windows windows, Scenes scenes, SoundPlayer sounds, Haptics haptics, Signals signals, Inventory inventory, Refills refills,
            Rewards rewards, Story story, Progress progress, Toasts toasts, CheatList cheats, SaveFile save, Clock clock, Settings settings)
        {
            (_windows, _scenes, _signals, _inventory, _rewards, _save) = (windows, scenes, signals, inventory, rewards, save);
            (_story, _progress, _toasts, _cheats) = (story, progress, toasts, cheats);
            _sniffs = refills.Of(_asset.Sniffs);
            var config = _asset.Config.Config;
            config.Validate();
            _game = new HiddenGame(config, _asset.Scenes, save.Part<HiddenState>(SaveId), new Purse(inventory, _asset.Coins), _sniffs, () => clock.UtcNow.ToLocalTime(), (uint)UnityEngine.Random.Range(1, int.MaxValue), save.Changed);
            _loop.Use(settings);
            _view.Setup(_asset, _game, sounds, haptics, settings, rewards);
            _lessons = new Lessons(_game, _asset.Words, _view, story);
            _view.PauseTapped += () => Background.Run(Pause());
            _view.WishTapped += TapWish;
            _station.Setup(_asset, _game, () => Background.Run(Play()), Rush, () => Background.Run(Repair()), () => { if (CanChoose) Background.Run(scenes.OpenHub()); }, OpenSettings, Pick);
            _station.Covers += () => _view.SetShown(false);
            _view.SetShown(false);
            inventory.Changed += CoinsChanged;
            windows.BackPressed += Back;
            SetTales();
            AddCheats();
            Choose(_game.LastScene);
        }

        // What the story cheats can tell here.
        void SetTales()
        {
            var words = _asset.Words;
            var tales = new List<Story.Tale>();
            foreach (var lesson in words.Lessons) tales.Add(new(Lessons.IdOf(lesson.Of), lesson.Text));
            foreach (var kind in words.Kinds)
                if (kind.FirstTime != "") tales.Add(new(KindLesson + kind.Of, kind.FirstTime));
            tales.Add(new(EveningLesson, words.FirstEvening));
            _story.SetTales(tales.ToArray());
        }

        void TellRank() => _progress.Tell(SaveId, _game.RankOf(_scene)); // for the hub

        bool CanPlay => !_windows.AnyOpen && !_station.IsOpen && !_busy && !_scenes.IsBusy;
        bool CanChoose => !_windows.AnyOpen && _station.IsOpen && !_busy && !_scenes.IsBusy;

        void CoinsChanged(ItemAsset _) => _stale = true;

        void Back()
        {
            if (_busy || _scenes.IsBusy) return;
            Background.Run(_station.IsOpen ? _scenes.OpenHub() : Pause());
        }

        void Update()
        {
            if (_game == null) return;
            float dt = Mathf.Min(Time.deltaTime, LongestFrame);
            if (CanPlay) _game.Tick(dt);
            CheatsFrame(CanPlay ? dt : 0);
            ReadEvents();
            if (_stale && _station.IsOpen) RefreshStation();
            if (_station.IsOpen && !_busy) return;
            _view.Tick(CanPlay);
            _lessons.Tick(CanPlay);
        }

        // ---- The station

        void OpenSettings() { if (CanChoose) Background.Run(_windows.Show<SettingsWindow>()); }

        void Pick(HiddenAsset.Place place)
        {
            if (!CanChoose) return;
            if (place.Data != null && _game.IsOpen(place.Data.Data.name)) Choose(place.Data.Data.name);
            else Background.Run(_windows.Show<MessageWindow>(w => w.Setup(place.Title, _asset.Words.ClosedPlace)));
        }

        void Choose(string scene)
        {
            _scene = scene;
            TellRank();
            Background.Run(Load());
        }

        async Task Load()
        {
            var pictures = _asset.PlaceOf(_scene).Pictures;
            if (!_loader.Holds(pictures))
            {
                _view.Clear();
                _pictures = null;
            }
            RefreshStation();
            var loaded = await _loader.Load(pictures);
            if (this == null || !_loader.Holds(pictures)) return;
            _pictures = loaded;
            RefreshStation();
        }

        void RefreshStation()
        {
            _stale = false;
            _station.ShowLoading(_pictures == null);
            _station.Refresh(_scene, _pictures);
        }

        async Task Play()
        {
            if (!CanChoose || _pictures == null) return;
            if (_game.Saved is { } saved && saved.Scene != _scene)
            {
                var ask = await _windows.Show<MessageWindow>(w => w.Setup(_asset.Words.StartHere, _asset.PlaceOf(saved.Scene).Title));
                if (this == null || !ask.Confirmed) return;
            }
            if (_game.Start(_scene)) EnterVisit();
        }

        void Rush()
        {
            if (!CanChoose || _pictures == null) return;
            if (!_game.StartRush(_scene)) { _toasts.Show(string.Format(_asset.Words.RushClosed, _game.Config.RushFromRank)); return; }
            EnterVisit();
            _view.Say(_game.Visit.Passengers[0], _asset.Words.RushStart, 0);
        }

        // The coins are taken when the player sees what for.
        async Task Repair()
        {
            if (!CanChoose || _pictures == null || _game.NextRepair(_scene) is not { } next) return;
            if (_game.Coins < next.Price) { _toasts.Show(string.Format(_asset.Words.CoinsMissing, next.Price - _game.Coins)); return; }
            var look = _asset.Look;
            _busy = _toasts.IsHeld = true;
            try
            {
                _view.ShowAtRest(_game.SceneOf(_scene), _pictures, next.Name);
                _station.SetOpen(false);
                await Awaitable.WaitForSecondsAsync(look.RepairLook, destroyCancellationToken);
                for (int i = 0; i < look.Knocks; i++)
                {
                    _view.Knock(next.Name, i);
                    await Awaitable.WaitForSecondsAsync(look.KnockEvery, destroyCancellationToken);
                }
                if (_game.TryRepair(_scene)) await Awaitable.WaitForSecondsAsync(look.RepairStay, destroyCancellationToken);
            }
            finally
            {
                _busy = _toasts.IsHeld = false;
                if (this != null) ShowStation();
            }
        }

        void ShowStation()
        {
            _lessons.Stop();
            _loop.Play(null);
            _station.SetOpen(true);
            _toasts.IsHeld = false;
            RefreshStation();
        }

        // ---- A visit

        void EnterVisit()
        {
            var visit = _game.Visit;
            _view.Enter(_pictures);
            _station.SetOpen(false);
            _toasts.IsHeld = true; // they would lie on the pause button and the passengers; the result and the station have room
            _loop.Play(visit.Evening ? _asset.Sounds.Evening : _asset.Sounds.Day);
            if (!visit.Tutorial && !visit.Rush)
            {
                FirstTime(EveningLesson, visit.Evening ? _asset.Words.FirstEvening : null);
                FirstTime(KindLesson + visit.Kind, _asset.Words.Of(visit.Kind).FirstTime);
            }
            CheatsStarted();
        }

        void FirstTime(string id, string text)
        {
            if (string.IsNullOrEmpty(text) || !_story.IsNew(id)) return;
            _story.MarkSeen(id);
            _view.Say(_game.Visit.Passengers[0], text, FirstTimeStay, after: true);
        }

        void TapWish(int slot, PointerEventData.InputButton button)
        {
            if (!CanPlay) return;
            bool taken = false;
            CheatsWish(slot, button, ref taken);
            if (!taken && button == PointerEventData.InputButton.Left) _game.Choose(slot);
        }

        async Task Pause()
        {
            if (!CanPlay || !_game.IsPlaying) return;
            var words = _asset.Words;
            var pause = await _windows.Show<PauseWindow>(w => w.Setup(_game.Visit.Rush ? words.PauseRush : words.Pause, words.ToStation));
            if (this == null || pause.Choice == PauseChoice.GoOn) return;
            _game.Leave();
            ShowStation();
            if (pause.Choice == PauseChoice.Games) await _scenes.OpenHub();
        }

        void ReadEvents()
        {
            if (_game.Events.Count == 0) return;
            for (int i = 0; i < _game.Events.Count; i++) // telling the signals may add coins, never events
            {
                var e = _game.Events[i];
                _view.Read(e);
                _lessons.Read(e);
                Read(e);
            }
            CheatsRead();
            _game.Events.Clear();
            _stale = true;
        }

        void Read(HiddenEvent e)
        {
            switch (e)
            {
                case Found f:
                    _save.ChangedUrgently();
                    if (_game.Visit.Rush) _view.StopKeeping();
                    var thing = _game.SceneOf(_game.Visit.Scene).ThingOf(f.Thing);
                    _signals.Send(SignalKind.ThingFound, string.IsNullOrEmpty(thing.family) ? thing.name : thing.family);
                    break;
                case VisitFinished f:
                    _signals.Send(SignalKind.VisitFinished, f.Visit.Kind.ToString());
                    Background.Run(End(w => w.Setup(f, _game, _asset)));
                    break;
                case RushFinished r: Background.Run(End(w => w.Setup(r, _asset))); break;
                case RankUp r:
                    TellRank();
                    if (_busy) (_ranks, _rankCoins) = (_ranks + 1, _rankCoins + r.Coins); // not by a cheat
                    break;
                case Repaired r when !_station.IsOpen:
                    _view.Repair(r.Repair, _asset.PlaceOf(r.Scene).Repairs[Array.IndexOf(_game.SceneOf(r.Scene).repairs, r.Repair)]);
                    if (r.Repair == _asset.Sounds.CuckooRepair) Background.Run(CallCuckoo(r.Repair));
                    break;
            }
        }

        // The last thing still flies, then the result, then what a new rank brings.
        async Task End(Action<VisitWindow> setup)
        {
            _busy = true;
            bool next = false;
            try
            {
                await Awaitable.WaitForSecondsAsync(_view.EndTime(_game.Visit.Rush), destroyCancellationToken);
                _toasts.IsHeld = false;
                if (_scenes.IsBusy) return; // a cheat goes elsewhere
                next = (await _windows.Queue(setup)).WantsNext;
                if (this == null || _ranks == 0) return;
                int opens = _game.RankOf(_scene) - 2; // the first text is for rank 2
                _view.Play(_asset.Sounds.Rank);
                var coins = new[] { new ItemAmount { Item = _asset.Coins, Count = _rankCoins } };
                await _rewards.Show(string.Format(_asset.Words.NewRank, _game.RankOf(_scene)), coins); // the rules have paid them
                if (this != null && opens < _asset.Words.RankOpens.Length) _toasts.Show(_asset.Words.RankOpens[opens]);
            }
            finally
            {
                (_busy, _ranks, _rankCoins) = (false, 0, 0);
                if (this != null)
                {
                    _game.Leave();
                    if (next && _game.Start(_scene)) EnterVisit();
                    else ShowStation();
                }
            }
        }

        async Task CallCuckoo(string repair)
        {
            await Awaitable.WaitForSecondsAsync(_asset.Look.CuckooAfter, destroyCancellationToken);
            _view.Cuckoo(repair);
        }

        void OnDestroy()
        {
            RemoveCheats();
            if (_toasts != null) _toasts.IsHeld = false;
            if (_inventory != null) _inventory.Changed -= CoinsChanged;
            if (_windows != null) _windows.BackPressed -= Back;
            _loader.Release();
            if (_story == null) return;
            _story.StopTeaching();
            _story.SetTales();
        }
    }
}
