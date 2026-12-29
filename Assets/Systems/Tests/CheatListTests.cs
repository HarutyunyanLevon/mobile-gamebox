using System.Linq;
using System.Text.RegularExpressions;
using Gamebox.Cheats;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Gamebox.Tests
{
    public class CheatListTests
    {
        const string Me = "Me";
        readonly Regex _taken = new("both on V"), _common = new("cannot have W");
        CheatList _cheats;
        int _runs;

        [SetUp]
        public void MakeList() => (_cheats, _runs) = (new CheatList(), 0);

        [Test]
        public void AKeyIsForOneCheat()
        {
            _cheats.Add(Me, "Group", "First", () => { }, key: Key.V);
            LogAssert.Expect(LogType.Error, _taken);
            _cheats.Add(Me, "Group", "Second", () => { }, key: Key.V);
            CollectionAssert.AreEqual(new[] { Key.V, Key.None }, _cheats.All.Select(c => c.Key));
        }

        [Test]
        public void AnOwnCheatCannotHaveACommonKey()
        {
            LogAssert.Expect(LogType.Error, _common);
            _cheats.Add(Me, "Group", "Mine", () => { }, key: Key.W);
            Assert.AreEqual(Key.None, _cheats.All.Single().Key);
        }

        [Test]
        public void CommonCheatsHaveTheirOwnKeysAndIcons()
        {
            CollectionAssert.AllItemsAreUnique(CommonCheat.All.Select(c => c.Key));
            foreach (var panel in new[] { CommonCheat.Again, CommonCheat.Stop, CommonCheat.Step, CommonCheat.Keys, CommonCheat.Open, Key.Digit1, Key.Digit8 })
                Assert.False(CommonCheat.All.Any(c => c.Key == panel), $"{panel}");
            var icons = new SerializedObject(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Hub/Root.prefab").GetComponentInChildren<CheatSides>(true)).FindProperty("_icons");
            var names = Enumerable.Range(0, icons.arraySize).Select(i => icons.GetArrayElementAtIndex(i).objectReferenceValue.name).ToArray();
            foreach (var common in CommonCheat.All) CollectionAssert.Contains(names, common.Icon);
        }

        [Test]
        public void RemoveTakesOnlyTheOwnersCheats()
        {
            _cheats.Add(Me, CommonCheat.Win, "Win", () => { });
            _cheats.AddChip(Me, "Level", "7", () => { });
            _cheats.Add(CheatList.Shared, CommonCheat.Mute, "Mute", () => { });
            _cheats.Use(new Plain.Log());
            _cheats.Seed = "5";
            _cheats.Remove(Me);
            Assert.AreEqual("Mute", _cheats.All.Single().Name);
            Assert.Null(_cheats.Log);
            Assert.AreEqual("", _cheats.Seed);
        }

        [Test]
        public void TheLastCheatRunsAgainAlsoInAnotherGame()
        {
            _cheats.RunLast(); // none yet
            _cheats.Add(Me, CommonCheat.Win, "Win", () => _runs++);
            _cheats.Run(_cheats.All[0]);
            _cheats.RunLast();
            Assert.AreEqual(2, _runs);
            _cheats.Remove(Me);
            _cheats.RunLast();
            Assert.AreEqual(2, _runs, "gone");
            _cheats.Add("Another", CommonCheat.Win, "Finish", () => _runs += 10);
            _cheats.RunLast();
            Assert.AreEqual((12, "Finish"), (_runs, _cheats.LastName));
        }

        [Test]
        public void NotesSayWhenACheatDidIt()
        {
            _cheats.Add(Me, "Group", "Coins", () => _cheats.Note(CheatList.Wallet, "Coins +5"));
            _cheats.Run(_cheats.All[0]);
            _cheats.Note(CheatList.Wallet, "Coins +1");
            CollectionAssert.AreEqual(new[] { "Coins +5 (cheat)", "Coins +1" }, _cheats.AppLog.Visible.Select(e => e.Text));
        }
    }
}
