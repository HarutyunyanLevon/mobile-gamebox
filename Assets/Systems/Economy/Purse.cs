using Gamebox.Plain;

namespace Gamebox.Economy
{
    // The player's coins as the rules of a game see them.
    public class Purse : IPurse
    {
        readonly Inventory _inventory;
        readonly ItemAsset _coins;

        public Purse(Inventory inventory, ItemAsset coins) => (_inventory, _coins) = (inventory, coins);

        public int Coins => _inventory.Count(_coins);
        public void Add(int coins, string reason) => _inventory.Add(_coins, coins, reason);
        public bool TrySpend(int coins, string reason) => _inventory.TrySpend(_coins, coins, reason);
        public bool TryTakeBack(int coins, string reason) => _inventory.TryTakeBack(_coins, coins, reason);
    }
}
