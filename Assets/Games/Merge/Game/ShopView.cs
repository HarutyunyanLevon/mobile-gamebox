using System;
using System.Threading.Tasks;
using Gamebox.Merge.Rules;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Merge
{
    // The shop, which is repaired part by part for coins.
    public class ShopView : MonoBehaviour
    {
        [Serializable]
        class Part { public string Id; public Image Old, Fresh; }

        [SerializeField] CanvasGroup _group;
        [SerializeField] Part[] _parts;
        [SerializeField] TMP_Text _next, _price, _gift, _done;
        [SerializeField] Image _giftIcon;
        [SerializeField] GameObject _offer; // the next part; hidden once all is done
        [SerializeField] Button _restore, _close;
        [SerializeField] Image _flash;
        [SerializeField] Transform _hintPlace;
        [SerializeField] float _fade = 0.25f, _pop = 0.5f, _from = 0.7f, _flashTime = 0.6f;
        [SerializeField] Vector2 _handAt = new(150, -48); // on the repair button, from its middle: beside the price

        MergeGame _game;
        MergeAsset _asset;

        public bool IsOpen { get; private set; }
        public Vector2 HintPlace => _hintPlace.position;
        public Vector2 RestoreButton => _restore.transform.parent.TransformPoint(_restore.transform.localPosition + (Vector3)_handAt); // stays while the button is pressed in

        public void Setup(MergeAsset asset, Action restore, Action close)
        {
            _asset = asset;
            _restore.onClick.AddListener(() => restore());
            _close.onClick.AddListener(() => close());
        }

        public void Show(MergeGame game)
        {
            _game = game;
            for (int i = 0; i < _parts.Length; i++) ShowPart(_parts[i], Array.FindIndex(game.Config.Parts, p => p.Id == _parts[i].Id) < game.Restored);
            Refresh();
        }

        static void ShowPart(Part part, bool fresh)
        {
            part.Old.gameObject.SetActive(!fresh);
            part.Fresh.gameObject.SetActive(fresh);
        }

        public void Refresh()
        {
            var next = _game.NextPart;
            _offer.SetActive(next != null);
            _done.gameObject.SetActive(next == null);
            if (next == null) return;
            _next.text = next.Title;
            _price.SetText("{0}", next.Price);
            _restore.interactable = _game.Coins >= next.Price;
            _gift.SetText("+{0}", next.Energy);
            _giftIcon.enabled = next.Generator != "";
            if (next.Generator != "") _giftIcon.sprite = _asset.Look.SpriteOf(next.Generator, 1);
        }

        public void SetOpen(bool open)
        {
            if (IsOpen == open) return;
            IsOpen = open;
            if (open) { gameObject.SetActive(true); Refresh(); }
            Tween.StopAll(_group);
            var fade = Tween.Alpha(_group, open ? 1 : 0, _fade, useUnscaledTime: true);
            if (!open) fade.OnComplete(gameObject, o => o.SetActive(false));
        }

        // The new part pops up in a flash of light.
        public async Task Restore(string id)
        {
            var part = Array.Find(_parts, p => p.Id == id);
            ShowPart(part, true);
            _flash.transform.position = part.Fresh.transform.position;
            _flash.gameObject.SetActive(true);
            _ = Tween.Alpha(_flash, 1, 0, _flashTime, useUnscaledTime: true).OnComplete(_flash, f => f.gameObject.SetActive(false));
            await Tween.Scale(part.Fresh.transform, _from, 1, _pop, Ease.OutBack, useUnscaledTime: true);
        }
    }
}
