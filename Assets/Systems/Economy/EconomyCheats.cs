#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Linq;
using Gamebox.Cheats;
using Gamebox.Core;

namespace Gamebox.Economy
{
    // The tabs Wallet, Lives and energy, Boosters and Rewards.
    public static class EconomyCheats
    {
        const string Wallet = "wallet", Coins = "coins", NoCoins = "nocoins";
        const string Lives = "lives", NoLives = "nolives", FillAll = "fill"; // each refill has a cheat with its own id
        const string Boosters = "boosters", Pick = "pick", Amount = "amount", NoItems = "noitems", Items = "items";
        const string Rewards = "rewards", Give = "give";
        const string Reason = "a cheat";

        public static void Add(CheatList cheats, Inventory inventory, Refills refills, Rewards rewards, EconomyAsset config)
        {
            cheats.Open(Wallet);
            cheats.BindAmount(Wallet, Coins, n => Change(config.Coins, n));
            cheats.Bind(Wallet, NoCoins, () => inventory.TryTakeBack(config.Coins, inventory.Coins, Reason));

            cheats.Open(Lives);
            foreach (var asset in config.Refills)
            {
                var refill = refills.Of(asset);
                cheats.BindAmount(Lives, asset.Id, n => refill.Set(Math.Max(0, refill.Count + n), Reason));
            }
            cheats.Bind(Lives, NoLives, () => refills.Lives.Set(0, Reason));
            cheats.Bind(Lives, FillAll, () => { foreach (var asset in config.Refills) refills.Of(asset).Set(Math.Max(asset.Most, refills.Of(asset).Count), Reason); });

            cheats.Open(Boosters);
            var booster = config.Items[0];
            cheats.BindChoices(Boosters, Pick, () => config.Items.Select(i => new CheatList.Choice(i.Title, () => booster = i, () => booster == i)));
            cheats.BindAmount(Boosters, Amount, n => Change(booster, n));
            cheats.BindAmount(Boosters, Items, n => { foreach (var item in config.Items) Change(item, n); });
            cheats.Bind(Boosters, NoItems, () => { foreach (var item in config.Items) Change(item, -inventory.Count(item)); });

            cheats.Open(Rewards);
            var reward = config.Coins;
            var all = config.Items.Prepend(config.Lives.Item).Prepend(config.Coins).ToArray();
            cheats.BindChoices(Rewards, Pick, () => all.Select(i => new CheatList.Choice(i.Title, () => reward = i, () => reward == i)));
            cheats.BindAmount(Rewards, Give, n => { if (n > 0) Background.Run(rewards.GiveAndShow(reward.Title, new[] { new ItemAmount { Item = reward, Count = n } }, Reason)); });

            // Also below zero, but never more than there is.
            void Change(ItemAsset item, int by)
            {
                if (by >= 0) inventory.Add(item, by, Reason);
                else inventory.TryTakeBack(item, (int)Math.Min(-(long)by, inventory.Count(item)), Reason);
            }
        }
    }
}
#endif
