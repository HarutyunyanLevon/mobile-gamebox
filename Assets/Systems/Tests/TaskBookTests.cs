using System;
using System.Collections.Generic;
using System.Linq;
using Gamebox.Core;
using Gamebox.Meta;
using NUnit.Framework;

namespace Gamebox.Tests
{
    public class TaskBookTests : SystemTest
    {
        static TaskAsset Task(string id, SignalKind kind, string signalId = "", int target = 3) =>
            Asset<TaskAsset>(t => (t.Id, t.Signal, t.SignalId, t.Target) = (id, kind, signalId, target));

        static readonly Func<TaskAsset[]> Two = () => new[] { Task("win", SignalKind.LevelWon), Task("box", SignalKind.PieceCleared, "box") };

        TaskBook Book(TaskAsset[] tasks, int perDay = 0) => new(Asset<TaskListAsset>(l => (l.Id, l.Tasks, l.PerDay) = ("book", tasks, perDay)), Save, Signals, Clock, Cheats);

        [Test]
        public void OnlyItsOwnSignalsCountUpToTheTarget()
        {
            var tasks = Two();
            using var book = Book(tasks);
            int completed = 0;
            book.Completed += _ => completed++;
            Signals.Send(SignalKind.LevelWon, "match3");
            Signals.Send(SignalKind.PieceCleared, "ice", 10);
            Signals.Send(SignalKind.PieceCleared, "box", 10);
            Signals.Send(SignalKind.PieceCleared, "box", 10);
            Assert.AreEqual((1, 3, 1), (book.Progress(tasks[0]), book.Progress(tasks[1]), completed));
        }

        [Test]
        public void ARewardIsClaimedOnce()
        {
            var tasks = Two();
            using (var book = Book(tasks))
            {
                Assert.IsFalse(book.TryClaim(tasks[0]));
                book.CompleteAll();
                Assert.IsTrue(book.TryClaim(tasks[0]));
                Assert.IsFalse(book.TryClaim(tasks[0]));
            }
            Restart();
            using var again = Book(tasks);
            Assert.IsFalse(again.TryClaim(tasks[0]));
            Assert.IsTrue(again.AnyToClaim);
        }

        [Test]
        public void ACheatSetsOneTask()
        {
            var tasks = Two();
            using var book = Book(tasks);
            book.Set(tasks[0], 2);
            Assert.AreEqual((2, 0, false), (book.Progress(tasks[0]), book.Progress(tasks[1]), book.AnyToClaim));
            book.Set(tasks[0], int.MaxValue);
            Assert.IsTrue(book.TryClaim(tasks[0]));
            book.Set(tasks[0], 1);
            Assert.AreEqual((1, false), (book.Progress(tasks[0]), book.IsClaimed(tasks[0])));
        }

        [Test]
        public void ANewDayBringsOtherQuestsFromZero()
        {
            var tasks = Enumerable.Range(0, 8).Select(i => Task($"{i}", SignalKind.LevelWon)).ToArray();
            using var book = Book(tasks, 3);
            var first = book.Tasks.ToArray();
            Signals.Send(SignalKind.LevelWon);
            Assert.AreEqual((3, 1), (first.Length, book.Progress(first[0])));
            Restart();
            using (var reopened = Book(tasks, 3))
            {
                CollectionAssert.AreEqual(first, reopened.Tasks);
                Assert.AreEqual(1, reopened.Progress(first[0]));
            }
            var seen = first.ToHashSet();
            for (int day = 0; day < 7; day++)
            {
                Clock.Shift += TimeSpan.FromDays(1);
                foreach (var task in book.Tasks)
                {
                    Assert.AreEqual(0, book.Progress(task));
                    seen.Add(task);
                }
                Signals.Send(SignalKind.LevelWon);
            }
            Assert.Greater(seen.Count, 3);
        }

        [Test]
        public void AClockSetBackBringsNoEarlierDay()
        {
            var tasks = Enumerable.Range(0, 8).Select(i => Task($"{i}", SignalKind.LevelWon)).ToArray();
            using var book = Book(tasks, 3);
            var today = book.Tasks.ToArray();
            book.CompleteAll();
            foreach (var task in today) Assert.IsTrue(book.TryClaim(task));
            Clock.Shift -= TimeSpan.FromDays(1);
            CollectionAssert.AreEqual(today, book.Tasks);
            Assert.IsFalse(book.AnyToClaim);
            Clock.Shift += TimeSpan.FromDays(1);
            foreach (var task in today) Assert.IsTrue(book.IsClaimed(task));
        }

        [Test]
        public void ADoneQuestIsPaidWhenItsDayEnds()
        {
            var tasks = Enumerable.Range(0, 8).Select(i => Task($"{i}", SignalKind.LevelWon)).ToArray();
            TaskAsset[] today;
            using (var book = Book(tasks, 3))
            {
                today = book.Tasks.ToArray();
                book.CompleteAll();
                book.TryClaim(today[0]);
            }
            Restart();
            Clock.Shift += TimeSpan.FromDays(1);
            using var next = Book(tasks, 3);
            var paid = new List<TaskAsset>();
            int claimed = 0;
            next.Missed += paid.Add;
            Signals.Sent += s => claimed += s.Kind == SignalKind.QuestClaimed ? 1 : 0;
            Assert.IsFalse(next.AnyToClaim);
            Assert.IsFalse(next.AnyToClaim);
            CollectionAssert.AreEquivalent(today.Skip(1), paid);
            Assert.AreEqual(2, claimed);
        }
    }
}
