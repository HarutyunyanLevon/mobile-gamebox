using System;
using Gamebox.Cheats;
using Gamebox.Core;

namespace Gamebox.Economy
{
    public static class EconomyCheats
    {
        const string Group = "Economy";
        const int Coins = 1000, Items = 5;

        public static void Add(CheatList cheats, Inventory inventory, Lives lives, EconomyAsset config, Clock clock)
        {
            cheats.Add(Group, $"+{Coins} coins", () => inventory.Add(config.Coins, Coins));
            cheats.Add(Group, "No coins", () => inventory.TrySpend(config.Coins, inventory.Coins));
            cheats.Add(Group, $"+{Items} of each item", () => { foreach (var item in config.Items) inventory.Add(item, Items); });
            cheats.Add(Group, "+1 life", () => lives.Add(1));
            cheats.Add(Group, "No lives", () => { while (lives.TrySpend()) { } });
            cheats.Add(Group, "Clock +10 minutes", () => clock.Shift += TimeSpan.FromMinutes(10));
            cheats.Add(Group, "Clock +1 day", () => clock.Shift += TimeSpan.FromDays(1));
        }
    }
}
