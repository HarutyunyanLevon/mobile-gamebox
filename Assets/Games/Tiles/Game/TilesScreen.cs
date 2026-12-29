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
        SaveFile _save;
        TilesProgress _progress;
        TilesGame _game;
        bool _ending; // the window after a level is open

        // For TilesScreen.Cheats.cs, which a release build has not.
        partial void AddCheats();
        partial void RemoveCheats();
        partial void CheatsFrame();

        [Inject]
        public void Construct(Windows windows, Scenes scenes, Haptics haptics, CheatList cheats, SaveFile save)
        {
            (_windows, _scenes, _haptics, _cheats, _save) = (windows, scenes, haptics, cheats, save);
            _asset.Config.Config.Validate();
            _progress = save.Part<TilesProgress>(SaveId);
            _pointer.Pressed += Tap;
            _view.Landed += Tick;
            _view.Popped += Click;
            _home.onClick.AddListener(() => { windows.Click(); GoHome(); });
            windows.BackPressed += GoHome;
            AddCheats();
            Begin();
        }

        // Goes on with the saved game, or deals a new one if there is none.
        void Begin()
        {
            var level = _asset.Levels[_progress.Level % _asset.Levels.Length].Level;
            level.Validate();
            _game = new TilesGame(_asset.Config.Config, level, _progress.Game, level.Seeds[_progress.Tries % level.Seeds.Length], _save.Changed);
            _view.Show(_game);
            _title.SetText("Level {0}", _progress.Level + 1);
        }

        void BeginNew(int level, int tries)
        {
            (_progress.Level, _progress.Tries, _progress.Game) = (level, tries, new TilesState());
            Begin();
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

        // shortcut: going on is free and a loss costs nothing, until the owner decides about lives and rewards
        async Task End()
        {
            _ending = true;
            bool won = _game.Result == Result.Won;
            var ask = await _windows.Show<MessageWindow>(w =>
            {
                if (won) w.Setup("Level complete!", "The pile is empty.", "Next");
                else w.Setup("The tray is full", $"Put {_asset.Config.Config.TakeOut} tiles aside and go on?", "Go on", "Try again");
            });
            if (this == null) return;
            _ending = false;
            if (won) BeginNew(_progress.Level + 1, 0);
            else if (!ask.Confirmed) BeginNew(_progress.Level, _progress.Tries + 1);
            else _game.Continue();
        }

        void OnDestroy()
        {
            RemoveCheats();
            if (_windows != null) _windows.BackPressed -= GoHome;
        }
    }
}
