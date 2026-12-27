using System;
using Gamebox.Core;
using Gamebox.Economy;
using NUnit.Framework;

namespace Gamebox.Tests
{
    public class EconomyTests : SystemTest
    {
        ItemAsset _coins, _hammer, _life;
        EconomyAsset _config;

        [SetUp]
        public void MakeItems()
        {
            _coins = Asset<ItemAsset>(i => i.Id = "coins");
            _life = Asset<ItemAsset>(i => i.Id = "life");
            _hammer = Asset<ItemAsset>(i => (i.Id, i.Price) = ("hammer", 60));
            _config = Asset<EconomyAsset>(e => (e.Coins, e.Life, e.Items, e.Start, e.MaxLives, e.MinutesPerLife) =
                (_coins, _life, new[] { _hammer }, new[] { new ItemAmount { Item = _coins, Count = 100 } }, 3, 20));
        }

        Inventory Inventory() => new(Save, _config, Signals);
        Lives Lives() => new(Save, _config, Clock);
        void Wait(double minutes) => Clock.Shift += TimeSpan.FromMinutes(minutes);

        [Test]
        public void ANewPlayerGetsTheStartOnce()
        {
            Assert.AreEqual(100, Inventory().Coins);
            Restart();
            Assert.AreEqual(100, Inventory().Coins);
        }

        [Test]
        public void BuyingTakesThePriceOnlyWhenThereIsEnough()
        {
            var inventory = Inventory();
            int spent = 0;
            Signals.Sent += s => spent += s.Kind == SignalKind.CoinsSpent ? s.Amount : 0;
            Assert.IsTrue(inventory.TryBuy(_hammer));
            Assert.IsFalse(inventory.TryBuy(_hammer));
            Assert.IsFalse(inventory.TryBuy(_coins)); // not for sale
            Assert.AreEqual((40, 1, 60), (inventory.Coins, inventory.Count(_hammer), spent));
            Restart();
            Assert.AreEqual((40, 1), (Inventory().Coins, Inventory().Count(_hammer)));
        }

        [Test]
        public void ANegativeAmountIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Inventory().Add(_coins, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => Inventory().TrySpend(_coins, -1));
        }

        [Test]
        public void TakingBackIsNotSpending()
        {
            var inventory = Inventory();
            Signals.Sent += _ => Assert.Fail("no signal");
            Assert.IsTrue(inventory.TryTakeBack(_coins, 30));
            Assert.IsFalse(inventory.TryTakeBack(_coins, 71));
            Assert.AreEqual(70, inventory.Coins);
            Assert.Throws<ArgumentOutOfRangeException>(() => inventory.TryTakeBack(_coins, -1));
        }

        [Test]
        public void CoinsAndLivesAreUrgentToSave()
        {
            var (inventory, lives) = (Inventory(), Lives());
            Save.Write();
            inventory.Add(_coins, 1);
            Assert.IsTrue(Save.IsUrgent);
            Save.Write();
            lives.TrySpend();
            Assert.IsTrue(Save.IsUrgent);
        }

        [Test]
        public void LivesComeBackOneByOneAlsoWhileTheAppIsClosed()
        {
            var lives = Lives();
            Assert.IsTrue(lives.TrySpend());
            Wait(5);
            Assert.IsTrue(lives.TrySpend()); // does not start the wait again
            Assert.AreEqual((1, TimeSpan.FromMinutes(15)), (lives.Count, lives.Next));
            Restart();
            Wait(15);
            Assert.AreEqual((2, TimeSpan.FromMinutes(20)), (Lives().Count, Lives().Next));
            Wait(1000);
            Assert.AreEqual((3, TimeSpan.Zero), (Lives().Count, Lives().Next));
        }

        [Test]
        public void WithoutLivesThereIsNothingToSpend()
        {
            var lives = Lives();
            for (int i = 0; i < 3; i++) Assert.IsTrue(lives.TrySpend());
            Assert.IsFalse(lives.TrySpend());
            Assert.AreEqual(0, lives.Count);
        }

        [Test]
        public void ExtraLivesStayAndTheWaitStartsBelowTheMost()
        {
            var lives = Lives();
            lives.Add(1);
            Wait(1000);
            Assert.AreEqual(4, lives.Count);
            lives.TrySpend();
            Assert.IsTrue(lives.IsFull);
            lives.TrySpend();
            Assert.AreEqual(TimeSpan.FromMinutes(20), lives.Next);
        }

        [Test]
        public void AClockSetBackGivesNoLivesAndNoEndlessWait()
        {
            var lives = Lives();
            lives.TrySpend();
            Wait(-1000);
            Assert.AreEqual((2, TimeSpan.FromMinutes(20)), (lives.Count, lives.Next));
        }
    }
}
