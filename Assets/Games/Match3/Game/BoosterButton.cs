using System;
using Gamebox.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Match3
{
    public class BoosterButton : MonoBehaviour
    {
        [SerializeField] Button _button;
        [SerializeField] Image _icon;
        [SerializeField] TMP_Text _count;
        [SerializeField] GameObject _armed; // waits for a tap on the board

        ItemAsset _item;
        Inventory _inventory;

        public bool Armed { get => _armed.activeSelf; set => _armed.SetActive(value); }

        public void Setup(ItemAsset item, Inventory inventory, Action use)
        {
            (_item, _inventory) = (item, inventory);
            _icon.sprite = item.Icon;
            _button.onClick.AddListener(() => use());
            Armed = false;
            Refresh(null);
            inventory.Changed += Refresh;
        }

        void Refresh(ItemAsset _)
        {
            int count = _inventory.Count(_item);
            if (count > 0) _count.SetText("{0}", count);
            else _count.SetText("+");
        }

        void OnDestroy()
        {
            if (_inventory != null) _inventory.Changed -= Refresh;
        }
    }
}
