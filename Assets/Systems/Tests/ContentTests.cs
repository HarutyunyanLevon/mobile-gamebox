using System.Linq;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Meta;
using NUnit.Framework;
using UnityEditor;

namespace Gamebox.Tests
{
    // The shared items, quests and achievements as they are in the project.
    public class ContentTests : SystemTest
    {
        static EconomyAsset Economy => AssetDatabase.LoadAssetAtPath<EconomyAsset>("Assets/Systems/Economy/Content/Economy.asset");
        static MetaAsset Meta => AssetDatabase.LoadAssetAtPath<MetaAsset>("Assets/Systems/Meta/Content/Meta.asset");

        [Test]
        public void EveryItemCanBeShownAndBought()
        {
            foreach (var item in Economy.Items)
                Assert.IsTrue(item.Id != "" && item.Title != "" && item.Text != "" && item.Icon != null && item.Price > 0, item.name);
            CollectionAssert.AllItemsAreUnique(Economy.Items.Select(i => i.Id));
        }

        // Old saves never get start items, so what a later game adds is a gift in that game.
        [Test]
        public void TheBoostersOfTheTileGameAreForSaleButNotOwnedAtTheStart()
        {
            foreach (string id in new[] { "undo", "takeout", "magnet" })
            {
                Assert.AreEqual(1, Economy.Items.Count(i => i.Id == id), id);
                Assert.IsFalse(Economy.Start.Any(a => a.Item.Id == id), id);
            }
        }

        [Test]
        public void EveryTaskHasATitleAndAReward()
        {
            foreach (var list in new[] { Meta.Quests, Meta.Achievements })
            {
                foreach (var task in list.Tasks)
                    Assert.IsTrue(task.Title != "" && task.Reward.Length > 0 && task.Reward.All(r => r.Item != null && r.Count > 0), task.name);
                CollectionAssert.AllItemsAreUnique(list.Tasks.Select(t => t.Id));
            }
        }

        [TestCase("first-win", "match3", 1)]
        [TestCase("first-win", "tiles", 1)]
        [TestCase("win-14", "match3", 1)]
        [TestCase("win-14", "tiles", 0)]
        [TestCase("route-30", "match3", 0)]
        [TestCase("route-30", "tiles", 1)]
        public void AWonLevelCountsForItsOwnGame(string id, string game, int expected)
        {
            using var book = new TaskBook(Meta.Achievements, Save, Signals, Clock, Cheats);
            Signals.Send(SignalKind.LevelWon, game);
            Assert.AreEqual(expected, book.Progress(Meta.Achievements.Tasks.Single(t => t.Id == id)));
        }

        // Signals are saved by number: one put in the middle would change these.
        [TestCase("tie-bundles", SignalKind.BundleTied)]
        [TestCase("first-page", SignalKind.PageFilled)]
        [TestCase("whole-album", SignalKind.PageFilled)]
        [TestCase("finish-visits", SignalKind.VisitFinished)]
        public void TasksCountTheirSignal(string id, SignalKind expected) =>
            Assert.AreEqual(expected, Meta.Quests.Tasks.Concat(Meta.Achievements.Tasks).Single(t => t.Id == id).Signal);
    }
}
