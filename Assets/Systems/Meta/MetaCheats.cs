#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Linq;
using Gamebox.Cheats;
using Gamebox.Core;
using UnityEngine;

namespace Gamebox.Meta
{
    // The tabs Quests and Story.
    public static class MetaCheats
    {
        const string Quests = "quests", AllQuests = "allquests", AllAchievements = "allachievements", Pick = "pick", Progress = "progress", Finish = "finish";
        const string Tales = "story", Tell = "tell", StopTelling = "stoptelling", Forget = "forget", Skip = "skip";

        public static void Add(CheatList cheats, Tasks tasks, Story story)
        {
            cheats.Open(Quests);
            cheats.Bind(Quests, AllQuests, tasks.Quests.CompleteAll);
            cheats.Bind(Quests, AllAchievements, tasks.Achievements.CompleteAll);
            TaskAsset picked = null;
            cheats.BindChoices(Quests, Pick, () => tasks.Quests.Tasks.Concat(tasks.Achievements.Tasks).Select(t => new CheatList.Choice(t.Title, () => picked = t, () => picked == t)));
            cheats.Bind(Quests, Finish, () => Set(int.MaxValue));
            cheats.BindAmount(Quests, Progress, Set);

            cheats.Open(Tales);
            cheats.Bind(Tales, Forget, story.Forget);
            cheats.Bind(Tales, Skip, () => story.SkipsAll = !story.SkipsAll, () => story.SkipsAll);
            cheats.Bind(Tales, StopTelling, story.StopTeaching);
            cheats.BindChoices(Tales, Tell, () => story.Tales.Select(t => new CheatList.Choice(t.Id, () => Play(t))));

            void Set(int progress)
            {
                if (picked == null) return;
                (tasks.Quests.Tasks.Contains(picked) ? tasks.Quests : tasks.Achievements).Set(picked, progress);
            }

            // A tutorial shows in the middle of the screen until the cheat that stops it, or until the game teaches something.
            void Play(Story.Tale tale)
            {
                var middle = new Vector2(Screen.width, Screen.height) / 2;
                if (tale.Dialog != null) Background.Run(story.Play(tale.Dialog));
                else story.Teach(tale.Id, tale.Text, middle, middle);
            }
        }
    }
}
#endif
