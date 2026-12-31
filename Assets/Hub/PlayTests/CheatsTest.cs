using System.Collections;
using System.Linq;
using System.Reflection;
using Gamebox.Core;
using Gamebox.Cheats;
using Gamebox.Match3;
using Gamebox.Match3.Rules;
using Gamebox.Plain;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using Object = UnityEngine.Object;

namespace Gamebox.PlayTests
{
    // The cheats of a wide window, used in a running level.
    public partial class WholeAppTest
    {
        [UnityTest, Timeout(240000)]
        public IEnumerator CheatsWorkInAWideWindow()
        {
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Test"); // room for the cheats beside the board
            yield return StartInHub();
            yield return OpenMatch3();
            yield return OpenMix();
            yield return Press("Play");
            var game = Object.FindAnyObjectByType<Match3Game>();
            var sides = Object.FindAnyObjectByType<CheatSides>();
            yield return Until(() => sides.Fits, "a wide window");
            Call(game, "Swap", Matcher.FindMove(Session(game).Sim.Board).Value.Item1, Matcher.FindMove(Session(game).Sim.Board).Value.Item2); // ends the tutorial

            sides.Press(Key.G);
            string first = Look(game);
            sides.Press(Key.R);
            Assert.AreEqual(first, Look(game), "the same seed gives the same board");
            sides.Press(Key.G);
            Assert.AreNotEqual(first, Look(game));

            sides.Press(Key.Space);
            yield return null;
            float elapsed = Session(game).Elapsed;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(elapsed, Session(game).Elapsed, "stopped");
            sides.Press(Key.LeftArrow);
            yield return null;
            yield return null;
            yield return null;
            Assert.AreEqual(1 / 60f, Session(game).Elapsed - elapsed, 0.005f, "one frame");

            Click("Blue candy");
            Click("bomb");
            var cell = Enumerable.Range(0, 64).Select(i => new Cell(i / 8, i % 8)).First(c => Session(game).Sim.Board.Top(c) is { Type: { Id: "gem" } });
            Call(game, "Place", cell);
            var placed = Session(game).Sim.Board[cell];
            Assert.AreEqual(("bomb", (PieceColor?)null), (placed.Type.Id, placed.Color), "placed while stopped, without a colour");
            Call(game, "Copy", cell);
            yield return Wide("cheats-stopped");
            sides.Press(Key.Digit8);
            Assert.AreEqual(3, Time.timeScale);

            sides.Press(Key.T);
            var (goal, left) = Session(game).GoalsLeft.First(g => g.Left > 1);
            Click("plus", $"goal {goal.Id}");
            Click("minus", $"goal {goal.Id}");
            Click("minus", $"goal {goal.Id}");
            Assert.LessOrEqual(Session(game).GoalsLeft.First(g => g.Type == goal).Left, left - 1);

            yield return new WaitForSecondsRealtime(0.3f); // the clock runs again
            yield return Until(() => Session(game).Sim.AllIdle(), "a resting board");
            sides.Press(Key.S);
            string saved = Look(game);
            int score = Session(game).Score;
            sides.Press(Key.A);
            yield return Until(() => Session(game).Score > score, "autoplay");
            yield return new WaitForSecondsRealtime(1);
            yield return Wide("cheats-autoplay");
            sides.Press(Key.A);
            sides.Press(Key.L);
            Assert.AreEqual(saved, Look(game), "the saved board is back");

            yield return Until(() => Object.FindAnyObjectByType<BoardView>().Hint != null, "the hint after doing nothing");
            sides.Press(Key.F2);
            sides.Press(Key.H);
            sides.Press(Key.P);
            yield return null;
            Assert.AreEqual(2, Object.FindAnyObjectByType<BoardView>().Framed.Count);
            yield return Wide("cheats-hint");

            foreach (var (type, _) in Session(game).GoalsLeft.ToArray()) Click($"goal {type.Id}");
            yield return Until(() => Session(game).Result == Result.Won, "the win once every goal is finished");
            sides.Press(Key.Digit1);
            yield return Press("Collect");
        }

        // From the list, where no level runs, and out of a running one: no life goes, and one loop is left.
        [UnityTest, Timeout(240000)]
        public IEnumerator MatchThreeCheatsGoToAnyLevel()
        {
            yield return StartInHub();
            yield return OpenMatch3();
            var game = Object.FindAnyObjectByType<Match3Game>();
            var sides = Object.FindAnyObjectByType<CheatSides>();
            int lives = AllLives.Count;
            sides.Press(Key.W);
            Assert.Null(Session(game), "nothing to win on the list");
            RunCheat(Match3, CommonCheat.Level, "5");
            Assert.AreEqual(4, Get<int>(game, "_level"));
            sides.Press(Key.N);
            Assert.AreEqual(5, Get<int>(game, "_level"));
            sides.Press(Key.Z);
            Assert.AreEqual(6, Get<int>(game, "_level"), "again");
            float time = Session(game).TimeLeft;
            sides.Press(Key.Q);
            Assert.Greater(Session(game).TimeLeft, time + 50);
            yield return Until(() => Session(game).Sim.AllIdle(), "a resting board");
            sides.Press(Key.S);
            sides.Press(Key.D);
            yield return Until(() => Session(game).Sim.Reshuffling, "the reshuffle");
            RunCheat(Match3, CommonCheat.Level, "14");
            sides.Press(Key.N);
            Assert.AreEqual(13, Get<int>(game, "_level"), "there is no next one");
            sides.Press(Key.L);
            Assert.AreEqual(6, Get<int>(game, "_level"), "the board of another level");
            Cheats.Seed = "x";
            sides.Press(Key.R);
            Assert.True(Logged("Bad seed 'x'"));
            Assert.AreEqual(lives, AllLives.Count);

            sides.Press(Key.W);
            yield return Press("Collect");
            yield return Until(() => Find("Levels"), "the win window");
            yield return new WaitForSecondsRealtime(3 * Settle);
            Assert.AreEqual(1, Object.FindObjectsByType<LevelEndWindow>().Length, "one loop");
            yield return Press("Levels");
            Assert.Null(Session(game));
            sides.Press(Key.L);
            Assert.AreEqual(6, Get<int>(game, "_level"), "loaded from the list");
        }

        // The same with a real mouse and keyboard.
        [UnityTest, Timeout(240000)]
        public IEnumerator CheatsTakeTheMouseAndTheKeyboard()
        {
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Test"); // room for the cheats beside the board
            using var hands = new Hands();
            yield return StartInHub();
            yield return OpenMatch3();
            yield return OpenMix();
            yield return Press("Play");
            var game = Object.FindAnyObjectByType<Match3Game>();
            var sides = Object.FindAnyObjectByType<CheatSides>();
            yield return Until(() => sides.Fits, "a wide window");
            var view = Object.FindAnyObjectByType<BoardView>();
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var board = Session(game).Sim.Board;
            Call(game, "Swap", Matcher.FindMove(board).Value.Item1, Matcher.FindMove(board).Value.Item2); // ends the tutorial
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Until(() => Session(game).Sim.AllIdle(), "a resting board");

            yield return hands.Press(Key.Space);
            Assert.True(sides.IsStopped, "Space");
            var box = board.Pieces(Layer.Main).First(p => p.Piece.Type.Id == "box").At;
            var gem = board.Cells.First(c => board.Top(c) is { Type: { Id: "gem" } });
            yield return hands.Click(view.WorldOf(box), MouseButton.Right);
            yield return hands.Click(view.WorldOf(gem), MouseButton.Left);
            Assert.AreEqual("box", board[gem].Type.Id, "right click copies, left click places");
            yield return hands.Press(Key.Escape);
            var other = board.Cells.First(c => board.Top(c) is { Type: { Id: "gem" } });
            yield return hands.Click(view.WorldOf(other), MouseButton.Left);
            Assert.AreEqual("gem", board[other].Type.Id, "Esc puts the piece away");

            yield return hands.ClickAt(ScreenOf(root.Q<Button>("pause")), MouseButton.Left);
            Assert.False(sides.IsStopped, "the button under the mouse");
            yield return hands.Press(Key.Digit4);
            Assert.AreEqual(0.25f, Time.timeScale);
            root.Q<TextField>(CommonCheat.Restart).Focus();
            yield return null;
            yield return hands.Press(Key.Digit8);
            Assert.AreEqual(0.25f, Time.timeScale, "typing a seed presses no hotkey");
            root.Q<TextField>(CommonCheat.Restart).Blur();
            yield return hands.Press(Key.F1);
            Assert.False(sides.IsOpen, "F1");
        }

        static Vector2 ScreenOf(VisualElement element)
        {
            var all = element.panel.visualTree.layout;
            var at = element.worldBound.center;
            return new Vector2(at.x / all.width * Screen.width, (1 - at.y / all.height) * Screen.height);
        }

        static void Call(Match3Game game, string method, params object[] with) =>
            typeof(Match3Game).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Instance, null, with.Select(w => w.GetType()).ToArray(), null).Invoke(game, with);

        static string Look(Match3Game game) => string.Join(' ', Session(game).Sim.Board.Pieces(Layer.Main).Select(p => $"{p.At}{p.Piece.Type.Id}{p.Piece.Color}"));

        // beside = a button in the same row, where several have the name.
        static void Click(string name, string beside = null)
        {
            var root = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            var button = beside == null ? root.Q<Button>(name) : root.Q<Button>(beside).parent.Q<Button>(name);
            Assert.NotNull(button, $"no cheat button {name}");
            using var press = new NavigationSubmitEvent { target = button };
            button.SendEvent(press);
        }

        static IEnumerator Wide(string name)
        {
            var settings = Object.FindAnyObjectByType<UIDocument>().panelSettings;
            var sides = new RenderTexture(1920, 1080, 24);
            (settings.targetTexture, settings.clearColor) = (sides, true);
            yield return new WaitForSecondsRealtime(0.3f);
            Screenshots.Take(name, sides.width, sides.height, sides);
            (settings.targetTexture, settings.clearColor) = (null, false);
            Object.Destroy(sides);
        }
    }
}
