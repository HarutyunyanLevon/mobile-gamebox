using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Gamebox.Cheats;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Gamebox.Tests
{
    public class CheatListTests
    {
        const string Me = "me", Another = "another", Wallet = "wallet", Mine = "mine", Coins = "coins";
        CheatList _cheats;
        int _runs;

        static CheatSheetAsset Sheet(string id, int order, params CheatSheetAsset.Entry[] cheats)
        {
            var sheet = ScriptableObject.CreateInstance<CheatSheetAsset>();
            (sheet.Id, sheet.Title, sheet.Order, sheet.Cheats) = (id, id, order, cheats);
            return sheet;
        }

        static CheatSheetAsset.Entry Entry(string id, Key key = Key.None, params int[] amounts) => new() { Id = id, Name = $"The {id}", Icon = "", Group = "", Ask = "", Key = key, Amounts = amounts };

        [SetUp]
        public void MakeList()
        {
            _runs = 0;
            _cheats = new CheatList(
                Sheet(CommonCheat.Sheet, 0, Entry(CommonCheat.Win, Key.W), Entry(CommonCheat.Print, Key.P)),
                Sheet(Wallet, 1, Entry(Coins, Key.None, 5, 50)),
                Sheet(Me, 0, Entry(Mine, Key.V), Entry(CommonCheat.Win)),
                Sheet(Another, 0, Entry(Mine, Key.W)));
            _cheats.Open(Wallet);
            _cheats.BindAmount(Wallet, Coins, n => { _runs += n; _cheats.Note(CheatList.Wallet, $"Coins {n}"); });
        }

        void OpenMe()
        {
            _cheats.Open(Me, new Plain.Log());
            _cheats.Bind(Me, CommonCheat.Win, () => _runs++);
            _cheats.Bind(Me, Mine, () => { });
        }

        [Test]
        public void ACheatIsInItsSheetAndInTheCode()
        {
            LogAssert.Expect(LogType.Error, new Regex("'nothing' of me is not in its sheet"));
            _cheats.Open(Me);
            _cheats.Bind(Me, "nothing", () => { });
            _cheats.Bind(Me, CommonCheat.Win, () => { });
            LogAssert.Expect(LogType.Error, new Regex("'mine' is in the sheet of me, but nothing does it"));
            _cheats.Check();
            _cheats.Check(); // once is enough
        }

        [Test]
        public void ACommonCheatHasTheNameOfTheGameAndTheCommonKey()
        {
            OpenMe();
            Assert.AreEqual(("The win", Key.W), (_cheats.All.Single(c => c.Id == CommonCheat.Win).Name, _cheats.All.Single(c => c.Id == CommonCheat.Win).Key));
        }

        [Test]
        public void AnOwnCheatCannotHaveACommonKey()
        {
            _cheats.Open(Another);
            LogAssert.Expect(LogType.Error, new Regex("both on W"));
            _cheats.Bind(Another, Mine, () => { });
            Assert.AreEqual(Key.None, _cheats.All.Last().Key);
        }

        [Test]
        public void TheGameComesFirstAndTheChosenTabStays()
        {
            OpenMe();
            Assert.AreEqual((Me, 2), (_cheats.Tab.Id, _cheats.Tabs.Count));
            CollectionAssert.AreEqual(new[] { Mine, CommonCheat.Win }, _cheats.In(_cheats.Tab).Select(c => c.Id), "in the order of the sheet");
            _cheats.Choose(Wallet);
            _cheats.Remove(Me);
            _cheats.Open(Another, new Plain.Log());
            Assert.AreEqual(Wallet, _cheats.Tab.Id);
            _cheats.Choose(Another);
            _cheats.Remove(Another);
            Assert.AreEqual(Wallet, _cheats.Tab.Id, "what is left");
        }

        [Test]
        public void RemoveTakesOnlyTheOwnersCheats()
        {
            OpenMe();
            _cheats.Seed = "5";
            _cheats.Remove(Me);
            Assert.AreEqual(Coins, _cheats.All.Single().Id);
            Assert.Null(_cheats.Log);
            Assert.AreEqual("", _cheats.Seed);
        }

        [Test]
        public void TheLastCheatRunsAgainAlsoInAnotherGame()
        {
            _cheats.RunLast(); // none yet
            OpenMe();
            _cheats.Run(_cheats.All.Single(c => c.Id == CommonCheat.Win));
            _cheats.RunLast();
            Assert.AreEqual(2, _runs);
            _cheats.Remove(Me);
            _cheats.RunLast();
            Assert.AreEqual(2, _runs, "gone");
            _cheats.Bind(Another, CommonCheat.Win, () => _runs += 10);
            _cheats.RunLast();
            Assert.AreEqual((12, "The win"), (_runs, _cheats.LastName));
            _cheats.Run(_cheats.All[0], -7);
            _cheats.RunLast();
            Assert.AreEqual((-2, "The coins -7"), (_runs, _cheats.LastName));
        }

        [Test]
        public void ATickInTheCommonSheetClosesTheListInEveryGame()
        {
            var win = Entry(CommonCheat.Win);
            win.Closes = true;
            var cheats = new CheatList(Sheet(CommonCheat.Sheet, 0, win), Sheet(Me, 0, Entry(CommonCheat.Win), Entry(Mine)));
            var done = new List<string>();
            cheats.Closing += () => done.Add("closed");
            cheats.Bind(Me, CommonCheat.Win, () => done.Add("won"));
            cheats.Bind(Me, Mine, () => done.Add("mine"));
            foreach (var cheat in cheats.All) cheats.Run(cheat);
            CollectionAssert.AreEqual(new[] { "closed", "won", "mine" }, done);

            done.Clear();
            cheats.Run(cheats.All[0]);
            cheats.RunLast();
            CollectionAssert.AreEqual(new[] { "closed", "won", "closed", "won" }, done, "again closes it too");

            done.Clear();
            System.Action yes = null;
            cheats.Asks = (_, _, then) => yes = then;
            cheats.All[0].Ask = "Sure?";
            cheats.Run(cheats.All[0]);
            Assert.IsEmpty(done, "not before the yes");
            yes();
            CollectionAssert.AreEqual(new[] { "closed", "won" }, done);
        }

        [Test]
        public void AnAmountThatIsSetHasNoPlus()
        {
            Assert.AreEqual(("+5", "-5"), (_cheats.All[0].TextOf(5), _cheats.All[0].TextOf(-5)));
            _cheats.All[0].Sets = true;
            Assert.AreEqual(("0", "5"), (_cheats.All[0].TextOf(0), _cheats.All[0].TextOf(5)));
            _cheats.Run(_cheats.All[0], 5);
            Assert.AreEqual("The coins 5", _cheats.LastName);
        }

        [Test]
        public void NotesSayWhenACheatDidIt()
        {
            _cheats.Run(_cheats.All[0], 5);
            _cheats.Note(CheatList.Wallet, "Coins 1");
            _cheats.Run(new CheatList.Cheat { Run = () => _cheats.Note(CheatList.Wallet, $"Coins 2, from {CheatList.Reason}") });
            CollectionAssert.AreEqual(new[] { "Coins 5 (cheat)", "Coins 1", "Coins 2, from a cheat" }, _cheats.AppLog.Visible.Select(e => e.Text));
        }

        [Test]
        public void FiltersAndTheSearchWorkInEveryLogAndEachLineIsWrittenOnce()
        {
            int written = 0;
            _cheats.Written += _ => written++;
            _cheats.Show(CheatList.Wallet, false);
            OpenMe();
            _cheats.Note(CheatList.Wallet, "Coins");
            _cheats.Note(CheatList.App, "Saved");
            _cheats.Log.Info("A move");
            Assert.AreEqual(3, written);
            CollectionAssert.AreEqual(new[] { "Saved", "A move" }, _cheats.Log.Visible.Select(e => e.Text));
            _cheats.Search = "move";
            Assert.AreEqual("A move", _cheats.Log.Visible.Single().Text);
            _cheats.Remove(Me);
            _cheats.Search = "";
            CollectionAssert.AreEqual(new[] { "Saved" }, _cheats.AppLog.Visible.Select(e => e.Text));
        }
    }
}
