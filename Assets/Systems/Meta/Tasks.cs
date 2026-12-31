using System;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.UI;

namespace Gamebox.Meta
{
    // The two books every game shares; an unlocked achievement shows a toast.
    public class Tasks : IDisposable
    {
        public TaskBook Quests { get; }
        public TaskBook Achievements { get; }

        public Tasks(MetaAsset config, SaveFile save, Signals signals, Clock clock, Toasts toasts, Rewards rewards, CheatList cheats)
        {
            Quests = new TaskBook(config.Quests, save, signals, clock, cheats);
            Achievements = new TaskBook(config.Achievements, save, signals, clock, cheats);
            Quests.Missed += task => rewards.Give(task.Reward, task.Title);
            Quests.Completed += task => toasts.Show(string.Format(config.Quests.Done, task.Title));
            Achievements.Completed += task => toasts.Show(string.Format(config.Achievements.Done, task.Title));
        }

        public void Dispose()
        {
            Quests.Dispose();
            Achievements.Dispose();
        }
    }
}
