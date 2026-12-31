using System;
using Gamebox.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Merge
{
    public class BagSlot : MonoBehaviour
    {
        [SerializeField] Button _button;
        [SerializeField] Image _icon;
        [SerializeField] GameObject _lock, _priceRow;
        [SerializeField] TMP_Text _price;

        bool _locked;

        public void Setup(Action take, Action grow)
        {
            _button.Bind(() => (_locked ? grow : take)());
            gameObject.SetActive(true);
        }

        public void ShowPiece(Sprite icon) => Show(icon, false, null);
        public void ShowEmpty() => Show(null, false, null);
        public void ShowLocked(int? price) => Show(null, true, price);

        void Show(Sprite icon, bool locked, int? price)
        {
            _locked = locked;
            (_icon.sprite, _icon.enabled) = (icon, icon != null);
            _button.interactable = icon != null || price != null;
            _lock.SetActive(locked);
            _priceRow.SetActive(price != null);
            if (price is { } p) _price.SetText("{0}", p);
        }
    }
}
