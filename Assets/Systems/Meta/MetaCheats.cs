using Gamebox.Cheats;

namespace Gamebox.Meta
{
    public static class MetaCheats
    {
        const string Group = "Quests and story";

        public static void Add(CheatList cheats, TaskBook quests, TaskBook achievements, Story story)
        {
            cheats.Add(Group, $"Complete: {quests.Title}", quests.CompleteAll, "quests");
            cheats.Add(Group, $"Complete: {achievements.Title}", achievements.CompleteAll, "star");
            cheats.Add(Group, "Forget dialogs and tutorials", story.Forget, "forget");
        }
    }
}
