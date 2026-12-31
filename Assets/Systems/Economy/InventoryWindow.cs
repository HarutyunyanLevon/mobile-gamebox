using System.Collections.Generic;
using UnityEngine;
using VContainer;

namespace Gamebox.Economy
{
    public class InventoryWindow : UI.Window
    {
        const string Reason = "the shop";

        [SerializeField] InventoryRow _row; // copied for each item

        readonly List<InventoryRow> _rows = new();
        Inventory _inventory;

        [Inject]
        public void Construct(Inventory inventory, EconomyAsset config)
        {
            _inventory = inventory;
            foreach (var item in config.Items)
            {
                var row = Instantiate(_row, _row.transform.parent);
                row.gameObject.SetActive(true);
                row.Setup(item, () => inventory.TryBuy(item, Reason));
                _rows.Add(row);
            }
            Refresh(null);
            inventory.Changed += Refresh;
        }

        public void PutFirst(IEnumerable<ItemAsset> items)
        {
            int at = 0;
            foreach (var item in items)
                if (_rows.Find(r => r.Item.Is(item)) is { } row) row.transform.SetSiblingIndex(at++);
        }

        void Refresh(ItemAsset _)
        {
            foreach (var row in _rows) row.Refresh(_inventory);
        }

        protected override void OnDestroy()
        {
            if (_inventory != null) _inventory.Changed -= Refresh;
            base.OnDestroy();
        }
    }
}
