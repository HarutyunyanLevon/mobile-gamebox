using System.Collections;
using System.IO;
using System.Linq;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Tiles;
using Gamebox.Tiles.Rules;
using Gamebox.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using VContainer;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using Object = UnityEngine.Object;

namespace Gamebox.PlayTests
{
    // The cheats of Special Delivery: every key once, then what the mouse, Escape and F1 do to a held stamp.
    public partial class WholeAppTest
    {
        [UnityTest, Timeout(240000)]
        public IEnumerator EveryTilesCheatDoesItsWork()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            Career.OpenAll();
            var sides = Object.FindAnyObjectByType<CheatSides>();
            var cheats = Get<CheatList>(_tiles, "_cheats");
            var marks = Get<TilesMarks>(_tiles, "_marks");
            var asset = Get<TilesAsset>(_tiles, "_asset");
            var log = cheats.Log;
            bool Logged(string part) => log.Visible.Any(e => e.Text.Contains(part));
            string Faces() => string.Join(' ', Enumerable.Range(0, Tiles.Pile.Count).Select(Tiles.KindOf));

            Click("10");
            Assert.AreEqual(10, Career.Level);
            Assert.AreEqual($"level 10, seed {Tiles.Seed}", log.Visible.First().Text, "the log starts anew");
            uint seed = Tiles.Seed;
            sides.Press(Key.G);
            Assert.AreNotEqual(seed, Tiles.Seed);
            Assert.AreEqual($"{Tiles.Seed}", cheats.Seed, "the field shows it");
            cheats.Seed = "77";
            sides.Press(Key.R);
            string first = Faces();
            sides.Press(Key.G);
            Assert.AreNotEqual(first, Faces());
            cheats.Seed = "77";
            sides.Press(Key.R);
            Assert.AreEqual((77u, first), (Tiles.Seed, Faces()), "the same seed gives the same pile");
            cheats.Seed = "x";
            sides.Press(Key.R);
            Assert.AreEqual(77u, Tiles.Seed);
            Assert.True(Logged("Bad seed 'x'"));

            int left = Tiles.Left, hint = Tiles.Hint();
            sides.Press(Key.H);
            yield return Frames();
            Assert.AreEqual((left, 0, 0), (Tiles.Left, Tiles.Tray.Count, Tiles.Taps), "H plays nothing");
            Assert.AreEqual(hint, marks.Frames.Single().Row);
            Assert.True(Logged($"next tap: {hint} "));
            Tiles.Tap(hint);
            yield return Frames();
            Assert.IsEmpty(marks.Frames, "the shown tap is old");
            sides.Press(Key.U);
            Assert.AreEqual((left, 0), (Tiles.Left, Tiles.Tray.Count), "undo");

            sides.Press(Key.D);
            Assert.AreNotEqual(first, Faces(), "shuffle");
            sides.Press(Key.F);
            Assert.AreEqual((6, Result.Playing), (Tiles.Tray.Count, Tiles.Result));
            sides.Press(Key.B);
            Assert.Less(Tiles.Tray.Count, 6, "the magnet completes three");
            sides.Press(Key.X);
            Assert.False(Enumerable.Range(0, Tiles.Pile.Count).Any(t => Tiles.KindOf(t) == TileLevel.GoldKind && Tiles.PlaceOf(t) != Place.Gone), "no gold is left");
            sides.Press(Key.O);
            Assert.True(marks.Faces);
            sides.Press(Key.O);
            Assert.False(marks.Faces);

            // Endless: a booster costs nothing, also one that the player has not.
            var undo = asset.Boosters[(int)Booster.Undo];
            int[] Counts() => asset.Boosters.Select(Owned.Count).ToArray();
            var before = Counts();
            sides.Press(Key.Q);
            Assert.AreEqual(before.Select(n => n + 1), Counts(), "one more of each");
            while (Owned.TrySpend(undo, 1, "a test")) { }
            before = Counts();
            Click("10");
            sides.Press(Key.T);
            yield return AtRest();
            Tiles.Tap(Tiles.Hint());
            yield return Frames();
            Find("Undo").onClick.Invoke();
            Assert.AreEqual(0, Tiles.Tray.Count, "no shop for an empty booster");
            Tiles.Tap(Tiles.Hint());
            yield return Frames();
            Find("TakeOut").onClick.Invoke();
            Assert.AreEqual(1, Tiles.Out.Count);
            yield return Frames();
            sides.Press(Key.T);
            Assert.AreEqual(before, Counts(), "nothing is spent, nothing is given");

            var clock = Get<Clock>(_tiles, "_clock");
            int today = clock.Today;
            Get<TilesProgress>(Career, "_progress").LastLetter = today;
            Assert.AreEqual(LetterState.Delivered, Career.Letter);
            sides.Press(Key.Y);
            Assert.AreEqual((today + 1, LetterState.New), (clock.Today, Career.Letter));

            sides.Press(Key.S);
            left = Tiles.Left;
            Click("12");
            Assert.AreEqual(12, Career.Level);
            sides.Press(Key.L);
            Assert.AreEqual((10, left, 1), (Career.Level, Tiles.Left, Tiles.Out.Count), "the pile opens its own level");
            sides.Press(Key.N);
            Assert.AreEqual(11, Career.Level);

            sides.Press(Key.P);
            Assert.True(Logged("layer 0"));
            sides.Press(Key.C);
            Assert.IsEmpty(log.Visible);
            Owned.Add(asset.Coins, 7, "a test");
            Assert.True(log.Visible.Any(e => e.Flag == CheatList.Wallet), "coins show in the log");

            sides.Press(Key.Digit8);
            sides.Press(Key.A);
            yield return Until(() => Tiles.Taps > 2, "autoplay");
            sides.Press(Key.A);
            sides.Press(Key.Digit1);

            sides.Press(Key.E);
            Assert.AreEqual(Result.Lost, Tiles.Result);
            yield return Press("Again");
            Assert.AreEqual((11, Result.Playing), (Career.Level, Tiles.Result));
            sides.Press(Key.W);
            Assert.AreEqual(Result.Won, Tiles.Result);
            yield return Until(() => Object.FindAnyObjectByType<TilesResultWindow>(), "the result");
        }

        // With a career of their own: nothing is paid, won or opened.
        [UnityTest, Timeout(240000)]
        public IEnumerator EveryTilesWindowOpensWithSampleData()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            yield return AtRest();
            Root.Container.Resolve<SaveFile>().Write();
            string save = File.ReadAllText(Path.Combine(SaveFile.Folder, "save.json"));
            foreach (string window in Cheat("tiles", CommonCheat.Window).Choices().Select(c => c.Text).ToArray())
            {
                RunCheat("tiles", CommonCheat.Window, window);
                yield return Until(() => GameObject.Find($"{window}(Clone)"), window);
                yield return new WaitForSecondsRealtime(4 * Settle);
                Screenshots.Take($"sample-{window}");
                yield return null;
                if (Find("Go on") is { } goOn) goOn.onClick.Invoke();
                yield return new WaitForSecondsRealtime(Settle);
                while (Object.FindAnyObjectByType<UI.Window>() is { } open)
                {
                    open.Close();
                    yield return new WaitForSecondsRealtime(Settle);
                }
            }
            Root.Container.Resolve<SaveFile>().Write();
            Assert.AreEqual(save, File.ReadAllText(Path.Combine(SaveFile.Folder, "save.json")));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator AHeldStampGoesAwayWithEscapeAndF1()
        {
            using var hands = new Hands();
            yield return OpenTiles();
            Career.OpenAll();
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Test"); // room for the cheats beside the game
            var sides = Object.FindAnyObjectByType<CheatSides>();
            sides.IsOpen = true;
            yield return Until(() => sides.Fits, "a wide window");
            Click("12");
            yield return AtRest();

            Click("seal");
            Assert.True(_level.Blocked);
            yield return hands.Press(Key.Escape);
            Assert.False(_level.Blocked, "Esc puts it away");
            Assert.False(Get<Windows>(_tiles, "_windows").AnyOpen, "and does nothing else");
            Assert.Null(Route);
            Click("seal");
            yield return hands.Press(Key.F1);
            Assert.AreEqual((false, false), (sides.IsOpen, _level.Blocked), "F1 puts it away too");
            yield return hands.Press(Key.F1);
            Assert.True(sides.IsOpen);

            int left = Tiles.Left;
            var free = InPile.Where(t => Tiles.IsFree(t) && Tiles.BlockerOn(t) == Blocker.None).ToArray();
            int from = free[0], to = free.First(t => Tiles.KindOf(t) != Tiles.KindOf(from) && !Tiles.Pile.Beside(t).Empty), picture = Tiles.PictureOf(from);
            yield return hands.Click(_level.WorldOf(from), MouseButton.Right);
            Assert.True(_level.Blocked, "a right click takes the face");
            yield return hands.Click(_level.WorldOf(to));
            Assert.AreEqual((picture, left), (Tiles.PictureOf(to), Tiles.Left), "a left click gives it, and takes no stamp");
            Click("seal");
            yield return hands.Click(_level.WorldOf(to));
            Assert.AreEqual(Blocker.Seal, Tiles.BlockerOn(to));
            sides.Press(Key.O);
            sides.Press(Key.H);
            yield return Frames();
            yield return Wide("tiles-cheats");
            yield return hands.Press(Key.Escape);
            yield return hands.Click(_level.WorldOf(from));
            Assert.AreEqual(left - 1, Tiles.Left, "it can be played again");
        }

        // Rules, view and cheats read each other's changes one frame later.
        static IEnumerator Frames()
        {
            for (int i = 0; i < 3; i++) yield return null;
        }
    }
}
