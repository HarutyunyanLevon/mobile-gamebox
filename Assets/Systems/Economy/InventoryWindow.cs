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
        Boosters _boosters;
        string _locked;

        [Inject]
        public void Construct(Inventory inventory, Boosters boosters, EconomyAsset config)
        {
            (_inventory, _boosters, _locked) = (inventory, boosters, config.Locked);
            foreach (var item in config.Items)
            {
                var row = Instantiate(_row, _row.transform.parent);
                row.gameObject.SetActive(true);
                row.Setup(item, () => inventory.TryBuy(item, Reason));
                _rows.Add(row);
            }
            Refresh(null);
            boosters.Changed += Refresh; // also for the coins
        }

        public void PutFirst(IEnumerable<ItemAsset> items)
        {
            int at = 0;
            foreach (var item in items)
                if (_rows.Find(r => r.Item.Is(item)) is { } row) row.transform.SetSiblingIndex(at++);
        }

        void Refresh(ItemAsset _)
        {
            foreach (var row in _rows) row.Refresh(_inventory, _boosters, _locked);
        }

        protected override void OnDestroy()
        {
            if (_boosters != null) _boosters.Changed -= Refresh;
            base.OnDestroy();
        }
    }
}
