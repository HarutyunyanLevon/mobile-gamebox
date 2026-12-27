using Gamebox.Economy;
using Gamebox.Merge.Rules;

namespace Gamebox.Merge
{
    public class ShopPurse : Purse, IShopPurse
    {
        public ShopPurse(Inventory inventory, ItemAsset coins) : base(inventory, coins) { }
    }
}
