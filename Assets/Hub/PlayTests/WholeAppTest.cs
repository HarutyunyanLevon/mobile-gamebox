using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Gamebox.Hub;
using Gamebox.Match3;
using Gamebox.Match3.Rules;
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

        static readonly string[] Saves = { "save.json", "save.json.bak" };

        // The save of whoever runs this is moved away and comes back after it.
        [SetUp]
        public void HideSave() => Move("", ".kept");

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
            Move(".kept", "");
        }

        static void Move(string from, string to)
        {
            foreach (string name in Saves)
            {
                string source = Path.Combine(Application.persistentDataPath, name + from), target = Path.Combine(Application.persistentDataPath, name + to);
                if (from == "" && File.Exists(target)) { File.Delete(source); continue; } // a run that was cut off left the real one there
                File.Delete(target);
                if (File.Exists(source)) File.Move(source, target);
            }
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator PlaysFromTheHubToAWonLevelAndBack()
        {
            SceneManager.LoadScene("Assets/Hub/Boot.unity");
            yield return Talk();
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
            yield return Press("No");

            Session(game).ForceEnd(Result.Lost);
            yield return Until(() => Find("Continue"), "the fail window");
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("lost");
            yield return Press("Continue");
            Assert.False(Session(game).IsOver);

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

        static IEnumerator OpenMatch3() => Open<Match3Game>(0);

        // The tiles of the games that can be played, in the hub's order.
        static IEnumerator Open<T>(int tile) where T : MonoBehaviour
        {
            Object.FindObjectsByType<ModuleTile>(FindObjectsInactive.Exclude).OrderBy(t => t.transform.GetSiblingIndex()).Select(t => t.GetComponent<Button>()).Where(b => b.interactable).ElementAt(tile).onClick.Invoke();
            yield return Until(() => Object.FindAnyObjectByType<T>(), typeof(T).Name);
            yield return Talk();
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
