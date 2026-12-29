#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Linq;
using Gamebox.Cheats;
using Gamebox.Economy;
using Gamebox.Meta;
using Gamebox.Plain;
using UnityEngine;
using VContainer;

namespace Gamebox.Hub
{
    // The hub's cheats: the log of the whole run, and what the player has.
    public partial class HubScreen
    {
        const string Owner = "Hub";

        CheatList _cheats;
        LogConsole _console;

        [Inject]
        public void ConstructCheats(CheatList cheats, Inventory inventory, Lives lives, EconomyAsset economy, Tasks tasks)
        {
            if (cheats.Sides == null) return;
            _cheats = cheats;
            var log = cheats.AppLog;
            _console = new LogConsole(cheats, Owner, log, Array.Empty<string>(), Print, () => LogConsole.Save(log, "hub", log.AsText));

            void Print()
            {
                log.Info($"{inventory.Coins} coins, {lives.Count} of {lives.Max} lives", CheatList.Wallet);
                log.Info(string.Join(", ", economy.Items.Where(i => !i.Is(economy.Coins)).Select(i => $"{i.Title} {inventory.Count(i)}")), CheatList.Wallet);
                PrintTasks(log, tasks.Quests);
                PrintTasks(log, tasks.Achievements);
            }
        }

        static void PrintTasks(Log log, TaskBook book) =>
            log.Info($"{book.Title}: {string.Join(", ", book.Tasks.Select(t => $"{t.Title} {(book.IsClaimed(t) ? "claimed" : $"{book.Progress(t)}/{t.Target}")}"))}", CheatList.Quests);

        partial void CheatsFrame()
        {
            if (_console == null) return;
            _cheats.AppLog.Time = Time.realtimeSinceStartup;
            _console.Refresh();
            _cheats.Sides.KeepBetween(_between);
        }

        partial void RemoveCheats()
        {
            _cheats?.Remove(Owner);
            _console?.Dispose();
        }
    }
}
#endif
