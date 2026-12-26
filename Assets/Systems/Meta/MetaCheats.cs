using System.Collections.Generic;
using Gamebox.Cheats;

namespace Gamebox.Meta
{
    public static class MetaCheats
    {
        const string Group = "Quests and story";

        public static void Add(CheatList cheats, IEnumerable<TaskBook> books, Story story)
        {
            foreach (var book in books) cheats.Add(Group, $"Complete: {book.Title}", book.CompleteAll);
            cheats.Add(Group, "Forget dialogs and tutorials", story.Forget);
        }
    }
}
