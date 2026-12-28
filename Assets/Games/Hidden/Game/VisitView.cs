using System;
using Gamebox.Core;
using Gamebox.Hidden.Rules;
using Gamebox.UI;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gamebox.Hidden
{
    // A visit on the screen: the scene, the bars around it and what happens between them. It changes nothing in the game but by taps.
    public class VisitView : MonoBehaviour
    {
        [SerializeField] GameObject _world; // everything of the scene
        [SerializeField] SceneView _scene;
        [SerializeField] SceneCamera _camera;
        [SerializeField] SceneLight _light;
        [SerializeField] SceneEffects _effects;
        [SerializeField] HintView _hints;
        [SerializeField] ScenePointer _pointer;
        [SerializeField] FindList _list;
        [SerializeField] TopBar _top;
        [SerializeField] DogButton _dog;
        [SerializeField] RectTransform _topBar, _tray; // away while a repair is shown
        [SerializeField] Transform _mended; // says so
        [SerializeField] TMP_Text _mendedText;
        [SerializeField] Button _zoom, _pause;
        [SerializeField] Flights _flights;
        [SerializeField] FindPoints _points;
        [SerializeField] int _mostCoins = 5; // in one flight
        [SerializeField] float _coinSize = 64;

        HiddenAsset _asset;
        HiddenGame _game;
        SoundPlayer _sounds;
        Haptics _haptics;
        Settings _settings;
        Func<LayerData, bool> _isShown;
        bool _stale; // the picture shows less or more than the rules say

        public PanZoom View { get; private set; }
        public ScenePointer Pointer => _pointer;
        public SceneView Scene => _scene;
        public Camera Camera => _camera.Camera;
        public Vector2 Dog => _dog.Middle;
        public Vector2 ZoomButton => _zoom.transform.position;
        // Until the last found thing is with its owner and they have cheered.
        public float EndTime(bool rush) => rush ? _asset.Look.RushPause : _asset.Look.HopTime + _asset.Look.FinishPause;

        public event Action PauseTapped;
        public event Action<int, PointerEventData.InputButton> WishTapped;

        public void Setup(HiddenAsset asset, HiddenGame game, SoundPlayer sounds, Haptics haptics, Settings settings, Action click)
        {
            (_asset, _game, _sounds, _haptics, _settings, _isShown) = (asset, game, sounds, haptics, settings, game.IsShown);
            _scene.Use(settings);
            _effects.Use(settings);
            _light.Use(settings);
            (_topRest, _trayRest) = (_topBar.anchoredPosition, _tray.anchoredPosition);
            _list.Setup(asset);
            _top.Setup(asset, settings);
            _dog.Setup(Sniff, settings);
            _list.Tapped += (slot, button) => WishTapped?.Invoke(slot, button);
            _pause.onClick.AddListener(() => { click(); PauseTapped?.Invoke(); });
            _zoom.onClick.AddListener(() => { click(); View.SwitchZoom(); });
            _pointer.Resized += Resize;
            _pointer.Touched += () => _game.Touch();
            _pointer.Tapped += at => _game.Tap(View.ToScene(at), View.PxPerDp);
        }

        // The visit that the game has just begun or gone on with.
        public void Enter(SceneAsset pictures)
        {
            var visit = _game.Visit;
            Open(_game.SceneOf(visit.Scene), pictures);
            ShowBars(true);
            _list.Begin(visit.Kind);
            _top.Begin(visit);
            _dog.Wag(false);
            ShowLight();
            _scene.Refresh(_isShown);
            Resize();
            (_rushSecond, _rushRuns) = (-1, false);
            SlideBars();
        }

        Vector2 _topRest, _trayRest;

        // The scene is there at once and can be played, the bars come from above and below.
        void SlideBars()
        {
            Tween.StopAll(_topBar);
            Tween.StopAll(_tray);
            (_topBar.anchoredPosition, _tray.anchoredPosition) = (_topRest, _trayRest);
            if (_settings.ReduceMotion) return;
            (_topBar.anchoredPosition, _tray.anchoredPosition) = (_topRest + new Vector2(0, _topBar.rect.height), _trayRest - new Vector2(0, _tray.rect.height));
            Tween.UIAnchoredPosition(_topBar, _topRest, _asset.Look.BarsTime, Ease.OutCubic);
            Tween.UIAnchoredPosition(_tray, _trayRest, _asset.Look.BarsTime, Ease.OutCubic);
        }

        // The scene while nobody plays, close to what will be repaired.
        public void ShowAtRest(SceneData scene, SceneAsset pictures, string repair)
        {
            var (from, to) = (new Vector2(float.MaxValue, float.MaxValue), Vector2.zero);
            foreach (var l in scene.layers)
                if (IsMended(l, repair)) (from, to) = (Vector2.Min(from, new(l.x, l.y)), Vector2.Max(to, new(l.x + l.w, l.y + l.h)));

            Open(scene, pictures);
            ShowBars(false);
            _isDusk = repair == _game.Config.EveningRepair; // so the lamps are seen to shine
            _light.Show(scene, _game, _isDusk);
            _scene.Refresh(l => _game.IsShownAtRest(scene.name, l));
            Resize();
            var seen = View.View.ToUnity() * View.PxPerDp / (to - from);
            var at = ((from + to) / 2).ToRules();
            float zoom = Mathf.Min(_asset.Look.RepairZoom, Mathf.Min(seen.x, seen.y));
            if (zoom < 1) at = Array.Find(scene.layers, l => IsMended(l, repair)).Middle; // too far apart: the first of them
            View.LookAt(at, zoom);
        }

        static bool IsMended(LayerData l, string repair) => l.repair == repair && l.done && !l.HasThing;

        public void ShowLight()
        {
            View.Evening = _game.Visit.Evening;
            _light.Show(_scene.Data, _game, _game.Visit.Evening);
        }

        void Open(SceneData scene, SceneAsset pictures)
        {
            SetShown(true);
            _scene.Show(scene, pictures);
            HideHint();
            _stale = false;
            View = new PanZoom(_game.Config, scene);
            _pointer.Use(_game.Config, View);
        }

        // Without them the scene has the whole screen. The list says itself how high its tray is.
        void ShowBars(bool shown)
        {
            _topBar.gameObject.SetActive(shown);
            _tray.gameObject.SetActive(shown);
            _mended.gameObject.SetActive(false);
            var play = _pointer.rectTransform;
            play.offsetMax = new Vector2(0, shown ? -_topBar.rect.height : 0);
            if (!shown) play.offsetMin = Vector2.zero;
        }

        public void SetShown(bool shown)
        {
            _world.SetActive(shown);
            gameObject.SetActive(shown);
        }

        // The pictures may go after this.
        public void Clear()
        {
            SetShown(false);
            _scene.Clear();
        }

        void Resize()
        {
            if (View == null || _camera == null) return; // the scene closes
            View.Resize(_pointer.Size.ToRules());
            Follow();
        }

        void Follow()
        {
            _camera.Fit(View);
            _light.Tick(View);
            _hints.Tick(View);
        }

        public void Tick(bool canPlay)
        {
            if (View == null) return;
            if (!canPlay) _pointer.Cancel();
            if (_stale) { _stale = false; _scene.Refresh(_isShown); }
            View.Tick(Time.deltaTime);
            Follow();
            if (_game.Visit is not { } visit) return;
            _list.Tick(_game.Chosen, _hints.Slot);
            _top.Tick(_game);
            _dog.Tick(visit.Sniffs);
            if (visit.Rush && _game.IsPlaying) Hurry(Mathf.CeilToInt(_game.RushLeft));
        }

        int _rushSecond;
        bool _rushRuns;

        // The whistle when the clock starts, and its ticks in the last seconds, each a little higher.
        void Hurry(int left)
        {
            var look = _asset.Look;
            if (!_rushRuns && _game.RushLeft < _game.Config.RushSeconds)
            {
                _rushRuns = true;
                _sounds.Play(_asset.Sounds.Whistle, volume: look.StartVolume);
                _top.BeatClock();
            }
            if (left == _rushSecond) return;
            _rushSecond = left;
            if (left > look.HurrySeconds) return;
            _sounds.Play(_asset.Sounds.Knock, volume: look.HurryVolume, pitch: look.HurryPitch + look.HurryPitchStep * (look.HurrySeconds - left));
            _haptics.Play(Haptic.Tick);
        }

        // seconds: 0 = until something else is said. after = when the others have spoken.
        public void Say(string passenger, string text, float seconds = -1, bool nods = true, bool after = false) => _top.Say(passenger, text, seconds < 0 ? _asset.Look.LineStay : seconds, nods, after);
        public void Play(AudioClip clip) => _sounds.Play(clip);
        public void StopKeeping() => _top.StopKeeping();

        public Vector2 ScreenOf(System.Numerics.Vector2 px) => Camera.WorldToScreenPoint(px.ToWorld());

        void Sniff()
        {
            if (!_game.IsPlaying || _game.Sniff()) return;
            _dog.Refuse();
            Say(_game.Visit.Passengers[0], _asset.Words.NoSniffs);
        }

        public void Read(HiddenEvent e)
        {
            var look = _asset.Look;
            var visit = _game.Visit;
            if (visit == null) return;
            if (e is not Repaired) _sounds.Play(_asset.Sounds.Of(e)); // a repair has its own moment
            switch (e)
            {
                case WishShown w: _list.Show(w.Slot, w.Wish, _scene, visit.Kind, _game.OwnerOf(w.Wish)); _stale = true; break;
                case Found f: Found(f, visit); break;
                case CloseMiss c:
                    _haptics.Play(Haptic.Tick);
                    _scene.Shake(_scene.IndexOf(c.Thing, visit.Arrangement));
                    if (!_settings.ReduceMotion) _list.Nod(c.Slot);
                    Say(c.Name, string.Format(HiddenWordsAsset.AnyOf(_asset.Words.Of(c.Name).Close), c.Trait));
                    break;
                case Missed m: _effects.Dust(m.At, View); break;
                case Calmed c: Say(c.Name, HiddenWordsAsset.AnyOf(_asset.Words.Of(c.Name).Easy), c.Seconds); break;
                case ComboChanged c when c.Combo < _lastCombo && _game.PauseLeft <= 0: _sounds.Play(_asset.Sounds.ComboDown); break;
                case Opened o:
                    _haptics.Play(Haptic.Tick);
                    _scene.Refresh(_isShown);
                    _scene.Unfold(o.Part);
                    break;
                case CatFound c:
                    _haptics.Play(Haptic.Tick);
                    var cat = _scene.Data.layers[_scene.CatIn(visit.Arrangement)];
                    _scene.Pop(l => l == cat);
                    if (c.Coins == 0) break;
                    Coins(c.Coins, ScreenOf(cat.Middle));
                    Say(visit.Passengers[0], _asset.Words.CatFound);
                    break;
                case OddityFound o:
                    HopOut(o.Thing, visit, _dog.Middle, null);
                    Say(visit.Passengers[0], string.Format(_asset.Words.OddityFound, _scene.Data.ThingOf(o.Thing).title));
                    break;
                case DogWagged: _dog.Wag(true); break;
                case Hinted h: _haptics.Play(Haptic.Tick); _dog.Sniff(); ShowHint(h.Hint, visit); break;
                case HelpGiven h: ShowHint(h.Hint, visit); break;
            }
            _lastCombo = visit.Combo;
        }

        int _lastCombo;
        bool _isDusk; // while the lamps are repaired

        void Found(Found f, Visit visit)
        {
            _haptics.Play(Haptic.Click);
            _dog.Wag(false);
            _list.Stamp(f.Slot, () => _sounds.Play(_asset.Sounds.Stamp));
            var look = _asset.Look;
            if (!visit.Rush) _points.Show(look, ScreenOf(f.At), f.Points, (f.Combo - 1f) / Mathf.Max(1, _game.Config.MaxCombo - 1), _top.ColorOf(f.Combo), _settings.ReduceMotion);
            if (_hints.Slot == f.Slot) HideHint(); // whichever of a family it was
            int owner = f.Wish.Owner;
            HopOut(f.Thing, visit, _top.PlaceOf(owner), () =>
            {
                var passenger = visit == _game.Visit ? _top.Of(owner) : null;
                if (passenger != null) passenger.Take(_settings.ReduceMotion);
                _sounds.Play(_asset.Sounds.Stamp, volume: look.LandVolume, pitch: look.LandPitch + look.LandPitchStep * (passenger != null ? passenger.Has - 1 : 0));
                if (passenger == null) return;
                if (!passenger.IsDone) return;
                _haptics.Play(Haptic.Heavy);
                _sounds.Play(_asset.Sounds.Thanks);
                string name = visit.Passengers[owner];
                Say(name, HiddenWordsAsset.AnyOf(_asset.Words.Of(name).Thanks), nods: false);
                if (visit.Finds == visit.Wishes.Count) _top.Cheer();
            });
        }

        // Out of the picture and in an arc to whoever has lost it.
        void HopOut(string thing, Visit visit, Vector2 to, Action landed)
        {
            int index = _scene.IndexOf(thing, visit.Arrangement);
            var (layer, sprite) = (_scene.Data.layers[index], _scene.SpriteOf(index));
            _scene.Refresh(_isShown);
            var look = _asset.Look;
            float width = Mathf.Max(layer.w, layer.h) / View.PxPerDp * ScenePointer.UnitsPerDp, size = Mathf.Max(width * look.FlySize, look.SmallestFly);
            float begin = width * (_settings.ReduceMotion ? look.CalmHop : look.HopSize) / size;
            _effects.HopOut(layer, sprite, View, () =>
            {
                _sounds.Play(_asset.Sounds.Fly);
                _flights.Fly(sprite, ScreenOf(layer.Middle), to, size, 0, landed, begin);
            });
        }

        void Coins(int coins, Vector2 from) => _flights.Shower(_asset.Coins.Icon, Mathf.Min(coins, _mostCoins), from, _top.transform.position, _coinSize);

        void ShowHint(Hint hint, Visit visit)
        {
            _hints.Show(hint, View.ToScene(new(View.View.X / 4, View.View.Y))); // from the dog, below the scene
            if (!visit.Tutorial && visit.Kind is WishKind.Pictures or WishKind.Descriptions && _scene.Data.ThingOf(hint.Thing).family != "") Say(HiddenWordsAsset.Dog, _asset.Words.LookAlike);
            if (!hint.Hop) return;
            int index = hint.Part == "" ? _scene.IndexOf(hint.Thing, visit.Arrangement) : _scene.IndexOfClosed(hint.Part);
            if (index >= 0) _effects.HopInPlace(_scene.Data.layers[index], _scene.SpriteOf(index), hint.Part == "" ? _asset.Look.HintHopSize : _asset.Look.PartHopSize);
        }

        void HideHint()
        {
            _hints.Hide();
            _effects.EndHop();
        }

        // The hammer, before a repair. The blows get higher.
        public void Knock(string repair, int blow)
        {
            var look = _asset.Look;
            _scene.Knock(repair);
            foreach (var l in _scene.Data.layers)
                if (l.repair == repair && !l.done) _effects.Dust(l.Middle, View);
            _sounds.Play(_asset.Sounds.Knock, pitch: look.KnockPitch + look.KnockPitchStep * blow);
            _haptics.Play(Haptic.Click);
        }

        // The bird calls, and the clock hops with it.
        public void Cuckoo(string repair)
        {
            _sounds.Play(_asset.Sounds.Cuckoo);
            if (!_settings.ReduceMotion) _scene.Pop(l => IsMended(l, repair));
        }

        // A repair, in front of the player's eyes.
        public void Repair(string repair, string title)
        {
            var scene = _scene.Data;
            _scene.Refresh(l => _game.IsShownAtRest(scene.name, l));
            _scene.Pop(l => IsMended(l, repair));
            foreach (var l in scene.layers)
                if (IsMended(l, repair))
                {
                    _effects.Flash(l.Middle, Mathf.Max(l.w, l.h) * _asset.Look.GlowSize);
                    _effects.Sparkle(l.Middle, View);
                }
            _light.Show(scene, _game, _isDusk);
            _mendedText.text = string.Format(_asset.Words.Mended, title);
            _mended.gameObject.SetActive(true);
            _mended.localScale = Vector3.one;
            if (!_settings.ReduceMotion) Tween.Scale(_mended, 0.6f, 1, _asset.Look.PopTime, Ease.OutBack);
            _sounds.Play(_asset.Sounds.Restore);
            _haptics.Play(Haptic.Heavy);
        }
    }
}
