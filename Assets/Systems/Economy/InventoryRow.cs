using System;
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
            _text.text = item.Text;
            _price.SetText("{0}", item.Price);
            _buy.gameObject.SetActive(item.Price > 0);
            _buy.onClick.AddListener(() => buy());
        }

        public void Refresh(Inventory inventory)
        {
            _count.SetText("{0}", inventory.Count(_item));
            _buy.interactable = inventory.Coins >= _item.Price;
        }
    }
}
