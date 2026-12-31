using System;
using System.Collections.Generic;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Plain;

namespace Gamebox.Economy
{
    // Everything that comes back one by one, in one place. A game asks for its own and hands it to its rules.
    public class Refills
    {
        readonly SaveFile _save;
        readonly EconomyAsset _config;
        readonly Clock _clock;
        readonly Inventory _inventory;
        readonly CheatList _cheats;
        readonly Dictionary<string, Refill> _made = new();

        public event Action<RefillAsset> Changed;

        public Refills(SaveFile save, EconomyAsset config, Clock clock, Inventory inventory, CheatList cheats) =>
            (_save, _config, _clock, _inventory, _cheats) = (save, config, clock, inventory, cheats);

        public IRefill Lives => Of(_config.Lives);

        public IRefill Of(RefillAsset asset)
        {
            if (_made.TryGetValue(asset.Id, out var refill)) return refill;
            refill = new Refill(_save.Part<RefillData>(asset.Id), asset.Most, TimeSpan.FromSeconds(asset.Seconds), asset.PlayTime ? null : () => _clock.UtcNow,
                () => { _save.ChangedUrgently(); Changed?.Invoke(asset); }, asset.Start);
            refill.Counted += (by, reason) => _cheats.Note(CheatList.Lives, $"{asset.Item.Title} {by:+0;-0}, now {refill.Count}, from {reason}");
            return _made[asset.Id] = refill;
        }

        // Null = a normal item, which the inventory holds.
        public IRefill Of(ItemAsset item) => Array.Find(_config.Refills, r => r.Item.Is(item)) is { } asset ? Of(asset) : null;

        public bool CanBuy(RefillAsset asset) => asset.Price > 0 && _inventory.Coins >= asset.Price;

        // A pack for coins.
        public bool TryBuy(RefillAsset asset, string reason)
        {
            if (asset.Price <= 0 || !_inventory.TrySpend(_config.Coins, asset.Price, reason)) return false;
            Of(asset).Add(asset.Pack, reason);
            return true;
        }
    }
}
