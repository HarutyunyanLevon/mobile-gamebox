#if UNITY_EDITOR || DEVELOPMENT_BUILD
using Gamebox.Cheats;

namespace Gamebox.Meta
{
    public static class MetaCheats
    {
        const string Group = "Quests and story";

        public static void Add(CheatList cheats, TaskBook quests, TaskBook achievements, Story story, TutorialOverlay tutorial)
        {
            cheats.Add(CheatList.Shared, Group, $"Complete: {quests.Title}", quests.CompleteAll, "quests");
            cheats.Add(CheatList.Shared, Group, $"Complete: {achievements.Title}", achievements.CompleteAll, "star");
            cheats.Add(CheatList.Shared, Group, "Forget dialogs and tutorials", story.Forget, "forget");
            cheats.AddChip(CheatList.Shared, Group, "Skip all tutorials", () => { if (story.SkipsAll = !story.SkipsAll) tutorial.Hide(); }, () => story.SkipsAll);
            Tell(quests);
            Tell(achievements);

            void Tell(TaskBook book)
            {
                book.Completed += task => cheats.Note(CheatList.Quests, $"{book.Title}: {task.Title} is done");
                book.Claimed += task => cheats.Note(CheatList.Quests, $"{book.Title}: {task.Title} is claimed");
                book.Missed += task => cheats.Note(CheatList.Quests, $"{book.Title}: {task.Title} was not claimed in its day, its reward comes by itself");
            }
        }
    }
}
#endif
