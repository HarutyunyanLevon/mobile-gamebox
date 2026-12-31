using System;
using Gamebox.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Economy
{
    public class InventoryRow : MonoBehaviour
    {
        [SerializeField] Image _icon;
        [SerializeField] TMP_Text _title, _text, _count, _price;
        [SerializeField] Button _buy;

        ItemAsset _item;

        public ItemAsset Item => _item;

        public void Setup(ItemAsset item, Action buy)
        {
            _item = item;
            _icon.sprite = item.Icon;
            _title.text = item.Title;
            _price.SetText("{0}", item.Price);
            _buy.gameObject.SetActive(item.Price > 0);
            _buy.Bind(buy);
        }

        // locked = the text while the open game locks it
        public void Refresh(Inventory inventory, Boosters boosters, string locked)
        {
            int opensAfter = boosters.OpensAfter(_item);
            _text.text = opensAfter > 0 ? string.Format(locked, opensAfter) : _item.Text;
            _count.SetText("{0}", inventory.Count(_item));
            _buy.interactable = opensAfter == 0 && inventory.Coins >= _item.Price;
        }
    }
}
