using System;
using System.Collections.Generic;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Meta;
using Gamebox.Tiles.Rules;
using Gamebox.UI;
using UnityEngine;
using VContainer;

namespace Gamebox.Tiles
{
    // The level screen: plays the career's open game and shows it. It opens no window but the shop of an empty booster.
    // A tap counts at once, also while earlier stamps still fly.
    public class LevelView : MonoBehaviour
    {
        const float LongestFrame = 0.1f; // seconds

        [SerializeField] TilesConfigAsset _config;
        [SerializeField] PileView _pile;
        [SerializeField] TilePointer _pointer;
        [SerializeField] LevelHud _hud;
        [SerializeField] RoomView _room;
        [SerializeField] LoopSound _roomSound, _heartbeat;

        Boosters _boosters;
        Windows _windows;
        Story _story;
        Camera _camera;
        LevelFx _fx;
        EndingView _ending;
        LevelHints _hints;
        LevelLessons _lessons;
        TilesGame _game;
        string _reason; // for the log
        float _idleFor; // seconds at rest without a tap
        bool _shows, _ended; // the ending; and it was told

        public event Action Moved; // after each accepted action
        public event Action<bool> Ended; // true = won; after the last flight and its show
        public event Action HomePressed, GiveUpPressed;
        public event Action<TilesEvent> Happened; // every event of the rules, in order

        // Nothing flies, and no show runs.
        public bool IsAtRest => _pile.IsAtRest && (_game == null || _game.Result == Result.Playing || _ended);
        public Vector3 BagPosition => _pile.transform.TransformPoint(_pile.Painter.Place(_fx.BagMouth)); // in the world
        public bool Blocked { get; set; }
        public bool HasFreeBoosters { get; set; } // a cheat

        bool IsHeld => Blocked || _windows.AnyOpen;

        // For the lessons. The scene's scope must know this object.
        [Inject]
        public void Construct(Story story) => _story = story;

        public void Use(TilesLookAsset look, SoundPlayer sounds, Haptics haptics, Settings settings, Boosters boosters, Windows windows)
        {
            (_boosters, _windows) = (boosters, windows);
            _fx = new LevelFx(look, _pile.Painter, sounds, new LevelScreen(look.Screen, haptics, settings));
            _pile.Use(_fx);
            _ending = new EndingView(_fx, _pile);
            _hints = new LevelHints(look.Hints, _pile);
            _hud.Use(look.Express, boosters);
            _roomSound.Use(settings);
            _heartbeat.Use(settings);
            _pile.Clears.Stamped += bundle => _hud.Count(bundle.Express);
            _pointer.Pressed += Tap;
            _hud.BoosterPressed += UseBooster;
            _hud.LockPressed += level => Refuse(string.Format(look.Hints.Locked, level));
            _hud.HomePressed += () => Press(HomePressed);
            _hud.GiveUpPressed += () => Press(GiveUpPressed);
        }

        // intro = the pile falls into place. reason = what the log calls this level.
        public void Open(TilesCareer career, string reason, bool intro)
        {
            (_game, _reason) = (career.Game, reason);
            gameObject.SetActive(true);
            _fx.Look.Sounds.Load();
            _fx.Clear();
            _ending.Clear();
            (_shows, _ended, _idleFor) = (false, _game.Result != Result.Playing, 0); // one that was over before is not told again
            _pile.Show(_game, intro);
            _hud.Show(career, _config.Config);
            _lessons ??= new LevelLessons(_fx.Look.Hints, _pile, _hud, _story);
            _lessons.Start(_game, career.IsLetter ? 0 : career.Level);
            _roomSound.Wanted = true;
            Fit();
            Draw();
        }

        public void Close()
        {
            _game = null;
            gameObject.SetActive(false);
        }

        // After the game's Continue: the shelf stands up again and the stamps go aside.
        public void Continued()
        {
            _ending.Clear();
            (_shows, _ended, _idleFor) = (false, false, 0);
            _pile.Shelf.StandUp();
            ReadEvents();
        }

        // The stamp at a place on the screen, or -1; and where one belongs, in the world. For cheats and tests.
        public int TileAt(Vector2 screen) => _pile.TileAt(_camera.ScreenToWorldPoint(screen));
        public Vector3 WorldOf(int tile) => _pile.WorldOf(tile);

        void Press(Action button)
        {
            if (!IsHeld) button?.Invoke();
        }

        void Tap(Vector2 screen)
        {
            if (_game == null || IsHeld) return;
            _idleFor = 0;
            if (_ending.CanSkip) _ending.Skip();
            if (_game.Result != Result.Playing) return;
            int tile = TileAt(screen);
            if (tile < 0) return;
            _game.Tap(tile);
            ReadEvents(); // at once: the next finger of this frame needs the view's tray
        }

        void UseBooster(LevelHud.BoosterSlot slot)
        {
            if (_game == null || IsHeld || _game.Result != Result.Playing) return;
            _idleFor = 0;
            bool free = HasFreeBoosters || (slot.Booster == Booster.TakeOut && _game.FreeTakeOuts > 0);
            if (!free && !_boosters.CanUse(slot.Item)) { Background.Run(_windows.Show<InventoryWindow>(w => w.PutFirst(_hud.ItemsFrom(slot)))); return; }
            bool worked = slot.Booster switch
            {
                Booster.Undo => _game.Undo(),
                Booster.TakeOut => _game.TakeOut(),
                Booster.Shuffle => _game.Shuffle(),
                _ => _game.Magnet(),
            };
            if (!worked)
            {
                slot.Button.Shake();
                Refuse(_fx.Look.Hints.Refused[(int)slot.Booster]);
                return;
            }
            _boosters.TryUse(slot.Item, _reason, free);
            ReadEvents();
        }

        void Refuse(string why)
        {
            _hud.Say(why);
            _fx.Play(_fx.Look.Sounds.Refuse);
        }

        // Also what cheats have done.
        void ReadEvents()
        {
            var events = _game.Events;
            if (events.Count == 0) return;
            _pile.Read(events);
            bool moved = false;
            for (int i = 0; i < events.Count; i++)
            {
                moved |= events[i].Kind is TilesEventKind.Took or TilesEventKind.Undone or TilesEventKind.PutOut or TilesEventKind.Shuffled;
                _lessons.Read(events[i]);
                Happened?.Invoke(events[i]);
            }
            events.Clear();
            if (moved) Moved?.Invoke();
        }

        void Update()
        {
            if (_game == null) return;
            Fit();
            ReadEvents();
            float player = Mathf.Min(Time.deltaTime, LongestFrame), time = _fx.Screen.Pass(player);
            _fx.Over.Step(player); // a light goes on while all else stands still
            Fx.Step(time);
            ShockWaves.Step(time);
            _fx.Step(time);
            _pile.Step(time);
            _ending.Step(time);
            _hud.Step(player, _pile.IsAtRest); // words go on too
            _heartbeat.Wanted = _pile.Shelf.IsAlarmed && !IsHeld;

            bool waits = !IsHeld && _pile.IsAtRest && _game.Result == Result.Playing;
            _idleFor = waits ? _idleFor + player : 0;
            _lessons.Step(player, !IsHeld, _pile.IsAtRest, _idleFor);
            _hints.Step(_game, _lessons.IsOn ? 0 : _idleFor);
            Draw();
            TellTheEnd();
        }

        void TellTheEnd()
        {
            if (_ended || _game.Result == Result.Playing) return;
            bool won = _game.Result == Result.Won;
            if (!_shows && _pile.IsAtRest)
            {
                _shows = true;
                _ending.Start(won, _game.Stars);
            }
            if (!_shows || !_ending.IsOver || IsHeld) return;
            _ended = true;
            Ended?.Invoke(won);
        }

        void Fit()
        {
            if (_camera == null) _camera = Camera.main;
            if (_camera == null) return; // the first level opens while the scene still wakes up
            float height = 2 * _camera.orthographicSize;
            if (!_hud.Fit(height, out float top, out var bag, out float bagSize)) return;
            (_fx.Bag, _fx.BagSize) = (bag, bagSize);
            _pile.Fit(top);
            _room.Fit(new Vector2(height * _camera.aspect, height));
        }

        void Draw()
        {
            _pile.Painter.Begin(1, 1);
            _pile.Draw();
            _ending.Draw();
            _pile.Painter.End();
        }

        void OnDisable()
        {
            ShockWaves.Clear();
            _lessons?.Stop();
        }
    }
}
