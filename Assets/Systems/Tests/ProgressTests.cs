using Gamebox.Core;
using Gamebox.Meta;
using NUnit.Framework;

namespace Gamebox.Tests
{
    public class ProgressTests : SystemTest
    {
        const string Game = "game", Level = "01";

        static readonly ModuleAsset _module = Asset<ModuleAsset>(m => (m.Id, m.Progress) = (Game, "{0} of {1} levels"));
        Progress Progress() => new(Save, Cheats);

        [Test]
        public void ALevelKeepsItsBestAndCountsWinsAndLosses()
        {
            var progress = Progress();
            Assert.IsTrue(progress.Record(Game, Level, Outcome.Won, 50, 2));
            Assert.IsFalse(progress.Record(Game, Level, Outcome.Lost, 40, 1));
            Assert.IsTrue(progress.Record(Game, Level, Outcome.Played, 60));
            Restart();
            progress = Progress();
            Assert.AreEqual((60, 2, 1, 1, true), (progress.Best(Game, Level), progress.Stars(Game, Level), progress.Wins(Game, Level), progress.Losses(Game, Level), progress.IsWon(Game, Level)));
            Assert.AreEqual((0, false), (progress.Best("another", Level), progress.IsWon(Game, "02")));
        }

        [Test]
        public void TheLineIsEmptyUntilTheGameTells()
        {
            Assert.AreEqual("", Progress().LineOf(_module));
            Progress().Tell(Game, 0, 14);
            Restart();
            Assert.AreEqual("0 of 14 levels", Progress().LineOf(_module));
            Save.Write();
            Progress().Tell(Game, 0, 14);
            Assert.IsFalse(Save.IsDirty, "nothing new");
        }
    }
}
