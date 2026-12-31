using System;
using System.Collections.Generic;
using Gamebox.Cheats;
using Gamebox.Core;

namespace Gamebox.Economy
{
    // What a player can use in a level. The inventory holds how many; the open game says what is locked, and when one has worked.
    public class Boosters
    {
        readonly Inventory _inventory;
        readonly Signals _signals;
        readonly CheatList _cheats;
        readonly Dictionary<string, int> _opensAfter = new();

        public event Action<ItemAsset> Changed; // how many, or its lock. Null = every lock

        public Boosters(Inventory inventory, Signals signals, CheatList cheats)
        {
            (_inventory, _signals, _cheats) = (inventory, signals, cheats);
            inventory.Changed += item => Changed?.Invoke(item);
        }

        public int Count(ItemAsset item) => _inventory.Count(item);

        // The level that opens it, 0 = open.
        public int OpensAfter(ItemAsset item) => _opensAfter.TryGetValue(item.Id, out int level) ? level : 0;

        public void Lock(ItemAsset item, int opensAfter)
        {
            if (OpensAfter(item) == opensAfter) return;
            _opensAfter[item.Id] = opensAfter;
            _cheats.Note(CheatList.Boosters, opensAfter > 0 ? $"{item.Title} is locked until after level {opensAfter}" : $"{item.Title} is open");
            Changed?.Invoke(item);
        }

        // For a game that locks some, when it closes.
        public void OpenAll()
        {
            _opensAfter.Clear();
            Changed?.Invoke(null);
        }

        // From a level that opens it, or from a cheat.
        public void Give(ItemAsset item, int count, string reason) => _inventory.Add(item, count, reason);

        public bool CanUse(ItemAsset item) => OpensAfter(item) == 0 && Count(item) > 0;

        // Call it when the booster has worked, not when it was tapped. free = the game gave this one: nothing is spent.
        public bool TryUse(ItemAsset item, string reason, bool free = false)
        {
            if (!free && !(CanUse(item) && _inventory.TrySpend(item, 1, reason))) return false;
            Used(item, reason, free);
            return true;
        }

        // Buys one first if there is none. evenLocked = this way to use it is open before the level that opens it.
        public bool TryUseOrBuy(ItemAsset item, string reason, bool evenLocked = false)
        {
            if (OpensAfter(item) > 0 && !evenLocked) return false;
            if ((Count(item) == 0 && !_inventory.TryBuy(item, reason)) || !_inventory.TrySpend(item, 1, reason)) return false;
            Used(item, reason, false);
            return true;
        }

        void Used(ItemAsset item, string reason, bool free)
        {
            _cheats.Note(CheatList.Boosters, $"{item.Title} used{(free ? " for free" : "")}, {Count(item)} left, {reason}");
            _signals.Send(SignalKind.BoosterUsed, item.Id);
        }
    }
}
