#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.Linq;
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
            cheats.Add(CheatList.Shared, Group, $"+{Coins} coins", () => inventory.Add(config.Coins, Coins), "coins");
            cheats.Add(CheatList.Shared, Group, "No coins", () => inventory.TrySpend(config.Coins, inventory.Coins), "nocoins");
            cheats.Add(CheatList.Shared, Group, $"+{Items} of each item", () => { foreach (var item in config.Items) inventory.Add(item, Items); }, "items");
            cheats.Add(CheatList.Shared, Group, "+1 life", () => lives.Add(1), "life");
            cheats.Add(CheatList.Shared, Group, "No lives", () => { while (lives.TrySpend()) { } }, "nolife");
            cheats.Add(CheatList.Shared, Group, "Clock +10 minutes", () => clock.Shift += TimeSpan.FromMinutes(10), "clock");
            cheats.Add(CheatList.Shared, Group, "Clock +1 day", () => clock.Shift += TimeSpan.FromDays(1), "day");
            Tell(cheats, inventory, lives, config);
        }

        // Every change to the log.
        static void Tell(CheatList cheats, Inventory inventory, Lives lives, EconomyAsset config)
        {
            var counts = new Dictionary<string, int>();
            foreach (var item in config.Items.Append(config.Coins)) counts[item.Id] = inventory.Count(item);
            int had = lives.Count;
            inventory.Changed += item =>
            {
                int now = inventory.Count(item);
                counts.TryGetValue(item.Id, out int before);
                counts[item.Id] = now;
                Note(item.Title, now - before, now);
            };
            lives.Changed += () =>
            {
                int now = lives.Count, by = now - had;
                had = now;
                Note(config.Life.Title, by, now);
            };

            void Note(string what, int by, int now)
            {
                if (by != 0) cheats.Note(CheatList.Wallet, $"{what} {by:+0;-0}, now {now}");
            }
        }
    }
}
#endif
