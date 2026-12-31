using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Economy;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Gamebox.Tests
{
    // What every system and every game owes the others: docs/gamedev/SYSTEMS.md. That code does what each sheet says is KeysMeanTheSameEverywhere in the play tests.
    public class ContractTests
    {
        // Buttons are bound with Buttons.Bind. These have not moved yet: take a folder out when its game has.
        static readonly string[] _notMoved = { "Assets/Games/Merge/", "Assets/Games/Hidden/", "Assets/Games/Tiles/" };
        const string Binder = "Assets/Core/Buttons.cs";

        static readonly string[] _systems = { "wallet", "lives", "boosters", "rewards", "quests", "story", "windows", "time", "savefile", "settings" };

        static GameObject Root => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Hub/Root.prefab");
        static T[] All<T>() where T : Object => AssetDatabase.FindAssets($"t:{typeof(T).Name}").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<T>).ToArray();

        static Object[] ListOf(Component component, string field)
        {
            var list = new SerializedObject(component).FindProperty(field);
            return Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }

        // Those that the app has.
        static CheatSheetAsset[] Sheets => ListOf(Root.GetComponents<MonoBehaviour>().Single(c => c.GetType().Name == "RootScope"), "_sheets").Cast<CheatSheetAsset>().ToArray();
        static CheatSheetAsset Common => Sheets.Single(s => s.Id == CommonCheat.Sheet);

        [Test]
        public void TheAppHasEverySheet() => CollectionAssert.AreEquivalent(All<CheatSheetAsset>(), Sheets);

        [Test]
        public void EverySystemAndEveryGameHasCheatsAndALogFilter()
        {
            var games = All<ModuleAsset>().Where(m => m.Scene != "").Select(m => m.Id).ToArray();
            foreach (string id in _systems.Concat(games))
            {
                var sheet = Sheets.SingleOrDefault(s => s.Id == id);
                Assert.NotNull(sheet, id);
                Assert.AreEqual(games.Contains(id), sheet.Order == 0, $"{id}: only a game has the order 0");
                Assert.IsNotEmpty(sheet.Cheats, id);
                Assert.IsNotEmpty(sheet.Filters, id);
            }
            Assert.AreEqual(_systems.Length + games.Length + 1, Sheets.Length);
        }

        [Test]
        public void EveryCheatHasItsNameAndEachIdIsThereOnce()
        {
            foreach (var sheet in Sheets)
            {
                CollectionAssert.AllItemsAreUnique(sheet.Cheats.Select(c => c.Id), sheet.name);
                CollectionAssert.AllItemsAreUnique(sheet.Filters.Select(f => f.Id), sheet.name);
                foreach (var cheat in sheet.Cheats) Assert.True(cheat.Id != "" && cheat.Name != "", $"{sheet.name}: {cheat.Id}");
                foreach (var filter in sheet.Filters) Assert.True(filter.Id != "" && filter.Title != "", $"{sheet.name}: {filter.Id}");
            }
        }

        [Test]
        public void EveryIconIsThereAndHasOneMeaning()
        {
            var icons = ListOf(Root.GetComponentInChildren<CheatSides>(true), "_icons").Select(i => i.name).ToArray();
            CollectionAssert.AllItemsAreUnique(icons);
            var meanings = new Dictionary<string, string>();
            foreach (var sheet in Sheets)
            {
                if (sheet != Common) Check(sheet.Icon, $"tab {sheet.Id}");
                foreach (var cheat in sheet.Cheats) if (cheat.Icon != "") Check(cheat.Icon, cheat.Id);
            }

            void Check(string icon, string meaning)
            {
                CollectionAssert.Contains(icons, icon, meaning);
                Assert.True(!meanings.TryGetValue(icon, out string other) || other == meaning, $"{icon} is for {other} and for {meaning}");
                meanings[icon] = meaning;
            }
        }

        [Test]
        public void NoTwoCheatsShareAKey()
        {
            var all = Sheets.SelectMany(s => s.Cheats.Where(c => c.Key != Key.None).Select(c => (c.Key, Name: $"{s.Id} {c.Id}"))).ToArray();
            foreach (var same in all.GroupBy(c => c.Key)) Assert.AreEqual(1, same.Count(), $"{same.Key}: {string.Join(", ", same.Select(c => c.Name))}");
        }

        [Test]
        public void EveryIdOfCommonCheatIsInTheCommonSheet()
        {
            var ids = typeof(CommonCheat).GetFields().Where(f => f.IsLiteral).Select(f => (string)f.GetRawConstantValue()).Except(new[] { CommonCheat.Sheet, CommonCheat.Speed });
            CollectionAssert.IsSubsetOf(ids, Common.Cheats.Select(c => c.Id));
        }

        // Until the games use these assets themselves and lose their own numbers.
        [Test]
        public void EnergyAndSniffsAreAsInTheirGames()
        {
            var refills = All<EconomyAsset>().Single().Refills;
            var (energy, sniffs) = (refills.Single(r => r.Id == "energy"), refills.Single(r => r.Id == "sniffs"));
            Assert.AreEqual((Number("Merge", "MaxEnergy"), Number("Merge", "StartEnergy"), Number("Merge", "SecondsPerEnergy"), Number("Merge", "EnergyPack"), Number("Merge", "EnergyPrice"), false),
                ((float)energy.Most, (float)energy.Start, energy.Seconds, (float)energy.Pack, (float)energy.Price, energy.PlayTime));
            Assert.AreEqual((Number("Hidden", "Sniffs"), Number("Hidden", "Sniffs"), Number("Hidden", "SniffSeconds"), true), ((float)sniffs.Most, (float)sniffs.Start, sniffs.Seconds, sniffs.PlayTime));

            static float Number(string game, string field)
            {
                var at = new SerializedObject(AssetDatabase.LoadMainAssetAtPath($"Assets/Games/{game}/Content/Config.asset")).GetIterator();
                while (at.Next(true))
                    if (at.name == field) return at.propertyType == SerializedPropertyType.Integer ? at.intValue : at.floatValue;
                throw new KeyNotFoundException($"{game} has no {field}");
            }
        }

        [Test]
        public void ButtonsAreBoundInOneWay()
        {
            var found = Directory.GetFiles("Assets", "*.cs", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/'))
                .Where(f => f != Binder && !f.Contains("Tests/") && !_notMoved.Any(f.StartsWith) && Regex.IsMatch(File.ReadAllText(f), @"onClick\s*\.\s*AddListener"));
            CollectionAssert.IsEmpty(found);
        }
    }
}
