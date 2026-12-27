using Gamebox.Economy;
using Gamebox.Merge.Rules;

namespace Gamebox.Merge
{
    // The coins that all games share.
    public class Purse : IPurse
    {
        readonly Inventory _inventory;
        readonly ItemAsset _coins;

        public Purse(Inventory inventory, ItemAsset coins) => (_inventory, _coins) = (inventory, coins);

        public int Coins => _inventory.Count(_coins);
        public void Add(int coins) => _inventory.Add(_coins, coins);
        public bool TrySpend(int coins) => _inventory.TrySpend(_coins, coins);
        public bool TryTakeBack(int coins) => _inventory.TryTakeBack(_coins, coins);
    }
}
