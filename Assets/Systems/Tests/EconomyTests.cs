using System;
using System.Linq;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Plain;
using NUnit.Framework;

namespace Gamebox.Tests
{
    public class EconomyTests : SystemTest
    {
        ItemAsset _coins, _hammer, _life;
        RefillAsset _lives, _sniffs;
        EconomyAsset _config;

        [SetUp]
        public void MakeItems()
        {
            _coins = Asset<ItemAsset>(i => (i.Id, i.Title) = ("coins", "Coins"));
            _life = Asset<ItemAsset>(i => (i.Id, i.Title) = ("life", "Life"));
            _hammer = Asset<ItemAsset>(i => (i.Id, i.Title, i.Price) = ("hammer", "Hammer", 60));
            _lives = Asset<RefillAsset>(r => (r.Id, r.Item, r.Most, r.Start, r.Seconds, r.Price, r.Pack) = ("lives", _life, 3, 3, 1200, 50, 2));
            _sniffs = Asset<RefillAsset>(r => (r.Id, r.Item, r.Most, r.Start, r.Seconds, r.PlayTime) = ("sniffs", _life, 2, 2, 45, true));
            _config = Asset<EconomyAsset>(e => (e.Coins, e.Items, e.Start, e.Lives, e.Refills) =
                (_coins, new[] { _hammer }, new[] { new ItemAmount { Item = _coins, Count = 100 } }, _lives, new[] { _lives, _sniffs }));
        }

        Inventory Inventory() => new(Save, _config, Signals, Cheats);
        Refills Refills(Inventory inventory = null) => new(Save, _config, Clock, inventory ?? Inventory(), Cheats);
        IRefill Lives() => Refills().Lives;
        void Wait(double minutes) => Clock.Shift += TimeSpan.FromMinutes(minutes);
        string LastNote => Cheats.AppLog.Visible.Last().Text;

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
            Assert.IsTrue(inventory.TryBuy(_hammer, "a test"));
            Assert.IsFalse(inventory.TryBuy(_hammer, "a test"));
            Assert.IsFalse(inventory.TryBuy(_coins, "a test")); // not for sale
            Assert.AreEqual((40, 1, 60), (inventory.Coins, inventory.Count(_hammer), spent));
            Restart();
            Assert.AreEqual((40, 1), (Inventory().Coins, Inventory().Count(_hammer)));
        }

        [Test]
        public void ANegativeAmountIsRefused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => Inventory().Add(_coins, -1, ""));
            Assert.Throws<ArgumentOutOfRangeException>(() => Inventory().TrySpend(_coins, -1, ""));
        }

        [Test]
        public void TakingBackIsNotSpending()
        {
            var inventory = Inventory();
            Signals.Sent += _ => Assert.Fail("no signal");
            Assert.IsTrue(inventory.TryTakeBack(_coins, 30, "a test"));
            Assert.IsFalse(inventory.TryTakeBack(_coins, 71, "a test"));
            Assert.AreEqual(70, inventory.Coins);
            Assert.Throws<ArgumentOutOfRangeException>(() => inventory.TryTakeBack(_coins, -1, ""));
        }

        [Test]
        public void TheLogSaysHowManyAndWhy()
        {
            Inventory().Add(_coins, 20, "level 5");
            Assert.AreEqual("Coins +20, now 120, from level 5", LastNote);
            Lives().TrySpend(1, "level 6");
            Assert.AreEqual("Life -1, now 2, from level 6", LastNote);
        }

        [Test]
        public void CoinsAndLivesAreUrgentToSave()
        {
            var (inventory, lives) = (Inventory(), Lives());
            Save.Write();
            inventory.Add(_coins, 1, "");
            Assert.IsTrue(Save.IsUrgent);
            Save.Write();
            lives.TrySpend(1, "");
            Assert.IsTrue(Save.IsUrgent);
        }

        [Test]
        public void LivesComeBackOneByOneAlsoWhileTheAppIsClosed()
        {
            var lives = Lives();
            Assert.IsTrue(lives.TrySpend(1, ""));
            Wait(5);
            Assert.IsTrue(lives.TrySpend(1, "")); // does not start the wait again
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
            for (int i = 0; i < 3; i++) Assert.IsTrue(lives.TrySpend(1, ""));
            Assert.IsFalse(lives.TrySpend(1, ""));
            Assert.AreEqual(0, lives.Count);
        }

        [Test]
        public void ExtraLivesStayAndTheWaitStartsBelowTheMost()
        {
            var lives = Lives();
            lives.Add(1, "");
            Wait(1000);
            Assert.AreEqual(4, lives.Count);
            lives.TrySpend(1, "");
            Assert.IsTrue(lives.IsFull);
            lives.TrySpend(1, "");
            Assert.AreEqual(TimeSpan.FromMinutes(20), lives.Next);
        }

        [Test]
        public void AClockSetBackGivesNoLivesAndNoEndlessWait()
        {
            var lives = Lives();
            lives.TrySpend(1, "");
            Wait(-1000);
            Assert.AreEqual((2, TimeSpan.FromMinutes(20)), (lives.Count, lives.Next));
        }

        [Test]
        public void PlayTimeCountsOnlyWhileTheGameStepsIt()
        {
            var sniffs = Refills().Of(_sniffs);
            sniffs.TrySpend(1, "");
            Wait(1000);
            Assert.AreEqual(1, sniffs.Count);
            sniffs.Step(44);
            Assert.AreEqual((1, TimeSpan.FromSeconds(1)), (sniffs.Count, sniffs.Next));
            sniffs.Step(1);
            Assert.AreEqual(2, sniffs.Count);
            sniffs.TrySpend(2, "");
            sniffs.Set(2, "a new visit");
            Assert.AreEqual((2, TimeSpan.Zero), (sniffs.Count, sniffs.Next));
        }

        [Test]
        public void APackIsPaidOnce()
        {
            var inventory = Inventory();
            var refills = Refills(inventory);
            Assert.IsTrue(refills.TryBuy(_lives, "a test"));
            Assert.AreEqual((50, 5), (inventory.Coins, refills.Lives.Count));
            Assert.IsTrue(refills.TryBuy(_lives, "a test"));
            Assert.IsFalse(refills.TryBuy(_lives, "a test"), "too few coins");
            Assert.IsFalse(refills.TryBuy(_sniffs, "a test"), "not for sale");
            Assert.AreEqual((0, 7), (inventory.Coins, refills.Lives.Count));
        }

        [Test]
        public void ARefillStaysPlayableWhateverIsInTheSaveOrAdded()
        {
            var now = new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            foreach (long bad in new[] { long.MinValue, -5, long.MaxValue })
            {
                var data = new RefillData { Started = true, Count = (int)Math.Clamp(bad, int.MinValue, 0), Since = bad, Played = bad };
                Assert.That(new Refill(data, 5, TimeSpan.FromMinutes(20), () => now, () => { }).Count, Is.InRange(0, 5));
                data.Since = bad;
                data.Played = bad;
                Assert.That(new Refill(data, 5, TimeSpan.FromMinutes(20), null, () => { }).Count, Is.InRange(0, 5));
            }
            var lives = new Refill(new RefillData(), 5, TimeSpan.FromMinutes(20), () => now, () => { });
            lives.Add(int.MaxValue);
            Assert.AreEqual(int.MaxValue, lives.Count);
            lives.Add(int.MinValue);
            lives.Add(-5);
            Assert.AreEqual(0, lives.Count);
        }

        [Test]
        public void ABoosterIsSpentWhenItIsUsedAndNotWhileItIsLocked()
        {
            var inventory = Inventory();
            var boosters = new Boosters(inventory, Signals, Cheats);
            int used = 0;
            Signals.Sent += s => used += s.Kind == SignalKind.BoosterUsed && s.Id == "hammer" ? 1 : 0;
            Assert.IsFalse(boosters.TryUse(_hammer, "level 1"), "none");
            boosters.Give(_hammer, 1, "level 1");
            boosters.Lock(_hammer, 3);
            Assert.IsFalse(boosters.CanUse(_hammer) || boosters.TryUse(_hammer, "level 1"), "locked");
            Assert.IsTrue(boosters.TryUse(_hammer, "level 1", free: true));
            Assert.AreEqual((1, 1), (boosters.Count(_hammer), used), "a free one is not spent");
            boosters.OpenAll();
            Assert.IsTrue(boosters.TryUse(_hammer, "level 1"));
            Assert.AreEqual((0, 2), (boosters.Count(_hammer), used));
            Assert.IsTrue(boosters.TryUseOrBuy(_hammer, "level 1"));
            Assert.IsFalse(boosters.TryUseOrBuy(_hammer, "level 1"), "too few coins");
            Assert.AreEqual((0, 3, 40), (boosters.Count(_hammer), used, inventory.Coins));
        }

        [Test]
        public void ALockedBoosterIsNeitherBoughtNorUsed()
        {
            var inventory = Inventory();
            var boosters = new Boosters(inventory, Signals, Cheats);
            int coins = inventory.Coins;
            boosters.Lock(_hammer, 3);
            Assert.IsFalse(boosters.TryUseOrBuy(_hammer, "level 1"));
            Assert.AreEqual((0, coins), (boosters.Count(_hammer), inventory.Coins));
            Assert.IsTrue(boosters.TryUseOrBuy(_hammer, "level 1", evenLocked: true));
            Assert.AreEqual((0, coins - _hammer.Price), (boosters.Count(_hammer), inventory.Coins));
        }

        [Test]
        public void ARewardOfLivesGoesToTheLives()
        {
            var inventory = Inventory();
            var refills = Refills(inventory);
            new Rewards(inventory, refills, _config, null, null, new Counters(), Cheats).Give(new[] { new ItemAmount { Item = _life, Count = 2 }, new ItemAmount { Item = _hammer, Count = 1 } }, "a test");
            Assert.AreEqual((5, 0, 1), (refills.Lives.Count, inventory.Count(_life), inventory.Count(_hammer)));
        }

        // ---- What a label shows while pictures fly to it

        [Test]
        public void EachPictureThatLandsBringsItsShare()
        {
            var counters = new Counters();
            var land = counters.TakeOff(_coins, 20, 8);
            Assert.AreEqual(200, counters.Shown(_coins, 220, 200));
            Assert.AreEqual(3, counters.Shown(_hammer, 3, 1), "nothing of it flies");
            Assert.AreEqual(220, counters.Shown(_coins, 220, int.MaxValue), "a label that is switched on in the middle");
            var seen = Enumerable.Range(0, 8).Select(_ => { land(); return counters.Shown(_coins, 220, 200); });
            CollectionAssert.AreEqual(new[] { 202, 204, 206, 208, 211, 214, 217, 220 }, seen);
        }

        [Test]
        public void ASecondRewardFliesBesideTheFirst()
        {
            var counters = new Counters();
            int shown = 200;
            var first = counters.TakeOff(_coins, 4, 2);
            first();
            Assert.AreEqual(202, shown = counters.Shown(_coins, 204, shown));
            var second = counters.TakeOff(_coins, 5, 1);
            Assert.AreEqual(202, shown = counters.Shown(_coins, 209, shown));
            second();
            Assert.AreEqual(207, shown = counters.Shown(_coins, 209, shown), "whichever lands first");
            first();
            Assert.AreEqual(209, counters.Shown(_coins, 209, shown));
        }

        [Test]
        public void SpendingWhileTheyFlyShowsNoMoreThanThereIsAndNotLessThanNothing()
        {
            var counters = new Counters();
            var land = counters.TakeOff(_coins, 20, 1);
            Assert.AreEqual(120, counters.Shown(_coins, 120, 200));
            Assert.AreEqual(0, counters.Shown(_coins, 0, 200));
            land();
            Assert.AreEqual(0, counters.Shown(_coins, 0, 0));
        }

        [Test]
        public void ALateTakeOffTakesNothingBack()
        {
            var counters = new Counters();
            int changes = 0;
            counters.TookOff += item => changes += item.Is(_coins) ? 1 : 0;
            counters.Landed += item => changes += item.Is(_coins) ? 1 : 0;
            var land = counters.TakeOff(_coins, 20, 2);
            Assert.AreEqual(220, counters.Shown(_coins, 220, 220));
            Assert.AreEqual(210, counters.Shown(_coins, 220, 210), "it was still counting");
            land();
            land();
            Assert.AreEqual((220, 3), (counters.Shown(_coins, 220, 220), changes));
        }
    }
}
