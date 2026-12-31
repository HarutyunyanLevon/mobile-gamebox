using System;
using System.Collections.Generic;
using System.Linq;
using Gamebox.Economy;
using Gamebox.Tiles.Rules;
using Gamebox.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Tiles
{
    // The buttons of a level, its title and the plate with stars, points and Express.
    public class LevelHud : MonoBehaviour
    {
        [Serializable]
        public class BoosterSlot
        {
            public Booster Booster;
            public ItemAsset Item;
            public BoosterButton Button;
        }

        [Header("Buttons")]
        [SerializeField] Button _home;
        [SerializeField] Button _giveUp;
        [SerializeField] BoosterSlot[] _boosters;
        [SerializeField] GameObject _free; // on the take out button

        [Header("Plate")]
        [SerializeField] TMP_Text _title;
        [SerializeField, Tooltip("{0} in both = stamps that are not in the mail bag yet; the first {0} of a level = its number")] string _levelTitle = "Level {0}\n<size=65%>{{0}} left</size>";
        [SerializeField] string _letterTitle = "Letter of the day\n<size=65%>{0} left</size>";
        [SerializeField] TMP_Text _score;
        [SerializeField] TMP_Text _express;
        [SerializeField] string _expressText = "x{0}";
        [SerializeField] TMP_Text _label; // flies up at the shelf
        [SerializeField] string _labelText = "Express x{0}";
        [SerializeField] Image[] _stars; // the lit ones

        [Header("Places, in canvas pixels")]
        [SerializeField] RectTransform _canvas;
        [SerializeField] RectTransform _safe, _bar, _plate, _boosterRow;
        [SerializeField] GameObject _sign;
        [SerializeField, Tooltip("A safe area this high is tall")] float _tallFrom = 2100;
        [SerializeField, Tooltip("From its top to the bar, short and tall")] Vector2 _barAt = new(84, 112);
        [SerializeField, Tooltip("From its top to the plate")] Vector2 _plateAt = new(215, 392);
        [SerializeField, Tooltip("From its bottom to the boosters")] Vector2 _boostersAt = new(102, 190);
        [SerializeField, Tooltip("From the bottom of the screen to the bag")] Vector2 _bagAt = new(6, 70);
        [SerializeField, Tooltip("Size of the bag")] Vector2 _bagSize = new(0.52f, 1);
        [SerializeField, Tooltip("From the plate down to its lower edge")] float _plateEnd = 90;

        ExpressAsset _look;
        Boosters _opened; // which of them are
        TilesCareer _career;
        TilesConfig _config;
        TilesGame _game;
        string _titleText;
        Rect _fitted;
        Vector2 _labelHome;
        float _shownScore, _points, _labelAge = float.MaxValue, _expressAge = float.MaxValue;
        int _factor, _scoreShown, _factorShown, _starsShown, _starsWon, _leftShown;
        float _labelSize, _labelTime;
        readonly float[] _starAges = new float[TileLevel.MostStars];

        public event Action HomePressed, GiveUpPressed;
        public event Action<BoosterSlot> BoosterPressed;
        public event Action<int> LockPressed; // the level that opens it

        public Vector3 UnderExpress => _express.transform.TransformPoint(0, _express.rectTransform.rect.yMin, 0);
        public bool Speaks => _label.enabled;
        public IEnumerable<ItemAsset> ItemsFrom(BoosterSlot first) => _boosters.OrderBy(b => b != first).Select(b => b.Item);

        public void Use(ExpressAsset look, Boosters boosters)
        {
            (_look, _opened) = (look, boosters);
            _labelHome = _label.rectTransform.anchoredPosition;
            _home.onClick.AddListener(() => HomePressed?.Invoke());
            _giveUp.onClick.AddListener(() => GiveUpPressed?.Invoke());
            foreach (var slot in _boosters)
            {
                slot.Button.Setup(slot.Item, boosters, () => BoosterPressed?.Invoke(slot));
                slot.Button.LockPressed += level => LockPressed?.Invoke(level);
            }
        }

        public void Show(TilesCareer career, TilesConfig config)
        {
            (_career, _config, _game) = (career, config, career.Game);
            _titleText = career.IsLetter ? _letterTitle : string.Format(_levelTitle, career.Level);
            _leftShown = -1;
            Lock();
            (_shownScore, _points, _factor, _scoreShown, _factorShown, _labelAge, _expressAge) = (_game.Score, _game.Score, _game.Express, -1, -1, float.MaxValue, float.MaxValue);
            _starsShown = _starsWon = StarsNow;
            for (int i = 0; i < _starAges.Length; i++) _starAges[i] = float.MaxValue;
            Step(0, true);
        }

        // Free take outs come after losses, also before that booster opens.
        void Lock()
        {
            foreach (var slot in _boosters)
            {
                bool open = _career.IsOpen(slot.Booster) || (slot.Booster == Booster.TakeOut && _game.FreeTakeOuts > 0);
                _opened.Lock(slot.Item, open ? 0 : Array.Find(_config.Boosters, b => b.Booster == slot.Booster).OpensAfter);
            }
        }

        void OnDestroy() => _opened?.OpenAll(); // the other games have them too

        // The last one is for winning.
        int StarsNow => _game.Stars - (_game.Result == Result.Won ? 0 : 1);

        // A bundle got its rubber stamp: now its points count here too.
        public void Count(int express)
        {
            (_points, _starsWon) = (_game.Score, StarsNow);
            if (express > 0) _factor = express;
            if (express < 2) return;
            (_labelAge, _expressAge, _labelSize, _labelTime) = (0, 0, 1 + _look.LabelGrows * (express - 2), _look.LabelTime);
            _label.SetText(_labelText, express);
            _label.color = _look.Colors[Mathf.Clamp(express - 2, 0, _look.Colors.Length - 1)];
        }

        // One line over the shelf.
        public void Say(string line) => (_labelAge, _labelSize, _labelTime, _label.text, _label.color) = (0, _look.LineSize, _look.LineTime, line, Color.white);

        // settled = no bundle is on its way.
        public void Step(float dt, bool settled)
        {
            if (settled) (_points, _factor, _starsWon) = (_game.Score, _game.Express, StarsNow);
            Write(_title, _titleText, _game.ToDeliver, ref _leftShown);
            if (_free.activeSelf != _game.FreeTakeOuts > 0)
            {
                _free.SetActive(_game.FreeTakeOuts > 0);
                Lock();
            }
            _shownScore = Mathf.MoveTowards(_shownScore, _points, Mathf.Max(_look.SlowestCount, (_points - _shownScore) * _look.CountSpeed) * dt);
            Write(_score, "{0}", Mathf.CeilToInt(_shownScore), ref _scoreShown);
            bool shows = _game.Express > 1 && _factor > 1;
            if (_express.enabled != shows) _express.enabled = shows;
            if (shows) Write(_express, _expressText, _factor, ref _factorShown);
            _expressAge += dt;
            _express.transform.localScale = Vector3.one * Pop(_expressAge);

            while (_starsShown < _starsWon) _starAges[_starsShown++] = 0;
            for (int i = 0; i < _stars.Length; i++)
            {
                if (_stars[i].enabled != i < _starsShown) _stars[i].enabled = i < _starsShown;
                _starAges[i] += dt;
                _stars[i].transform.localScale = Vector3.one * Pop(_starAges[i]);
            }

            _labelAge += dt;
            bool flies = _labelAge < _labelTime;
            if (_label.enabled != flies) _label.enabled = flies;
            if (!flies) return;
            float t = _labelAge / _labelTime;
            _label.alpha = _look.LabelFade.Evaluate(t);
            _label.rectTransform.anchoredPosition = _labelHome + new Vector2(0, _look.LabelRise.Evaluate(t));
            _label.transform.localScale = Vector3.one * (_look.LabelSize.Evaluate(t) * _labelSize);
        }

        float Pop(float age) => age < _look.PopTime ? _look.Pop.Evaluate(age / _look.PopTime) : 1;

        // SetText builds the text anew even if it is the same.
        static void Write(TMP_Text text, string format, int number, ref int shown)
        {
            if (number == shown) return;
            shown = number;
            text.SetText(format, number);
        }

        // Places bar, plate and boosters for this screen. True = something has moved: the pile and the bag must follow.
        // height = units that the camera shows. top = lower edge of the plate, bag = its foot, both in units from the middle, y down.
        public bool Fit(float height, out float top, out Vector2 bag, out float bagSize)
        {
            (top, bag, bagSize) = (0, default, 1);
            Rect screen = _canvas.rect, safe = _safe.rect;
            Vector2 middle = _canvas.InverseTransformPoint(_safe.TransformPoint(safe.center));
            var now = new Rect(middle.x, middle.y + height, safe.width, safe.height + screen.height);
            if (now == _fitted || screen.height <= 0 || safe.height <= 0) return false;
            _fitted = now;
            bool tall = safe.height >= _tallFrom;
            float Pick(Vector2 v) => tall ? v.y : v.x;
            _sign.SetActive(tall);
            _bar.anchoredPosition = new Vector2(0, -Pick(_barAt));
            _plate.anchoredPosition = new Vector2(0, -Pick(_plateAt));
            _boosterRow.anchoredPosition = new Vector2(0, Pick(_boostersAt));
            float unit = screen.height / height, plate = middle.y - screen.center.y + safe.height / 2 - Pick(_plateAt) - _plateEnd;
            (top, bag, bagSize) = (-plate / unit, new Vector2(0, height / 2 - Pick(_bagAt) / unit), Pick(_bagSize));
            return true;
        }
    }
}
