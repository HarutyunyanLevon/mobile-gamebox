using System.Collections;
using System.Linq;
using Gamebox.Hub;
using Gamebox.Match3;
using Gamebox.Match3.Rules;
using Gamebox.Plain;
using Gamebox.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using Object = UnityEngine.Object;

namespace Gamebox.PlayTests
{
    // A finger that is down, or comes down, while a level takes no input.
    public partial class WholeAppTest
    {
        [UnityTest, Timeout(240000)]
        public IEnumerator AFingerThatStaysDownMovesNothingLater()
        {
            using var hands = new Hands();
            SceneManager.LoadScene("Assets/Hub/Boot.unity");
            yield return Talk();
            yield return OpenMatch3();
            yield return OpenMix();
            yield return Press("Play");
            var game = Object.FindAnyObjectByType<Match3Game>();
            var view = Object.FindAnyObjectByType<BoardView>();
            var session = Session(game);
            var (one, two) = Matcher.FindMove(session.Sim.Board).Value;
            Call(game, "Swap", one, two); // ends the tutorial
            session.Extend(200, 200);
            foreach (var (type, _) in session.GoalsLeft.ToArray()) session.SetGoal(type, 999);
            Vector2 At(Cell cell) => Camera.main.WorldToScreenPoint(view.WorldOf(cell));

            // The app goes to the background, "Stay".
            yield return Hold();
            Call(game, "OnApplicationPause", true);
            yield return Press("No");
            yield return LetGo("Stay");

            // The game is lost, "Continue".
            yield return Hold();
            session.ForceEnd(Result.Lost);
            yield return Press("Continue");
            yield return LetGo("Continue");

            // The same without a break is a move.
            yield return Hold();
            int moves = session.MovesLeft;
            yield return Drop();
            Assert.AreEqual(moves - 1, session.MovesLeft, "a usual drag");

            IEnumerator Hold()
            {
                yield return new WaitForSecondsRealtime(Settle);
                yield return Until(() => session.Sim.AllIdle(), "a resting board");
                (one, two) = Matcher.FindMove(session.Sim.Board).Value;
                yield return hands.Move(At(one), MouseButton.Left, false);
                yield return hands.Move(At(one), MouseButton.Left, true);
            }

            IEnumerator Drop()
            {
                yield return hands.Move(At(two), MouseButton.Left, true);
                yield return hands.Move(At(two), MouseButton.Left, false);
                yield return new WaitForSecondsRealtime(Settle);
            }

            IEnumerator LetGo(string after)
            {
                int before = session.MovesLeft;
                yield return Drop();
                Assert.AreEqual((before, 0), (session.MovesLeft, session.Sim.MovesInFlight), $"a move by itself after {after}");
            }
        }

        // The way out also works in the short pause between the finale and the reward.
        [UnityTest, Timeout(240000)]
        public IEnumerator HomeWorksRightAfterTheFinale()
        {
            SceneManager.LoadScene("Assets/Hub/Boot.unity");
            yield return Talk();
            yield return OpenMatch3();
            yield return OpenMix();
            yield return Press("Play");
            var session = Session(Object.FindAnyObjectByType<Match3Game>());
            foreach (var (type, _) in session.GoalsLeft.ToArray()) session.SetGoal(type, 0);
            yield return Until(() => session.Result == Result.Won, "the end of the finale");
            Assert.Null(Find("Collect"), "still in the pause");
            Find("Hub").onClick.Invoke();
            yield return Press("Collect");
            yield return Until(() => Object.FindAnyObjectByType<HubScreen>(), "the hub");
            yield return new WaitForSecondsRealtime(Settle);
        }

        // Android's back gesture: down and up in one frame, from a keyboard that was not there before.
        [UnityTest, Timeout(240000)]
        public IEnumerator TheFirstShortBackPressClosesAWindow()
        {
            using var hands = new Hands();
            SceneManager.LoadScene("Assets/Hub/Boot.unity");
            yield return Talk();
            yield return Press("Settings");
            Assert.NotNull(Object.FindAnyObjectByType<SettingsWindow>());
            var keys = InputSystem.AddDevice<Keyboard>();
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Escape));
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            yield return new WaitForSecondsRealtime(2 * Settle);
            InputSystem.RemoveDevice(keys);
            Assert.Null(Object.FindAnyObjectByType<SettingsWindow>());
        }
    }
}
