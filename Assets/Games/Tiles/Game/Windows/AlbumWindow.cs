using System.Threading.Tasks;
using Gamebox.Core;
using Gamebox.Meta;
using Gamebox.Tiles.Rules;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VContainer;

namespace Gamebox.Tiles
{
    // The album, one page at a time: arrows or a swipe turn it. A page that has become full is celebrated when it is seen first.
    public class AlbumWindow : UI.Window, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        const string PageSeen = "tiles.page.";

        [SerializeField] RectTransform _page;
        [SerializeField] Image _header;
        [SerializeField] Sprite[] _headers; // by page
        [SerializeField] TMP_Text _title, _count, _pays;
        [SerializeField] StampView[] _stamps;
        [SerializeField] GameObject _gold; // around every page of a full album
        [SerializeField] Button _before, _next;
        [SerializeField] float _swipe = 120, _away = 1300, _turnTime = 0.22f; // canvas units; seconds, out and in
        [SerializeField] float _fullDelay = 0.4f, _fullStep = 0.12f;

        TilesCareer _career;
        TilesAsset _asset;
        SoundPlayer _sounds;
        Haptics _haptics;
        Story _story;
        int _shown;
        bool _turning;

        [Inject] public void Construct(SoundPlayer sounds, Haptics haptics, Story story) => (_sounds, _haptics, _story) = (sounds, haptics, story);

        // The first page that is full and has not been seen like that, or -1.
        public static int NewPage(TilesCareer career, TilesAsset asset, Story story)
        {
            for (int page = 0; page < asset.Words.Pages.Length; page++)
                if (career.IsPageFull(page) && story.IsNew(PageSeen + page)) return page;
            return -1;
        }

        public void Setup(TilesCareer career, TilesAsset asset, int page)
        {
            (_career, _asset) = (career, asset);
            _before.onClick.AddListener(() => Background.Run(Turn(-1)));
            _next.onClick.AddListener(() => Background.Run(Turn(1)));
            Show(page);
        }

        protected override void OnOpen() => Celebrate();

        void Show(int page)
        {
            _shown = page;
            _header.sprite = _headers[page];
            _title.text = _asset.Words.Pages[page];
            _count.SetText(_asset.Words.PageCount, (float)_career.FullOn(page), _stamps.Length);
            var config = _asset.Config.Config;
            _pays.text = _career.IsPageFull(page) ? "" : string.Format(_asset.Words.PagePays, config.PageCoins, _asset.Boosters[(int)config.PageGift].Title);
            for (int i = 0; i < _stamps.Length; i++)
                if (page * _stamps.Length + i is var picture) _stamps[i].Show(_asset.Look.Faces[picture], _career.ClearsOf(picture), _career.ClearsNeeded(picture));
            bool all = true;
            for (int i = 0; i < _headers.Length; i++) all &= _career.IsPageFull(i);
            _gold.SetActive(all);
            _before.interactable = page > 0;
            _next.interactable = page < _headers.Length - 1;
        }

        void Celebrate()
        {
            if (!_career.IsPageFull(_shown) || !_story.IsNew(PageSeen + _shown)) return;
            _story.MarkSeen(PageSeen + _shown);
            Background.Run(PlayFull(_shown));
        }

        async Task PlayFull(int page)
        {
            await Tween.Delay(_fullDelay, useUnscaledTime: true);
            foreach (var stamp in _stamps)
            {
                if (this == null || page != _shown) return;
                stamp.Punch();
                _sounds.Play(_asset.AlbumStamp);
                await Tween.Delay(_fullStep, useUnscaledTime: true);
            }
            if (this == null || page != _shown) return;
            _count.text = _asset.Words.PageFull;
            _sounds.Play(_asset.PageFull);
            _haptics.Play(Haptic.Heavy);
        }

        async Task Turn(int by)
        {
            if (_turning) return;
            int to = _shown + by;
            if (to < 0 || to >= _headers.Length) by = 0;
            _turning = true;
            if (by != 0)
            {
                await Tween.UIAnchoredPositionX(_page, -by * _away, _turnTime, Ease.InQuad, useUnscaledTime: true);
                if (this == null) return;
                Show(to);
                _page.anchoredPosition = new Vector2(by * _away, _page.anchoredPosition.y);
            }
            await Tween.UIAnchoredPositionX(_page, 0, _turnTime, Ease.OutQuad, useUnscaledTime: true);
            _turning = false;
            if (this != null) Celebrate();
        }

        float Dragged(PointerEventData e) => (e.position.x - e.pressPosition.x) / _page.lossyScale.x;

        public void OnBeginDrag(PointerEventData _) { }

        public void OnDrag(PointerEventData e)
        {
            if (!_turning) _page.anchoredPosition = new Vector2(Dragged(e), _page.anchoredPosition.y);
        }

        public void OnEndDrag(PointerEventData e)
        {
            float way = Dragged(e);
            Background.Run(Turn(Mathf.Abs(way) < _swipe ? 0 : way < 0 ? 1 : -1));
        }
    }
}
