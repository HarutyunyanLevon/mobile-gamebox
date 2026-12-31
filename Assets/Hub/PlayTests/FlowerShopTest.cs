using System.Collections;
using System.Linq;
using System.Reflection;
using Gamebox.Cheats;
using Gamebox.Economy;
using Gamebox.Hub;
using Gamebox.Merge;
using Gamebox.Merge.Rules;
using Gamebox.Plain;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using Object = UnityEngine.Object;

namespace Gamebox.PlayTests
{
    public partial class WholeAppTest
    {
        // As a new player: tap the bag, merge by dragging, serve an order, repair the first part, look into every window, and go back.
        [UnityTest, Timeout(240000)]
        public IEnumerator PlaysTheFlowerShop()
        {
            using var hands = new Hands();
            yield return StartInHub();
            yield return Open<MergeScreen>(1, talk: true);
            yield return new WaitForSecondsRealtime(Settle);
            Shoot("shop-start");
            var screen = Object.FindAnyObjectByType<MergeScreen>();
            var view = Object.FindAnyObjectByType<MergeBoardView>();
            var game = Get<MergeGame>(screen, "_game");
            Vector2 At(Cell cell) => Camera.main.WorldToScreenPoint(view.WorldOf(cell));
            int Pieces() => game.Cells.Count(c => game[c] != null);

            var bag = game.Cells.First(c => game[c] is { } p && game.IsGenerator(p));
            int before = Pieces(), energy = game.Energy.Count;
            yield return hands.ClickAt(At(bag));
            Assert.AreEqual((before + 1, energy - 1), (Pieces(), game.Energy.Count), "a tap makes a seed for one energy");
            for (int i = 0; i < 6 && game.FindPair() == null; i++) yield return hands.ClickAt(At(bag));
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("shop-merge-lesson");

            var (from, to) = game.FindPair().Value;
            int level = game[to].Level;
            yield return hands.Drag(At(from), At(to), () => Screenshots.Take("shop-drag"));
            Assert.AreEqual((level + 1, true), (game[to].Level, game[from] == null), "a drag merges two");
            yield return new WaitForSecondsRealtime(0.1f);
            Screenshots.Take("shop-merged");

            var free = game.Cells.First(c => game[c] == null && game.WeedsAt(c) == 0);
            yield return hands.Drag(At(to), At(free));
            Assert.NotNull(game[free], "a drag to a free cell moves");
            yield return hands.Drag(At(free), Find("Bag").transform.position);
            Assert.AreEqual(1, game.Bag.Count, "a drag to the bag");
            yield return Press("Bag");
            Screenshots.Take("shop-bag");
            yield return Press("Slot(Clone)");
            Assert.AreEqual(0, game.Bag.Count, "a tap takes it out");

            foreach (var want in game.Orders[0].Wants)
                Assert.True(game.Place(game.Cells.First(c => game[c] == null && game.WeedsAt(c) == 0), want.Kind, want.Level));
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("shop-order-ready");
            int coins = game.Coins;
            Object.FindAnyObjectByType<CheatSides>().IsOpen = false; // they lie on the orders in the test's window
            yield return null;
            yield return hands.ClickAt(Find("Order 1").transform.position); // a real tap: the coins and what flies come in one frame
            Assert.Greater(game.Coins, coins, "an order pays");
            yield return CountsAsTheyLand(coins, game.Coins, "shop-served");

            Get<Inventory>(screen, "_inventory").Add(Get<MergeAsset>(screen, "_asset").Coins, game.NextPart.Price, "a test");
            yield return Press("Shop");
            Shoot("shop-old");
            yield return Press("Restore");
            Assert.AreEqual(1, game.Restored);
            yield return Until(() => GameObject.Find("DialogWindow(Clone)"), "the talk about the new part");
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("shop-repaired");
            yield return Talk();
            for (int i = 1; i < 8; i++) game.RestoreFree();
            Get<ShopView>(screen, "_shop").Show(game);
            yield return new WaitForSecondsRealtime(Settle);
            Screenshots.Take("shop-done");
            yield return Press("Close");

            yield return Press("Book");
            Screenshots.Take("shop-book");
            yield return Press("Close");
            Owned.TryTakeBack(Get<MergeAsset>(screen, "_asset").Coins, Owned.Coins, "a test");
            yield return Press("Energy");
            Screenshots.Take("shop-energy");
            Assert.Null(Find("Yes"), "too few coins");
            yield return Press("No");
            yield return Press("Home");
            yield return Until(() => Object.FindAnyObjectByType<HubScreen>(), "the hub");
            yield return new WaitForSecondsRealtime(Settle);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator EnergyIsOneNumberInTheShopAndInTheCheats()
        {
            using var hands = new Hands();
            yield return StartInHub();
            yield return Open<MergeScreen>(1, talk: true);
            MergeGame Game() => Get<MergeGame>(Object.FindAnyObjectByType<MergeScreen>(), "_game");
            int Label() => Get<int>(Find("Energy").GetComponent<LivesLabel>(), "_shownCount");
            int start = Game().Energy.Count;
            var bag = Game().Cells.First(c => Game()[c] is { } p && Game().IsGenerator(p));
            yield return hands.ClickAt(Camera.main.WorldToScreenPoint(Object.FindAnyObjectByType<MergeBoardView>().WorldOf(bag)));
            yield return null; // the label follows in its own Update
            Assert.AreEqual((start - 1, start - 1), (Game().Energy.Count, Label()), "a tap costs one");

            yield return Press("Home");
            yield return Until(() => Object.FindAnyObjectByType<HubScreen>(), "the hub");
            yield return new WaitForSecondsRealtime(Settle);
            RunCheat("lives", "energy", 10);
            yield return Open<MergeScreen>(1);
            Assert.AreEqual((start + 9, start + 9), (Game().Energy.Count, Label()), "what the tab Lives and energy gave in the hub is in the shop");
            RunCheat("lives", "energy", -10);
            yield return null;
            Assert.AreEqual((start - 1, start - 1), (Game().Energy.Count, Label()), "also while the shop is open");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator FlowerShopCheatsWorkInAWideWindow()
        {
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "Test"); // room for the cheats beside the shop: in a phone's window the picked piece is put away
            using var hands = new Hands();
            yield return StartInHub();
            yield return Open<MergeScreen>(1, talk: true);
            var screen = Object.FindAnyObjectByType<MergeScreen>();
            var view = Object.FindAnyObjectByType<MergeBoardView>();
            var sides = Object.FindAnyObjectByType<CheatSides>();
            yield return Until(() => sides.Fits, "a wide window");
            MergeGame Game() => Get<MergeGame>(screen, "_game");
            string State() => JsonUtility.ToJson(Get<MergeState>(screen, "_state"));
            var cheats = Get<CheatList>(screen, "_cheats");
            RunCheat("story", "skip"); // else a talk of a new customer comes between
            string Look() => string.Join(' ', Game().Cells.Select(c => $"{Game()[c]?.Kind}{Game()[c]?.Level}")) + string.Join(' ', Game().Orders.SelectMany(o => o.Wants).Select(w => $"{w.Kind}{w.Level}"));

            sides.Press(Key.G);
            string first = Look();
            uint seed = Game().Seed;
            sides.Press(Key.X);
            Assert.True(Game().Cells.All(c => Game().WeedsAt(c) == 0), "no weeds");
            sides.Press(Key.R);
            Assert.AreEqual((seed, first), (Game().Seed, Look()), "the same seed gives the same shop");

            cheats.Log.Info("old");
            sides.Press(Key.G);
            Assert.False(cheats.Log.Visible.Any(e => e.Text == "old"), "a new shop begins with an empty log");
            Assert.AreEqual($"{Game().Seed}", cheats.Seed);
            string before = State();
            sides.Press(Key.H);
            foreach (var key in new[] { Key.E, Key.O, Key.B }) sides.Press(key);
            Assert.AreEqual(before, State(), "a shown move, and the keys that mean nothing here");
            int energy = Game().Energy.Count;
            sides.Press(Key.Q);
            Assert.AreEqual(energy + 100, Game().Energy.Count);
            var orders = Game().Orders.ToArray();
            sides.Press(Key.D);
            for (int i = 0; i < orders.Length; i++) Assert.AreNotSame(orders[i], Game().Orders[i], "other orders");
            sides.Press(Key.C);
            Assert.IsEmpty(cheats.Log.Visible);
            sides.Press(Key.P);
            Assert.True(cheats.Log.Visible.Single().IsBoard);
            Get<Inventory>(screen, "_inventory").Add(Get<MergeAsset>(screen, "_asset").Coins, 7, "a test");
            Assert.True(cheats.Log.Visible.Any(e => e.Flag == CheatList.Wallet), "the log tells about coins");

            sides.Press(Key.X);
            Click("honey 5");
            var free = Game().Cells.First(c => Game()[c] == null);
            yield return hands.Click(view.WorldOf(free));
            Assert.AreEqual("honey", Game()[free].Kind, "a left click places");
            yield return hands.Press(Key.Escape);
            yield return hands.Click(view.WorldOf(free), MouseButton.Right);
            var next = Game().Cells.First(c => Game()[c] == null);
            yield return hands.Click(view.WorldOf(next));
            Assert.AreEqual(5, Game()[next].Level, "a right click copies");
            yield return hands.Press(Key.Escape);

            var order = Game().Orders[0];
            Click("order 1");
            Assert.Greater(Game().Orders[0].ComesAt, 0, "the next one takes a while");
            sides.Press(Key.Y);
            yield return null;
            Assert.AreEqual(0, Game().Orders[0].ComesAt, "no more waiting");
            Assert.AreNotSame(order, Game().Orders[0]);
            sides.Press(Key.S);
            string saved = Look();
            sides.Press(Key.T);
            Assert.True(Game().EndlessEnergy);
            sides.Press(Key.Digit8);
            sides.Press(Key.A);
            yield return new WaitForSecondsRealtime(4);
            sides.Press(Key.A);
            sides.Press(Key.Digit1);
            Assert.AreNotEqual(saved, Look(), "autoplay");
            sides.Press(Key.H);
            yield return new WaitForSecondsRealtime(Settle);
            yield return Wide("shop-cheats");
            sides.Press(Key.L);
            Assert.AreEqual(saved, Look(), "the saved board is back");
            sides.Press(Key.N);
            Assert.AreEqual(1, Game().Restored, "the next part, for free");
            sides.Press(Key.W);
            Assert.True(Game().Orders.All(o => o.ComesAt > 0), "all orders are finished");
        }

        static T Get<T>(object from, string field) => (T)from.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(from);
    }
}
