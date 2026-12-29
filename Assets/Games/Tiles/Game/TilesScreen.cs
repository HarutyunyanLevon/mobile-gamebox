using System.Threading.Tasks;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Tiles.Rules;
using Gamebox.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Gamebox.Tiles
{
    // The tile game's scene: one level after the other. A tap counts at once, also while earlier tiles still fly.
    public partial class TilesScreen : MonoBehaviour
    {
        const string SaveId = "tiles";
        const float LongestFrame = 0.1f; // seconds

        [SerializeField] TilesAsset _asset;
        [SerializeField] Camera _camera;
        [SerializeField] PileView _view;
        [SerializeField] TilePointer _pointer;
        [SerializeField] Button _home;
        [SerializeField] TMP_Text _title;

        Windows _windows;
        Scenes _scenes;
        Haptics _haptics;
        CheatList _cheats;
        TilesCareer _career;
        TilesGame _game;
        bool _ending; // the window after a level is open

        // For TilesScreen.Cheats.cs, which a release build has not.
        partial void AddCheats();
        partial void RemoveCheats();
        partial void CheatsFrame();

        [Inject]
        public void Construct(Windows windows, Scenes scenes, Haptics haptics, CheatList cheats, SaveFile save, Clock clock)
        {
            (_windows, _scenes, _haptics, _cheats) = (windows, scenes, haptics, cheats);
            _asset.Config.Config.Validate();
            _career = new TilesCareer(_asset.Config.Config, System.Array.ConvertAll(_asset.Levels, l => l.Level), _asset.Letters.Letters, save.Part<TilesProgress>(SaveId), () => clock.Today, save.Changed);
            _pointer.Pressed += Tap;
            _view.Landed += Tick;
            _view.Popped += Click;
            _home.onClick.AddListener(() => { windows.Click(); GoHome(); });
            windows.BackPressed += GoHome;
            AddCheats();
            Go();
        }

        // On with the level that waits, or to the next one.
        void Go() => Begin(_career.Play(_career.Waiting > 0 ? _career.Waiting : Mathf.Max(1, _career.Next)));

        void Begin(TilesGame game)
        {
            _game = game;
            _view.Show(_game);
            _title.SetText("Level {0}", _career.Level);
        }

        void GoHome()
        {
            if (!_scenes.IsBusy) Background.Run(_scenes.OpenHub());
        }

        void Tick() => _haptics.Play(Haptic.Tick);
        void Click() => _haptics.Play(Haptic.Click);

        bool CanPlay => !_windows.AnyOpen && !_scenes.IsBusy;

        void Tap(Vector2 screen)
        {
            if (!CanPlay) return;
            int tile = _view.TileAt(_camera.ScreenToWorldPoint(screen));
            if (tile < 0) return;
            _game.Tap(tile);
            ReadEvents(); // at once: the next finger of this frame needs the view's tray
        }

        void ReadEvents()
        {
            for (int i = 0; i < _game.Events.Count; i++) _view.Read(_game.Events[i]);
            _game.Events.Clear();
        }

        void Update()
        {
            if (_game == null) return;
            CheatsFrame();
            ReadEvents();
            _view.Step(Mathf.Min(Time.deltaTime, LongestFrame));
            _view.Draw();
            if (_game.Result != Result.Playing && _view.IsAtRest && !_ending && CanPlay) Background.Run(End());
        }

        // shortcut: going on is free, a loss costs nothing and what TilesCareer.End brings is not paid, until the real screens come
        async Task End()
        {
            _ending = true;
            bool won = _game.Result == Result.Won;
            var ask = await _windows.Show<MessageWindow>(w =>
            {
                if (won) w.Setup("Level complete!", "The pile is empty.", "Next");
                else if (!_game.CanContinue) w.Setup("The tray is full", "", "Try again");
                else w.Setup("The tray is full", $"Put {_asset.Config.Config.TakeOut} tiles aside and go on?", "Go on", "Try again");
            });
            if (this == null) return;
            _ending = false;
            if (ask.Confirmed && _game.Continue()) return;
            _career.End();
            Go();
        }

        void OnDestroy()
        {
            RemoveCheats();
            if (_windows != null) _windows.BackPressed -= GoHome;
        }
    }
}
