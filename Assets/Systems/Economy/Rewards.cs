using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Gamebox.Cheats;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Economy
{
    // Gives items at once and then shows them, so that closing the app in between loses nothing.
    public class Rewards
    {
        readonly Inventory _inventory;
        readonly Refills _refills;
        readonly EconomyAsset _config;
        readonly Windows _windows;
        readonly Flights _flights;
        readonly Counters _counters;
        readonly CheatList _cheats;

        public Rewards(Inventory inventory, Refills refills, EconomyAsset config, Windows windows, Flights flights, Counters counters, CheatList cheats) =>
            (_inventory, _refills, _config, _windows, _flights, _counters, _cheats) = (inventory, refills, config, windows, flights, counters, cheats);

        public void Give(IReadOnlyList<ItemAmount> items, string reason)
        {
            foreach (var amount in items)
                if (_refills.Of(amount.Item) is { } refill) refill.Add(amount.Count, reason);
                else _inventory.Add(amount.Item, amount.Count, reason);
        }

        public Task GiveAndShow(string title, IReadOnlyList<ItemAmount> items, string reason, Vector2? from = null)
        {
            Give(items, reason);
            return Show(title, items, from);
        }

        // What was given before. Small ones fly from a place on the screen (null = its middle) to their counters. A big one, or one that is counted nowhere on the screen, opens the window.
        public Task Show(string title, IReadOnlyList<ItemAmount> items, Vector2? from = null)
        {
            bool flies = items.All(a => a.Count < a.Item.BigFrom && _counters.PlaceOf(a.Item) != null);
            _cheats.Note(CheatList.Wallet, $"Reward \"{title}\" {(flies ? "flies" : "in a window")}: {string.Join(", ", items.Select(a => $"{a.Count} {a.Item.Title}"))}");
            if (!flies) return _windows.Queue<RewardWindow>(w => w.Setup(title, items));
            foreach (var amount in items)
                Fly(amount.Item, amount.Count, from ?? new Vector2(Screen.width, Screen.height) / 2);
            return Task.CompletedTask;
        }

        // What was given before, however much it is: the counter counts it as it lands. to = where nothing on the screen counts it.
        public void Fly(ItemAsset item, int count, Vector2 from, Vector2? to = null)
        {
            if (count <= 0 || (_counters.PlaceOf(item) ?? to) is not { } place) return;
            int pictures = Mathf.Min(count, _config.MostFlying);
            _flights.Shower(item.Icon, pictures, from, place, _config.FlyingSize, _counters.TakeOff(item, count, pictures));
        }
    }
}
