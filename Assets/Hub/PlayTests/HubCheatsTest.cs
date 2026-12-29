using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Hidden;
using Gamebox.Hidden.Rules;
using Gamebox.Hub;
using Gamebox.Match3;
using Gamebox.Match3.Rules;
using Gamebox.Merge;
using Gamebox.Merge.Rules;
using Gamebox.Tiles;
using Gamebox.Tiles.Rules;
using Gamebox.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;
using Object = UnityEngine.Object;
using Result = Gamebox.Match3.Rules.Result;

namespace Gamebox.PlayTests
{
    // The cheats that are the same everywhere: the hub's log, the phone's list, the way between the games and the ready saves.
    public partial class WholeAppTest
    {
        const string GoToGroup = "Go to", States = "Ready states";

        static RootScope Root => Object.FindAnyObjectByType<RootScope>();
        static CheatList Cheats => Root.Container.Resolve<CheatList>();

        static void RunCheat(string group, string name) => Cheats.Run(Cheats.All.First(c => c.Group == group && c.Name == name));
        static bool Logged(string text) => Cheats.Log.Visible.Any(e => e.Text.Contains(text));

        static IEnumerator Arrive(string what)
        {
            yield return Until(() => Root is { Container: { } container } && container.Resolve<Scenes>() is { IsBusy: false, Current: not null }, what);
            yield return new WaitForSecondsRealtime(Settle);
        }

        static IEnumerator Jump(string to)
        {
            RunCheat(GoToGroup, to);
            Assert.True(Root.Container.Resolve<Scenes>().IsBusy, to);
            yield return Arrive(to);
            Assert.True(Cheats.All.First(c => c.Group == GoToGroup && c.Name == to).IsOn(), to);
        }

        static string[] Games => Cheats.All.Where(c => c.Group == GoToGroup && c.Name != "Hub").Select(c => c.Name).ToArray();

        [UnityTest, Timeout(240000)]
        public IEnumerator TheHubHasALog()
        {
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Test"); // room for the cheats beside the hub
            yield return StartInHub();
            var sides = Object.FindAnyObjectByType<CheatSides>();
            sides.IsOpen = true;
            yield return Until(() => sides.Fits, "a wide window");
            Assert.AreSame(Cheats.AppLog, Cheats.Log);
            sides.Press(Key.C);
            RunCheat("Economy", "+1000 coins");
            Assert.True(Logged("+1000, now 1200 (cheat)"), "coins");
            Cheats.RunLast();
            Assert.True(Logged("+1000, now 2200 (cheat)"), "again");
            RunCheat("Economy", "No lives");
            Assert.True(Logged("-1, now 0"), "lives");
            yield return Press("Settings");
            yield return Press("Close");
            Assert.True(Logged("Opened SettingsWindow") && Logged("Closed SettingsWindow"), "windows");
            RunCheat("Quests and story", "Complete: Achievements");
            Assert.True(Cheats.Log.Visible.Any(e => e.Flag == CheatList.Quests), "achievements");
            sides.Press(Key.P);
            Assert.True(Logged("2200 coins, 0 of 5 lives"));
            yield return Wide("hub-cheats");

            yield return OpenMatch3();
            Assert.True(Logged("Scene "), "a game's log tells it too");
            Assert.AreNotSame(Cheats.AppLog, Cheats.Log);
            RunCheat("Economy", "+1 life");
            Assert.True(Logged("+1, now 1"));
            yield return Jump("Hub");
            Assert.True(Logged("+1, now 1"), "the hub keeps all");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ThePhoneHasAllCheatsAndTheLog()
        {
            yield return StartInHub();
            yield return OpenMatch3();
            RunCheat("Go to level", "14");
            var game = Object.FindAnyObjectByType<Match3Game>();
            var panel = Object.FindAnyObjectByType<CheatPanel>();
            int lives = AllLives.Count;
            panel.Toggle();
            yield return Until(() => Find("Everything open"), "the whole list");
            Assert.True(Find("bomb"), "pieces");
            Assert.Greater(Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude).Count(b => b.transform.parent == Find("7").transform.parent && b.transform.position.y == Find("7").transform.position.y), 3, "several in a row");
            string Behind(string name) => Find(name).image.overrideSprite.name;
            string off = Behind("Autoplay");
            Find("Autoplay").onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreNotEqual(off, Behind("Autoplay"), "a switch that is on");
            Find("Again").onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual(off, Behind("Autoplay"), "again = off");

            var field = GameObject.Find("Seed").GetComponent("TMP_InputField"); // the tests don't reference TextMeshPro
            var text = field.GetType().GetProperty("text");
            Assert.AreEqual(Cheats.Seed, text.GetValue(field));
            text.SetValue(field, "1234");
            Find("New board with the seed in the field").onClick.Invoke();
            Assert.AreEqual(1234, Get<int>(game, "_seed"));
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("phone-cheats");

            yield return Press("Log");
            Find("Print the board to the log").onClick.Invoke();
            Cheats.Log.Warning("A warning <b>");
            Find("Swaps").onClick.Invoke();
            Assert.False(Cheats.Log.Shows("Swaps"), "the same filters");
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("phone-cheats-log");
            yield return Press("Log");
            yield return Until(() => Find("3"), "the list again");
            Find("3").onClick.Invoke();
            Assert.AreEqual((false, 2, lives), (panel.IsOpen, Get<int>(game, "_level"), AllLives.Count), "the list closes before a jump");
        }

        // Also out of a running level with a window open: the closed game decides nothing.
        [UnityTest, Timeout(480000)]
        public IEnumerator EveryGameLeadsToEveryOther()
        {
            yield return StartInHub();
            yield return OpenMatch3();
            int lives = AllLives.Count;
            string first = Games[0];
            RunCheat("Go to level", "14");
            Session(Object.FindAnyObjectByType<Match3Game>()).ForceEnd(Result.Lost);
            yield return Until(() => Object.FindAnyObjectByType<LevelFailWindow>(), "the fail window");
            foreach (string to in Games.Skip(1).Append("Hub"))
            {
                yield return Jump(to);
                Assert.AreEqual(lives, AllLives.Count, to);
                Assert.Null(Object.FindAnyObjectByType<LevelFailWindow>(), to);
            }
            Assert.False(Root.Container.Resolve<Windows>().AnyOpen, "nothing is left open in the hub");
            foreach (string from in Games)
                foreach (string to in Games)
                {
                    if (from == to) continue;
                    yield return Jump(from);
                    yield return Jump(to);
                }

            yield return Jump(first);
            Assert.AreEqual(lives - 1, AllLives.Count, "the level that was left costs its life, once");
            RunCheat("Go to level", "1"); // costs no life
            yield return Press("Leave");
            Assert.NotNull(Paused);
            yield return Press("Pause settings"); // over it
            yield return Jump("Hub");
            Assert.Null(Paused);
            yield return Press("Settings");
            Assert.NotNull(Object.FindAnyObjectByType<SettingsWindow>(), "the hub works");
        }

        [UnityTest, Timeout(480000)]
        public IEnumerator ReadyStatesOpenEveryGame()
        {
            yield return StartInHub();
            foreach (var (state, coins) in new[] { ("Middle", 340), ("Everything open", 2450), ("New player", 200) })
            {
                var old = Root;
                RunCheat(States, state);
                yield return Press("No");
                Assert.AreSame(old, Root, "it asks first");
                RunCheat(States, state);
                yield return Until(() => Find("Yes"), "the question");
                yield return new WaitForSecondsRealtime(Settle);
                Find("Yes").onClick.Invoke();
                yield return Until(() => old == null, "the restart");
                yield return Arrive(state);
                Assert.AreEqual(1, Object.FindObjectsByType<RootScope>().Length);
                Assert.NotNull(Object.FindAnyObjectByType<HubScreen>());
                Assert.AreEqual(coins, Root.Container.Resolve<Inventory>().Coins, state);
                foreach (string game in Games)
                {
                    yield return Jump(game);
                    yield return new WaitForSecondsRealtime(1);
                    Screenshots.Take($"state-{state}-{game}".Replace("?", ""));
                    if (state != "Everything open") continue;
                    if (Object.FindAnyObjectByType<MergeScreen>() is { } shop)
                        Assert.AreEqual((8, 3), (Get<MergeState>(shop, "_state").Parts, Get<MergeState>(shop, "_state").Orders.Count));
                    if (Object.FindAnyObjectByType<HiddenScreen>() is { } office)
                        Assert.AreEqual((5, 3), (Get<HiddenGame>(office, "_game").RankOf("office"), Get<HiddenGame>(office, "_game").RepairsOf("office")));
                    if (Object.FindAnyObjectByType<TilesScreen>() is { } town)
                        Assert.True(Get<TilesCareer>(town, "_career") is { Next: 0, LettersWon: 9 } career && Enumerable.Range(0, 5).All(career.IsPageFull));
                }
                yield return Jump("Hub");
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator DeletingTheSaveAsksFirst()
        {
            yield return StartInHub();
            RunCheat("Economy", "+1000 coins");
            RunCheat(CommonCheat.App, "Delete the save and quit");
            RunCheat(CommonCheat.App, "Delete the save and quit");
            yield return Until(() => Find("No"), "the question");
            yield return new WaitForSecondsRealtime(Settle);
            Assert.AreEqual(1, Object.FindObjectsByType<MessageWindow>().Length, "one question");
            yield return Press("No");
            Assert.AreEqual(1200, Root.Container.Resolve<Inventory>().Coins);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator KeysMeanTheSameEverywhere()
        {
            yield return StartInHub();
            var owners = new Dictionary<Key, string>();
            foreach (string place in Games.Prepend("Hub").ToArray())
            {
                if (place != "Hub") yield return Jump(place);
                foreach (var cheat in Cheats.All.Where(c => c.Key != Key.None && c.Common == null))
                {
                    Assert.Null(CommonCheat.MeaningOf(cheat.Key), cheat.Name);
                    Assert.True(!owners.TryGetValue(cheat.Key, out string owner) || owner == cheat.Owner, $"{cheat.Key} is for {owner} and for {cheat.Owner}");
                    owners[cheat.Key] = cheat.Owner;
                }
            }
        }
    }
}
