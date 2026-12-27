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
using UnityEngine.SceneManagement;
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
            SceneManager.LoadScene("Assets/Hub/Boot.unity");
            yield return Talk();
            yield return Open<MergeScreen>(1);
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
            yield return Press("Order 1");
            Assert.Greater(game.Coins, coins, "an order pays");
            Screenshots.Take("shop-served");

            Get<Inventory>(screen, "_inventory").Add(Get<MergeAsset>(screen, "_asset").Coins, game.NextPart.Price);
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
            yield return Press("Energy");
            Screenshots.Take("shop-energy");
            yield return Press("No");
            yield return Press("Home");
            yield return Until(() => Object.FindAnyObjectByType<HubScreen>(), "the hub");
            yield return new WaitForSecondsRealtime(Settle);
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator FlowerShopCheatsWorkInAWideWindow()
        {
            using var hands = new Hands();
            SceneManager.LoadScene("Assets/Hub/Boot.unity");
            yield return Talk();
            yield return Open<MergeScreen>(1);
            var screen = Object.FindAnyObjectByType<MergeScreen>();
            var view = Object.FindAnyObjectByType<MergeBoardView>();
            var sides = Object.FindAnyObjectByType<CheatSides>();
            MergeGame Game() => Get<MergeGame>(screen, "_game");
            string Look() => string.Join(' ', Game().Cells.Select(c => $"{Game()[c]?.Kind}{Game()[c]?.Level}")) + string.Join(' ', Game().Orders.SelectMany(o => o.Wants).Select(w => $"{w.Kind}{w.Level}"));

            sides.Press(Key.G);
            string first = Look();
            uint seed = Game().Seed;
            sides.Press(Key.X);
            Assert.True(Game().Cells.All(c => Game().WeedsAt(c) == 0), "no weeds");
            sides.Press(Key.R);
            Assert.AreEqual((seed, first), (Game().Seed, Look()), "the same seed gives the same shop");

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
            yield return null;
            Assert.AreNotSame(order, Game().Orders[0]);
            sides.Press(Key.S);
            string saved = Look();
            sides.Press(Key.T);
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
        }

        static T Get<T>(object from, string field) => (T)from.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(from);
    }
}
