using System.Collections.Generic;
using System.Threading.Tasks;
using Gamebox.UI;

namespace Gamebox.Economy
{
    // Gives items at once and then shows them, so that closing the app in between loses nothing.
    public class Rewards
    {
        readonly Inventory _inventory;
        readonly Lives _lives;
        readonly EconomyAsset _config;
        readonly Windows _windows;

        public Rewards(Inventory inventory, Lives lives, EconomyAsset config, Windows windows) =>
            (_inventory, _lives, _config, _windows) = (inventory, lives, config, windows);

        public void Give(IReadOnlyList<ItemAmount> items)
        {
            foreach (var amount in items)
                if (amount.Item.Is(_config.Life)) _lives.Add(amount.Count);
                else _inventory.Add(amount.Item, amount.Count);
        }

        public Task GiveAndShow(string title, IReadOnlyList<ItemAmount> items)
        {
            Give(items);
            return _windows.Queue<RewardWindow>(w => w.Setup(title, items));
        }
    }
}
