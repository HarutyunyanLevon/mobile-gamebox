using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Hub;
using Gamebox.Match3;
using Gamebox.Match3.Rules;
using Gamebox.Plain;
using Gamebox.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Gamebox.PlayTests
{
    // Plays the app as a new player: hub, windows, a level that is lost, continued and won, and back. Any error in the log fails it.
    public partial class WholeAppTest
    {
        const float Patience = 20, Settle = 0.6f; // seconds
        const int Mix = 13; // the last level: every kind of piece

        // A new player's empty folder, inside the project: the save of whoever runs this is never touched, and two copies of the project can be tested at once.
        [SetUp]
        public void UseOwnSave()
        {
            string folder = Path.GetFullPath("Temp/TestSave");
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            SaveFile.Folder = folder;
        }

        // The tests also run in the background of somebody's work.
        [SetUp]
        public void Mute() => AudioListener.volume = 0;

        [TearDown]
        public void Unmute() => AudioListener.volume = 1;

        // The played game goes away first: nothing of it may write any more, or run beside the next test.
        [UnityTearDown]
        public IEnumerator RestoreSave()
        {
            foreach (var root in Object.FindObjectsByType<RootScope>(FindObjectsInactive.Include)) Object.DestroyImmediate(root.gameObject);
            var played = Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt).ToArray();
            SceneManager.SetActiveScene(SceneManager.CreateScene($"Empty {Time.frameCount}"));
            foreach (var scene in played) yield return SceneManager.UnloadSceneAsync(scene);
            SaveFile.Folder = null;
            Time.timeScale = 1; // a test that failed may have stopped it
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator PlaysFromTheHubToAWonLevelAndBack()
        {
            yield return StartInHub();
            Shoot("hub");
            foreach (string window in new[] { "Quests", "Achievements", "Boosters", "Settings" })
            {
                yield return Press(window);
                Screenshots.Take(window);
                yield return Press("Close");
            }

            yield return OpenMatch3();
            Shoot("levels");
            var game = Object.FindAnyObjectByType<Match3Game>();
            yield return OpenMix();
            Screenshots.Take("start");
            yield return Press("Play");
            Shoot("board");

            var swap = typeof(Match3Game).GetMethod("Swap", BindingFlags.NonPublic | BindingFlags.Instance);
            for (int i = 0; i < 5 && !Session(game).IsOver; i++) // too few to win
            {
                if (Session(game).TakesInput && Matcher.FindMove(Session(game).Sim.Board) is var (a, b)) swap.Invoke(game, new object[] { a, b });
                yield return new WaitForSecondsRealtime(0.35f);
            }
            Assert.Greater(Session(game).Score, 0);
            Screenshots.Take("playing");

            yield return Press("Shuffle");
            yield return Until(() => !Session(game).Sim.Reshuffling, "the reshuffle");
            yield return Press("Leave");
            Screenshots.Take("leave");
            yield return Press("Go on");

            var extra = Get<Match3Asset>(game, "_game").Extra;
            Owned.TryTakeBack(extra, Owned.Count(extra), "a test"); // going on costs coins
            int coins = Owned.Coins;
            Session(game).ForceEnd(Result.Lost);
            yield return Until(() => Find("Continue"), "the fail window");
            Assert.NotNull(Object.FindAnyObjectByType<LevelFailWindow>().GetComponentInChildren<CoinsLabel>(), "it shows the coins");
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("lost");
            yield return Press("Continue");
            Assert.False(Session(game).IsOver);
            Assert.AreEqual(coins - extra.Price, Owned.Coins);

            Session(game).ForceEnd(Result.Won);
            yield return Until(() => Find("Collect"), "the reward");
            yield return new WaitForSecondsRealtime(2 * Settle);
            Screenshots.Take("reward");
            yield return Press("Collect");
            yield return Until(() => Find("Levels"), "the win window");
            yield return new WaitForSecondsRealtime(3 * Settle);
            Screenshots.Take("won");
            yield return Press("Levels");
            yield return Press("Home");
            yield return Until(() => Object.FindAnyObjectByType<HubScreen>(), "the hub");
            yield return new WaitForSecondsRealtime(Settle);
        }

        // The tips about bonuses, and the way from inside a level to the hub: when it is lost by that, and when it is won already.
        [UnityTest, Timeout(240000)]
        public IEnumerator TellsAboutBonusesAndGoesHomeFromALevel()
        {
            yield return StartInHub();
            yield return Press("Settings");
            Toggle Motion() => Object.FindObjectsByType<Toggle>(FindObjectsInactive.Exclude).Single(t => t.name == "Reduce motion");
            Assert.False(Motion().isOn, "off at first");
            Motion().isOn = true;
            yield return new WaitForSecondsRealtime(Settle);
            Shoot("reduce-motion");
            yield return Press("Close");
            yield return Press("Settings");
            Assert.True(Motion().isOn, "remembered");
            Motion().isOn = false;
            yield return Press("Close");

            yield return OpenMatch3();
            yield return OpenMix();
            yield return Press("Play");
            var game = Object.FindAnyObjectByType<Match3Game>();
            var session = Session(game);
            var board = session.Sim.Board;
            session.Extend(200, 200);
            foreach (var (type, _) in session.GoalsLeft.ToArray()) session.SetGoal(type, 999); // the bonuses below must not win it
            string Lesson() => Get<(string Id, Cell, Cell)?>(game, "_lesson")?.Id;
            IEnumerator Rest() => Until(() => session.Sim.AllIdle(), "a resting board");
            (Cell, Cell) PlacePair(string left, string right)
            {
                bool Free(Cell c) => board.InBounds(c) && board.CanSwap(c) && board[c].Type.IsPlain;
                var a = board.Cells.Where(c => c.Col is > 0 and < 6 && Free(c) && Free(new Cell(c.Row, c.Col + 1))).OrderBy(c => Mathf.Abs(c.Row - 4)).First();
                var b = new Cell(a.Row, a.Col + 1);
                var types = Get<Dictionary<string, PieceType>>(game, "_types");
                Assert.True(session.Sim.Place(a, types[left], null));
                if (right != null) Assert.True(session.Sim.Place(b, types[right], null));
                return (a, b);
            }

            Assert.AreEqual("match3.swap", Lesson());
            var (from, to) = Matcher.FindMove(board).Value;
            Call(game, "Swap", from, to);
            yield return Rest();
            var (rocket, _) = PlacePair("line_h", null);
            yield return Until(() => Lesson() == "match3.bonus", "the tip about a bonus");
            float left = session.TimeLeft;
            yield return new WaitForSecondsRealtime(Settle);
            Assert.AreEqual(left, session.TimeLeft, "the clock waits");
            Shoot("tip-bonus");
            Call(game, "Swap", rocket, rocket);
            Assert.Null(Lesson(), "a move ends it");
            yield return new WaitForSecondsRealtime(Settle);
            yield return Rest();
            var (one, two) = PlacePair("bomb", "line_v");
            yield return Until(() => Lesson() == "match3.combo", "the tip about combos");
            yield return new WaitForSecondsRealtime(Settle);
            Shoot("tip-combo");
            Call(game, "Swap", one, two);
            yield return new WaitForSecondsRealtime(Settle);
            yield return Rest();
            PlacePair("bomb", "butterfly");
            yield return new WaitForSecondsRealtime(Settle);
            Assert.Null(Lesson(), "once each");

            var lives = Get<IRefill>(game, "_lives");
            int before = lives.Count, lost = 0, won = 0, fired = 0;
            void Count(Signal signal)
            {
                if (signal.Kind == SignalKind.LevelLost) lost++;
                if (signal.Kind == SignalKind.LevelWon) won++;
                if (signal.Kind == SignalKind.BonusFired) fired++;
            }
            var signals = Get<Signals>(game, "_signals");
            signals.Sent += Count;
            yield return Press("Hub");
            Shoot("leave-hub");
            Find("Hub").onClick.Invoke();
            Find("Leave").onClick.Invoke();
            yield return new WaitForSecondsRealtime(Settle);
            Assert.AreEqual(1, Object.FindObjectsByType<MessageWindow>(FindObjectsInactive.Exclude).Length, "one question");
            yield return Press("No");
            Assert.AreEqual((session, before), (Session(game), lives.Count), "it goes on");
            yield return Press("Hub");
            yield return Press("Yes");
            yield return Until(() => Object.FindAnyObjectByType<HubScreen>(), "the hub");
            yield return new WaitForSecondsRealtime(Settle);
            Assert.AreEqual((before - 1, 1), (lives.Count, lost), "a life, once");

            yield return OpenMatch3();
            yield return OpenMix();
            yield return Press("Play");
            game = Object.FindAnyObjectByType<Match3Game>();
            foreach (var (type, _) in Session(game).GoalsLeft.ToArray()) Session(game).SetGoal(type, 0);
            yield return Until(() => Session(game).InFinale, "the finale");
            fired = 0;
            Find("Hub").onClick.Invoke();
            yield return new WaitForSecondsRealtime(Settle);
            Assert.Null(Object.FindAnyObjectByType<MessageWindow>(), "nothing to lose");
            Assert.Greater(fired, 0, "the skipped bonuses count for quests");
            yield return Press("Collect");
            yield return Until(() => Object.FindAnyObjectByType<HubScreen>(), "the hub");
            yield return new WaitForSecondsRealtime(Settle);
            signals.Sent -= Count;
            Assert.AreEqual((before - 1, 1, 1), (lives.Count, lost, won), "the win is kept");
        }

        static IEnumerator StartInHub()
        {
            SceneManager.LoadScene("Assets/Hub/Boot.unity");
            yield return Until(() => Object.FindAnyObjectByType<HubScreen>(), "the hub");
            yield return new WaitForSecondsRealtime(Settle);
        }

        static IEnumerator OpenMatch3() => Open<Match3Game>(0);

        // The tiles of the games that can be played, in the hub's order.
        static IEnumerator Open<T>(int tile, bool talk = false) where T : MonoBehaviour
        {
            Object.FindObjectsByType<ModuleTile>(FindObjectsInactive.Exclude).OrderBy(t => t.transform.GetSiblingIndex()).Select(t => t.GetComponent<Button>()).Where(b => b.interactable).ElementAt(tile).onClick.Invoke();
            yield return Until(() => Object.FindAnyObjectByType<T>(), typeof(T).Name);
            if (talk) yield return Talk();
            else yield return new WaitForSecondsRealtime(Settle);
        }

        static IEnumerator OpenMix()
        {
            Object.FindObjectsByType<LevelTile>(FindObjectsInactive.Exclude).OrderBy(t => t.transform.GetSiblingIndex()).ElementAt(Mix).GetComponent<Button>().onClick.Invoke();
            yield return new WaitForSecondsRealtime(Settle);
        }

        static GameSession Session(Match3Game game) => (GameSession)typeof(Match3Game).GetField("_session", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(game);

        // Phones from wide to tall, and a tablet.
        static void Shoot(string name)
        {
            Screenshots.Take(name);
            Screenshots.Take(name + "-tall", 1080, 2400);
            Screenshots.Take(name + "-tablet", 1536, 2048);
        }

        static IEnumerator Until(Func<bool> done, string what)
        {
            for (float start = Time.realtimeSinceStartup; !done();)
            {
                if (Time.realtimeSinceStartup - start > Patience) Assert.Fail($"Waited too long for {what}");
                yield return null;
            }
        }

        // The first of its row, where several have the name.
        static Button Find(string name) => Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude).OrderBy(b => b.transform.GetSiblingIndex()).FirstOrDefault(b => b.name == name && b.interactable);

        static IEnumerator Press(string name)
        {
            yield return Until(() => Find(name), name);
            yield return new WaitForSecondsRealtime(Settle); // windows slide in and out
            Find(name).onClick.Invoke();
            yield return new WaitForSecondsRealtime(Settle);
        }

        static IEnumerator Talk()
        {
            yield return Until(() => GameObject.Find("DialogWindow(Clone)"), "the dialog");
            while (GameObject.Find("DialogWindow(Clone)") is { } dialog)
            {
                yield return new WaitForSecondsRealtime(Settle);
                if (dialog != null) dialog.GetComponent<Button>().onClick.Invoke();
            }
        }
    }
}
