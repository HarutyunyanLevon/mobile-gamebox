using System;
using System.Threading.Tasks;
using Gamebox.Core;
using Gamebox.Tiles.Rules;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Tiles
{
    // The postman's road through the town, from the bottom up, with a house for each level. Only the streets in view are drawn.
    public class RouteView : MonoBehaviour
    {
        [Serializable]
        public class Building
        {
            public Sprite Picture;
            public float Scale = 1;
        }

        [SerializeField] ScrollRect _scroll;
        [SerializeField] RectTransform[] _streets; // from the bottom; the last one is what comes above the houses
        [SerializeField] RouteHouse _house; // copied for each level
        [SerializeField] Building[] _buildings; // by level
        [SerializeField] Sprite _stop, _hardStop;
        [SerializeField, Tooltip("In a street, from its middle and its lower edge. Every second street is mirrored")] Vector2[] _stops, _feet;

        [SerializeField, Tooltip("Times its height that a street is drawn, for its highest roof")] float _roofs = 1.5f;

        [Header("Postman")]
        [SerializeField] Image _postman;
        [SerializeField] Sprite[] _steps;
        [SerializeField] Vector2 _postmanAt = new(110, -4); // from the stop, on the side without its house
        [SerializeField, Min(1)] int _stepCount = 8; // from stop to stop
        [SerializeField] float _walkTime = 1.6f, _walkDelay = 0.4f, _hop = 10;
        [SerializeField, Range(0, 1), Tooltip("Height of the postman on the screen")] float _lookAt = 0.42f;

        [Header("Buttons")]
        [SerializeField] Button _home;
        [SerializeField] Button _settings, _main, _album, _letter;
        [SerializeField] TMP_Text _mainText;
        [SerializeField] GameObject _albumBadge, _letterBadge, _letterDone, _letterLock;

        TilesCareer _career;
        TilesAsset _asset;
        SoundPlayer _sounds;
        RouteHouse[] _houses;
        Tween _walk;
        Vector2 _looksAt; // where the list was put: elsewhere = the player has scrolled it
        int _at; // the level where the postman stands, 0 = nowhere yet

        public event Action HomePressed, SettingsPressed, MainPressed, AlbumPressed, LetterPressed;
        public event Action<int> HouseTapped;

        public void Setup(TilesAsset asset, TilesCareer career, SoundPlayer sounds, Action click)
        {
            (_asset, _career, _sounds) = (asset, career, sounds);
            Listen(_home, () => HomePressed?.Invoke());
            Listen(_settings, () => SettingsPressed?.Invoke());
            Listen(_main, () => MainPressed?.Invoke());
            Listen(_album, () => AlbumPressed?.Invoke());
            Listen(_letter, () => LetterPressed?.Invoke());
            _houses = new RouteHouse[career.Count];
            for (int i = 0; i < _houses.Length; i++)
            {
                int street = i / _stops.Length, place = i % _stops.Length;
                var side = new Vector2(street % 2 == 0 ? 1 : -1, 1);
                _houses[i] = Instantiate(_house, _streets[street]);
                _houses[i].name = $"House {i + 1}";
                ((RectTransform)_houses[i].transform).anchoredPosition = _stops[place] * side;
                _houses[i].Setup(i + 1, _buildings[i].Picture, _buildings[i].Scale, (_feet[place] - _stops[place]) * side, career.IsHard(i + 1) ? _hardStop : _stop, level => { click(); HouseTapped?.Invoke(level); });
                _houses[i].gameObject.SetActive(true);
            }

            void Listen(Button button, Action pressed) => button.onClick.AddListener(() => { click(); pressed(); });
        }

        public void SetShown(bool shown)
        {
            gameObject.SetActive(shown);
            if (!shown) _walk.Stop();
        }

        public void Refresh(string mainText, bool albumBadge)
        {
            for (int i = 0; i < _houses.Length; i++) _houses[i].Show(_career.IsOpen(i + 1), _career.HasWon(i + 1), _career[i + 1].Stars);
            _mainText.text = mainText;
            _albumBadge.SetActive(albumBadge);
            var letter = _career.Letter;
            _letterBadge.SetActive(letter is LetterState.New or LetterState.Waiting);
            _letterDone.SetActive(letter == LetterState.Delivered);
            _letterLock.SetActive(letter == LetterState.Locked);
        }

        // To the next house. He walks the last bit if he was further down before.
        public void PlacePostman()
        {
            int to = _career.Next > 0 ? _career.Next : _career.Count, from = _at > 0 && _at < to ? to - 1 : to;
            _at = to;
            _walk.Stop();
            Canvas.ForceUpdateCanvases(); // the screen's size, right after the scene has opened
            _scroll.StopMovement();
            _postman.sprite = _steps[0];
            Stand(PlaceBy(from));
            LookAtPostman();
            if (from != to) Background.Run(Walk(PlaceBy(from), PlaceBy(to), to));
        }

        async Task Walk(Vector2 from, Vector2 to, int level)
        {
            int step = 0;
            await (_walk = Tween.Custom(0f, 1f, _walkTime, t =>
            {
                float steps = t * _stepCount;
                Stand(Vector2.Lerp(from, to, t) + new Vector2(0, _hop * Mathf.Abs(Mathf.Sin(steps * Mathf.PI))));
                if (_scroll.content.anchoredPosition == _looksAt) LookAtPostman();
                if ((int)steps == step || t >= 1) return;
                step = (int)steps;
                _postman.sprite = _steps[step % _steps.Length];
                _sounds.Play(_asset.StepSounds[step % _asset.StepSounds.Length]);
            }, Ease.Linear, startDelay: _walkDelay, useUnscaledTime: true));
            if (this == null || _at != level || !isActiveAndEnabled) return;
            _postman.sprite = _steps[0];
            _houses[level - 1].Pop();
            _sounds.Play(_asset.HouseOpen);
        }

        void Stand(Vector2 at) => _postman.rectTransform.anchoredPosition = at;

        // Where the postman stands at a stop, in the scrolled content, from its lower edge.
        Vector2 PlaceBy(int level)
        {
            int street = (level - 1) / _stops.Length, place = (level - 1) % _stops.Length;
            var aside = new Vector2(_feet[place].x < _stops[place].x ? _postmanAt.x : -_postmanAt.x, _postmanAt.y);
            return _streets[street].anchoredPosition + (_stops[place] + aside) * new Vector2(street % 2 == 0 ? 1 : -1, 1);
        }

        void LookAtPostman()
        {
            float view = _scroll.viewport.rect.height, most = Mathf.Max(0, _scroll.content.rect.height - view);
            _scroll.content.anchoredPosition = _looksAt = new Vector2(0, -Mathf.Clamp(_postman.rectTransform.anchoredPosition.y - view * _lookAt, 0, most));
        }

        // A roof reaches into the street above, so a street stays a while longer when it leaves at the bottom.
        void LateUpdate()
        {
            if (_houses == null) return;
            float low = -_scroll.content.anchoredPosition.y, high = low + _scroll.viewport.rect.height;
            foreach (var street in _streets)
            {
                float bottom = street.anchoredPosition.y, height = street.rect.height;
                bool seen = bottom < high && bottom + height * _roofs > low;
                if (street.gameObject.activeSelf != seen) street.gameObject.SetActive(seen);
            }
        }

        void OnDestroy() => _walk.Stop();
    }
}
