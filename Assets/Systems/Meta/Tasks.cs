using System;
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

        public Tasks(MetaAsset config, SaveFile save, Signals signals, Clock clock, Toasts toasts, Rewards rewards)
        {
            Quests = new TaskBook(config.Quests, save, signals, clock);
            Achievements = new TaskBook(config.Achievements, save, signals, clock);
            Quests.Missed += task => rewards.Give(task.Reward);
            Quests.Completed += task => toasts.Show($"Quest done: {task.Title}");
            Achievements.Completed += task => toasts.Show($"Achievement: {task.Title}");
        }

        public void Dispose()
        {
            Quests.Dispose();
            Achievements.Dispose();
        }
    }
}
