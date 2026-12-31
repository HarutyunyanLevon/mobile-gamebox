using System.Collections;
using System.Collections.Generic;
using System.IO;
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
using UnityEngine.UIElements;
using VContainer;
using Object = UnityEngine.Object;
using Result = Gamebox.Match3.Rules.Result;

namespace Gamebox.PlayTests
{
    // The cheats that are the same everywhere: the hub's log, the phone's list, the way between the games and the ready saves.
    public partial class WholeAppTest
    {
        const string Match3 = "match3", Hub = "Hub"; // the tab, and the scene

        static RootScope Root => Object.FindAnyObjectByType<RootScope>();
        static CheatList Cheats => Root.Container.Resolve<CheatList>();

        static CheatList.Cheat Cheat(string tab, string id) => Cheats.All.First(c => c.Owner == tab && c.Id == id);
        static CheatList.Choice Choice(string tab, string id, string text) => Cheat(tab, id).Choices().First(c => c.Text == text);
        static void RunCheat(string tab, string id) => Cheats.Run(Cheat(tab, id));
        static void RunCheat(string tab, string id, int amount) => Cheats.Run(Cheat(tab, id), amount);
        static void RunCheat(string tab, string id, string choice) => Cheats.Run(Cheat(tab, id), Choice(tab, id, choice));
        static bool Logged(string text) => Cheats.Log.Visible.Any(e => e.Text.Contains(text));

        // The tests don't reference TextMeshPro.
        static string TextOf(Component text) => (string)text.GetType().GetProperty("text").GetValue(text);

        // Key by key: setting the text would go past the limits of the field.
        static void Type(Component field, string text)
        {
            foreach (char c in text) field.GetType().GetMethod("ProcessEvent").Invoke(field, new object[] { new Event { type = EventType.KeyDown, character = c } });
        }

        static IEnumerator Arrive(string what)
        {
            yield return Until(() => Root is { Container: { } container } && container.Resolve<Scenes>() is { IsBusy: false, Current: not null }, what);
            yield return new WaitForSecondsRealtime(Settle);
        }

        static IEnumerator Jump(string to)
        {
            RunCheat("windows", "scene", to);
            Assert.True(Root.Container.Resolve<Scenes>().IsBusy, to);
            yield return Arrive(to);
            Assert.True(Choice("windows", "scene", to).IsOn(), to);
        }

        static string[] Games => Cheat("windows", "scene").Choices().Select(c => c.Text).Where(t => t != Hub).ToArray();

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
            RunCheat("wallet", "coins", 1000);
            Assert.AreEqual("Coins +1000, now 1200, from a cheat", Cheats.Log.Visible.Last().Text);
            Cheats.RunLast();
            Assert.AreEqual("Coins +1000, now 2200, from a cheat", Cheats.Log.Visible.Last().Text, "again");
            RunCheat("lives", "nolives");
            Assert.True(Logged("-5, now 0"), "lives");
            yield return Press("Settings");
            yield return Press("Close");
            Assert.True(Logged("SettingsWindow opened") && Logged("SettingsWindow closed after"), "windows");
            Assert.True(Logged("Settings on Hub") && Logged("with Close"), "buttons");
            RunCheat("quests", "finish");
            Assert.True(Logged("is done"), "the first one, before any is picked");
            RunCheat("quests", "allachievements");
            Assert.True(Cheats.Log.Visible.Any(e => e.Flag == CheatList.Quests), "achievements");
            sides.Press(Key.P);
            Assert.True(Logged("2200 coins, 0 of 5 lives"));
            yield return Wide("hub-cheats");

            Cheats.Choose("wallet");
            yield return Frames();
            var amount = Object.FindAnyObjectByType<UIDocument>().rootVisualElement.Q<TextField>("coins amount");
            amount.Focus();
            yield return null;
            amount.value = "-200";
            amount.Blur();
            yield return null;
            Assert.AreEqual(2200, Owned.Coins, "leaving the field runs nothing");
            amount.Focus();
            yield return null;
            amount.value = "-200";
            using (var enter = KeyDownEvent.GetPooled('\0', KeyCode.KeypadEnter, EventModifiers.None))
            {
                enter.target = amount;
                amount.SendEvent(enter);
            }
            yield return null;
            Assert.AreEqual((2000, ""), (Owned.Coins, amount.value), "Enter does");
            amount.Blur();

            yield return OpenMatch3();
            Assert.True(Logged("Scene "), "a game's log tells it too");
            Assert.AreNotSame(Cheats.AppLog, Cheats.Log);
            RunCheat("lives", "lives", 1);
            Assert.True(Logged("+1, now 1"));
            yield return Jump("Hub");
            Assert.True(Logged("+1, now 1"), "the hub keeps all");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator ThePhoneHasAllCheatsAndTheLog()
        {
            yield return StartInHub();
            yield return OpenMatch3();
            RunCheat(Match3, CommonCheat.Level, "14");
            var game = Object.FindAnyObjectByType<Match3Game>();
            var panel = Object.FindAnyObjectByType<CheatPanel>();
            int lives = AllLives.Count;
            panel.Toggle();
            yield return Until(() => Find("New board with the seed in the field") && Find("bomb"), "the game's tab, with its pieces");
            foreach (string tab in Cheats.Tabs.Select(t => t.Id).ToArray())
            {
                Find($"tab {tab}").onClick.Invoke();
                yield return null;
                yield return null;
                Assert.AreEqual(tab, Cheats.Tab.Id);
            }
            Find("tab savefile").onClick.Invoke();
            yield return Until(() => Find("Everything open"), "the ready states");
            Find("tab wallet").onClick.Invoke();
            yield return Until(() => Find("coins 100"), "the coins");
            int coins = Root.Container.Resolve<Inventory>().Coins;
            Find("coins 100").onClick.Invoke();
            Assert.True(panel.IsOpen, "an amount");
            var other = GameObject.Find("coins amount").GetComponent("TMP_InputField"); // the tests don't reference TextMeshPro
            Type(other, "-7");
            Assert.AreEqual("-7", TextOf(other), "also below zero");
            ((UnityEngine.Events.UnityEvent<string>)other.GetType().GetProperty("onSubmit").GetValue(other)).Invoke("-7");
            Assert.AreEqual(coins + 93, Root.Container.Resolve<Inventory>().Coins, "any number");
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("phone-cheats-wallet");
            Find("tab match3").onClick.Invoke();
            yield return Until(() => Find("bomb"), "pieces");
            Assert.Greater(Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude).Count(b => b.transform.parent == Find("7").transform.parent && b.transform.position.y == Find("7").transform.position.y), 3, "several in a row");
            string Behind(string name) => Find(name).image.overrideSprite.name;
            string off = Behind("Autoplay");
            Find("Autoplay").onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreNotEqual(off, Behind("Autoplay"), "a switch that is on");
            Assert.True(panel.IsOpen, "a switch");
            Find("again").onClick.Invoke();
            yield return null;
            yield return null;
            Assert.AreEqual(off, Behind("Autoplay"), "again = off");

            var field = GameObject.Find("Seed").GetComponent("TMP_InputField");
            var text = field.GetType().GetProperty("text");
            Assert.AreEqual(Cheats.Seed, text.GetValue(field));
            text.SetValue(field, "1234");
            Find("New board with the seed in the field").onClick.Invoke();
            Assert.AreEqual((1234, false), (Get<int>(game, "_seed"), panel.IsOpen), "the new board is behind the list");
            panel.Toggle();
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("phone-cheats");

            yield return Press("log");
            Find("Print the board").onClick.Invoke();
            Cheats.Log.Warning("A warning <b>");
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("phone-cheats-log");
            Type(GameObject.Find("search").GetComponent("TMP_InputField"), "a warning <b>");
            Assert.AreEqual("a warning <b>", Cheats.Search, "letters, and more than ten");
            Assert.AreEqual("A warning <b>", Cheats.Log.Visible.Single().Text);
            Cheats.Search = "";
            Assert.Null(Find("filter Swaps"), "closed at first");
            Find("filters").onClick.Invoke();
            yield return Until(() => Find("filter Swaps"), "the filters");
            Find("filter Swaps").onClick.Invoke();
            Assert.False(Cheats.Log.Shows("Swaps"), "the same filters");
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("phone-cheats-filters");
            yield return Press("log");
            yield return Until(() => Find("3"), "the list again");
            Find("3").onClick.Invoke();
            Assert.AreEqual((false, 2, lives), (panel.IsOpen, Get<int>(game, "_level"), AllLives.Count), "the list closes before a jump");
        }

        // Only when the result is behind it. A question is answered first.
        [UnityTest, Timeout(240000)]
        public IEnumerator ThePhonesListClosesToShowTheResult()
        {
            yield return StartInHub();
            var panel = Object.FindAnyObjectByType<CheatPanel>();
            Cheats.Choose("savefile");
            panel.Toggle();
            yield return Until(() => Find("New player"), "the ready states");
            Find("New player").onClick.Invoke();
            Assert.False(panel.IsOpen, "it would cover the question");
            yield return Until(() => Find("No"), "the question");
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("phone-cheats-question");
            yield return Press("No");
            Assert.True(panel.IsOpen, "nothing was done");
            Find("again").onClick.Invoke();
            yield return Until(() => Find("Yes"), "the question again");
            var old = Root;
            yield return Press("Yes");
            yield return Until(() => old == null, "the restart");
            yield return Arrive(Hub);
            panel = Object.FindAnyObjectByType<CheatPanel>();
            Assert.False(panel.IsOpen);

            yield return OpenMatch3();
            RunCheat(Match3, CommonCheat.Level, "14");
            var game = Object.FindAnyObjectByType<Match3Game>();
            var board = Session(game);
            yield return Tap("New board from a new seed", closes: true);
            Assert.AreNotSame(board, board = Session(game));
            yield return Tap("again", closes: true);
            Assert.AreNotSame(board, Session(game));
            yield return Tap("Save the board", closes: false);
            yield return Tap("again", closes: false);
            yield return Tap("Load the saved board, also of another level", closes: true);
            yield return Tap("Show a possible move", closes: true);
            yield return Tap("Time and moves do not run out", closes: false);
            yield return Tap("again", closes: false);
            yield return Tap("Win", closes: true);
            yield return Until(() => Object.FindAnyObjectByType<RewardWindow>(), "the first win");

            IEnumerator Tap(string name, bool closes)
            {
                if (!panel.IsOpen) panel.Toggle();
                yield return Until(() => Find(name), name);
                Find(name).onClick.Invoke();
                Assert.AreEqual(!closes, panel.IsOpen, name);
                yield return null;
            }
        }

        // Also out of a running level with a window open: the closed game decides nothing.
        [UnityTest, Timeout(480000)]
        public IEnumerator EveryGameLeadsToEveryOther()
        {
            yield return StartInHub();
            yield return OpenMatch3();
            int lives = AllLives.Count;
            string first = Games[0];
            RunCheat(Match3, CommonCheat.Level, "14");
            var level = Session(Object.FindAnyObjectByType<Match3Game>());
            yield return Until(() => level.Elapsed > 0, "the clock");
            RunCheat("windows", CommonCheat.Window, "RewardWindow");
            yield return Until(() => Object.FindAnyObjectByType<RewardWindow>(), "a sample");
            float elapsed = level.Elapsed;
            yield return new WaitForSecondsRealtime(Settle);
            Assert.AreEqual(elapsed, level.Elapsed, "a sample stops the level");
            Object.FindAnyObjectByType<RewardWindow>().Close();
            yield return Until(() => level.Elapsed > elapsed, "it goes on");
            level.ForceEnd(Result.Lost);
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
            RunCheat(Match3, CommonCheat.Level, "1"); // costs no life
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
                RunCheat("savefile", "state", state);
                yield return Press("No");
                Assert.AreSame(old, Root, "it asks first");
                RunCheat("savefile", "state", state);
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
                    foreach (var (tab, window) in new[] { ("merge", "BookWindow"), ("hidden", "VisitWindow") })
                    {
                        if (Cheats.Tabs.All(t => t.Id != tab)) continue;
                        RunCheat(tab, CommonCheat.Window, window);
                        yield return Until(() => GameObject.Find($"{window}(Clone)"), window);
                        yield return new WaitForSecondsRealtime(2 * Settle);
                        Screenshots.Take($"sample-{window}");
                        yield return null;
                        Object.FindAnyObjectByType<UI.Window>().Close();
                        yield return new WaitForSecondsRealtime(Settle);
                    }
                }
                yield return Jump("Hub");
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator DeletingTheSaveAsksFirst()
        {
            yield return StartInHub();
            RunCheat("wallet", "coins", 1000);
            RunCheat("savefile", "delete");
            RunCheat("savefile", "delete");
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
            var meanings = new Dictionary<Key, string>();
            foreach (string place in Games.Prepend(Hub).ToArray())
            {
                if (place != Hub) yield return Jump(place);
                Cheats.Check(); // an error in the log fails the test: something in a sheet that no code does
                foreach (var tab in Cheats.Tabs) Assert.IsNotEmpty(Cheats.In(tab), tab.Id);
                Assert.AreEqual(place == Hub ? 0 : 1, Cheats.Tabs.Count(t => t.Order == 0), $"{place}: the open game's tab, and no other");
                foreach (var cheat in Cheats.All.Where(c => c.Key != Key.None))
                {
                    Assert.True(!meanings.TryGetValue(cheat.Key, out string id) || id == cheat.Id, $"{cheat.Key} is for {id} and for {cheat.Id}");
                    meanings[cheat.Key] = cheat.Id;
                }
            }
        }

        // With texts and numbers of its own: nothing is paid, spent or saved, and the systems work as before.
        [UnityTest, Timeout(480000)]
        public IEnumerator EveryWindowOpensWithSampleData()
        {
            yield return StartInHub();
            yield return OpenMatch3();
            var inventory = Root.Container.Resolve<Inventory>();
            Root.Container.Resolve<SaveFile>().Write();
            string save = File.ReadAllText(Path.Combine(SaveFile.Folder, "save.json"));
            foreach (string tab in new[] { "windows", Match3 })
                foreach (string window in Cheat(tab, CommonCheat.Window).Choices().Select(c => c.Text).ToArray())
                {
                    RunCheat(tab, CommonCheat.Window, window);
                    yield return Until(() => GameObject.Find($"{window}(Clone)"), window);
                    yield return new WaitForSecondsRealtime(Settle);
                    Screenshots.Take($"sample-{window}");
                    foreach (string button in new[] { "Buy", "Claim", "Continue" }) Find(button)?.onClick.Invoke();
                    yield return new WaitForSecondsRealtime(Settle);
                    while (Object.FindAnyObjectByType<UI.Window>() is { } open)
                    {
                        open.Close();
                        yield return new WaitForSecondsRealtime(Settle);
                    }
                    Assert.False(Root.Container.Resolve<Windows>().AnyOpen, window);
                }
            Assert.AreEqual((200, 5), (inventory.Coins, AllLives.Count));
            Root.Container.Resolve<SaveFile>().Write();
            Assert.AreEqual(save, File.ReadAllText(Path.Combine(SaveFile.Folder, "save.json")));
        }

        // A small reward flies to its counter, a big one and one that is counted nowhere open the window. Both are given before.
        [UnityTest, Timeout(240000)]
        public IEnumerator RewardsFlyOrOpenAWindow()
        {
            yield return StartInHub();
            var inventory = Root.Container.Resolve<Inventory>();
            RunCheat("rewards", "pick", "Coins");
            RunCheat("rewards", "give", 20);
            Assert.AreEqual(220, inventory.Coins);
            Assert.True(Logged("flies"));
            yield return CountsAsTheyLand(200, 220, "reward-flies");
            Assert.Null(Object.FindAnyObjectByType<RewardWindow>());
            RunCheat("rewards", "give", 500);
            Assert.AreEqual(720, inventory.Coins);
            yield return Press("Collect");
            RunCheat("rewards", "pick", "Hammer");
            RunCheat("rewards", "give", 1);
            yield return Press("Collect");
            Assert.AreEqual(720, inventory.Coins, "shown, not given twice");
        }

        static int Flying => Get<Flights>(Root, "_flights").GetComponentsInChildren<UnityEngine.UI.Image>().Length;
        static int CoinsShown => int.Parse(TextOf(Get<Component>(Object.FindAnyObjectByType<CoinsLabel>(), "_count")));

        // From the frame in which they take off: the old sum until the first one is there, the new sum with the last one.
        static IEnumerator CountsAsTheyLand(int from, int to, string shot = null)
        {
            int all = Flying, last = from;
            Assert.Greater(all, 1);
            for (int left = all; ; left = Flying)
            {
                int shown = CoinsShown;
                if (left == all) Assert.AreEqual(from, shown, "none has landed");
                else if (left > 0) Assert.That(shown, Is.InRange(last, to - 1).And.GreaterThan(from), $"{left} still fly");
                if (left == 0) { Assert.AreEqual(to, shown, "all have landed"); yield break; }
                if (left < all && shot != null) { Screenshots.Take(shot); shot = null; }
                last = shown;
                yield return null;
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator WhatFliesIsCountedOnceWhateverHappens()
        {
            yield return StartInHub();
            var inventory = Root.Container.Resolve<Inventory>();
            RunCheat("rewards", "pick", "Coins");
            RunCheat("rewards", "give", 20);
            int all = Flying;
            yield return Until(() => Flying < all, "the first one");
            int shown = CoinsShown;
            RunCheat("rewards", "give", 30);
            Assert.AreEqual((250, shown), (inventory.Coins, CoinsShown), "a second reward");
            yield return Until(() => Flying == 0, "both");
            Assert.AreEqual(250, CoinsShown);

            // Several in one frame, as when the shop pays for three orders
            var rewards = Root.Container.Resolve<Rewards>();
            var coins = Get<EconomyAsset>(Root, "_economy").Coins;
            foreach (int count in new[] { 4, 30, 16 }) inventory.Add(coins, count, "a test");
            foreach (int count in new[] { 4, 30, 16 }) rewards.Fly(coins, count, default);
            yield return CountsAsTheyLand(250, 300);
            Assert.True(inventory.TrySpend(coins, 50, "a test"));
            yield return new WaitForSecondsRealtime(Settle);
            Assert.AreEqual(250, CoinsShown);

            // Less motion, time that stands still, and a window over them
            Root.Container.Resolve<Settings>().ReduceMotion = true;
            Time.timeScale = 0;
            RunCheat("rewards", "give", 20);
            Find("Settings").onClick.Invoke();
            yield return CountsAsTheyLand(250, 270);
            Time.timeScale = 1;
            yield return Press("Close");

            RunCheat("rewards", "give", 20);
            Assert.True(inventory.TrySpend(coins, 100, "a test"));
            yield return Until(() => Flying == 0, "those of the third");
            yield return new WaitForSecondsRealtime(Settle);
            Assert.AreEqual((190, 190), (inventory.Coins, CoinsShown), "spent while they flew");

            RunCheat("rewards", "give", 20);
            Get<Flights>(Root, "_flights").LandAll();
            Assert.AreEqual((0, 210), (Flying, CoinsShown), "all at once");

            // The scene closes in the middle
            int left = -1;
            Root.Container.Resolve<Scenes>().Opened += _ => left = Flying;
            RunCheat("rewards", "give", 20);
            yield return Jump(Games[1]);
            Assert.AreEqual((0, 0), (left, Flying), "none flies over the next scene");
            Assert.AreEqual((230, 230), (inventory.Coins, CoinsShown));
        }

        // The same button in the hub and in a game, there with the game's own first.
        [UnityTest, Timeout(240000)]
        public IEnumerator TheGameHasItsQuestsFirst()
        {
            yield return StartInHub();
            RunCheat("quests", "allquests");
            yield return OpenMatch3();
            yield return Press("Quests");
            Screenshots.Take("quests-match3");
            yield return Press("Close");
            RunCheat("story", "tell", "match3.combo");
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("tutorial-by-cheat");
            Assert.True(Logged("Tutorial match3.combo"));
            yield return Jump(Hub);
            Assert.True(Logged("Tutorial match3.combo"));
            Assert.IsEmpty(Root.Container.Resolve<Meta.Story>().Tales, "the closed game tells nothing");
        }
    }
}
