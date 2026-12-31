using System;
using System.Collections.Generic;
using Gamebox.Cheats;
using Gamebox.Core;

namespace Gamebox.Economy
{
    // How many of each item the player owns, coins included. What comes back by itself is in Refills. reason = a short text for the log, such as "level 5".
    public class Inventory
    {
        [Serializable] class Entry { public string Id; public int Count; }
        [Serializable] class Data { public bool Started; public List<Entry> Items = new(); }

        readonly SaveFile _save;
        readonly EconomyAsset _config;
        readonly Signals _signals;
        readonly CheatList _cheats;
        readonly Data _data;

        public event Action<ItemAsset> Changed;

        public Inventory(SaveFile save, EconomyAsset config, Signals signals, CheatList cheats)
        {
            (_save, _config, _signals, _cheats) = (save, config, signals, cheats);
            _data = save.Part<Data>("inventory");
            if (_data.Started) return;
            _data.Started = true;
            foreach (var amount in config.Start) Add(amount.Item, amount.Count, "the start");
        }

        public int Coins => Count(_config.Coins);
        public int Count(ItemAsset item) => _data.Items.Find(e => e.Id == item.Id)?.Count ?? 0;

        public void Add(ItemAsset item, int count, string reason)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            Change(item, count, reason);
        }

        public bool TrySpend(ItemAsset item, int count, string reason)
        {
            if (!TryTakeBack(item, count, reason)) return false;
            if (item.Is(_config.Coins)) _signals.Send(SignalKind.CoinsSpent, amount: count);
            return true;
        }

        // For undoing an Add: does not count as spending.
        public bool TryTakeBack(ItemAsset item, int count, string reason)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (Count(item) < count) return false;
            Change(item, -count, reason);
            return true;
        }

        public bool TryBuy(ItemAsset item, string reason)
        {
            if (item.Price <= 0 || !TrySpend(_config.Coins, item.Price, reason)) return false;
            Add(item, 1, reason);
            return true;
        }

        void Change(ItemAsset item, int by, string reason)
        {
            var entry = _data.Items.Find(e => e.Id == item.Id);
            if (entry == null) _data.Items.Add(entry = new Entry { Id = item.Id });
            entry.Count = (int)Math.Min(int.MaxValue, (long)entry.Count + by);
            _save.ChangedUrgently();
            if (by != 0) _cheats.Note(CheatList.Wallet, $"{item.Title} {by:+0;-0}, now {entry.Count}, from {reason}");
            Changed?.Invoke(item);
        }
    }
}
