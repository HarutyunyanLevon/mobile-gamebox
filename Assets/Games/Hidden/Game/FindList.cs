using System;
using Gamebox.Hidden.Rules;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.EventSystems;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;

namespace Gamebox.Hidden
{
    // The wishes under the scene. Descriptions need room, so they stand two in a row and the tray gets higher.
    public class FindList : MonoBehaviour
    {
        [SerializeField] RectTransform _tray, _play; // the play area ends where the tray begins
        [SerializeField] GridLayoutGroup _grid;
        [SerializeField] WishCard _card; // copied for each slot
        [SerializeField] float _low = 460, _high = 664, _gap = 24, _side = 1032; // canvas units
        [SerializeField] float _lowCard = 228, _highCard = 204, _hold = 0.3f; // seconds until a card shows large
        [Header("Shown large while held")]
        [SerializeField] GameObject _large;
        [SerializeField] Image _picture, _small, _ground;
        [SerializeField] TMP_Text _word, _clue;
        [SerializeField] Color _shadow = new(0.05f, 0.02f, 0.14f, 0.85f);

        HiddenAsset _asset;
        WishCard[] _cards;
        int _held = -1;
        float _heldFor;
        AsyncOperationHandle<Sprite> _sharp; // the picture of the held card

        public event Action<int, PointerEventData.InputButton> Tapped; // slot

        public void Setup(HiddenAsset asset)
        {
            _asset = asset;
            _cards = new WishCard[asset.Config.Config.Slots];
            for (int i = 0; i < _cards.Length; i++)
            {
                int slot = i;
                _cards[i] = Instantiate(_card, _grid.transform);
                _cards[i].name = $"Wish {i + 1}";
                _cards[i].Setup(asset.Look);
                _cards[i].Held += down => (_held, _heldFor) = (down ? slot : -1, 0);
                _cards[i].Tapped += button => { if (!_large.activeSelf) Tapped?.Invoke(slot, button); };
                _cards[i].gameObject.SetActive(true);
            }
        }

        public void Begin(WishKind kind)
        {
            bool wide = kind == WishKind.Descriptions;
            foreach (var card in _cards) card.Empty();
            _grid.constraintCount = wide ? 2 : _cards.Length;
            _grid.cellSize = new Vector2((_side - _gap * (_grid.constraintCount - 1)) / _grid.constraintCount, wide ? _highCard : _lowCard);
            SetHeight(wide ? _high : _low);
        }

        void SetHeight(float height)
        {
            _tray.sizeDelta = new Vector2(_tray.sizeDelta.x, height);
            _play.offsetMin = new Vector2(_play.offsetMin.x, height);
        }

        public void Show(int slot, Wish wish, SceneView scene, WishKind kind, string owner) => _cards[slot].Show(LookOf(wish, scene, kind, owner));
        public void Stamp(int slot, Action hits) => _cards[slot].Stamp(hits);
        public void Nod(int slot) => _cards[slot].Nod();
        public Vector2 PlaceOf(int slot) => _cards[slot].Middle;

        WishLook LookOf(Wish wish, SceneView scene, WishKind kind, string owner)
        {
            var thing = scene.Data.ThingOf(wish.Thing);
            var family = kind == WishKind.Descriptions ? _asset.FamilyOf(thing.family) : null;
            return new WishLook
            {
                Kind = kind, Picture = family != null ? family : scene.CardOf(thing), Text = kind == WishKind.Words ? thing.title : thing.clue, Owner = _asset.Words.Of(owner).Portrait,
                Large = kind is WishKind.Pictures or WishKind.Outlines ? scene.LargeCardOf(thing) : null,
            };
        }

        // Slots, -1 = none.
        public void Tick(int chosen, int hinted)
        {
            for (int i = 0; i < _cards.Length; i++) _cards[i].Mark(i == chosen, i == hinted);
            bool large = _held >= 0 && _cards[_held].IsShown && (_heldFor += Time.unscaledDeltaTime) >= _hold;
            if (large == _large.activeSelf) return;
            _large.SetActive(large);
            Release();
            if (!large) return;
            _large.transform.localScale = Vector3.one * _asset.Look.LargeFrom;
            Tween.Scale(_large.transform, 1, _asset.Look.LargeTime, Ease.OutBack, useUnscaledTime: true);
            var look = _cards[_held].Look;
            WishCard.Fill(look, _picture, _small, _ground, _word, _clue, _shadow);
            if (look.Large == null) return;
            _sharp = Addressables.LoadAssetAsync<Sprite>(look.Large.RuntimeKey);
            _sharp.Completed += done => { if (done.Equals(_sharp) && done.Result != null) _picture.sprite = done.Result; };
        }

        void Release()
        {
            if (_sharp.IsValid()) _sharp.Release();
            _sharp = default;
        }

        void OnDestroy() => Release();
    }
}
