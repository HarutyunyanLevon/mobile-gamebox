using System.IO;
using System.Reflection;
using Gamebox.Cheats;
using Gamebox.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Gamebox.Tests
{
    public class LogWriterTests : SystemTest
    {
        const int Kept = 3;

        [SetUp] public void UseFolder() => SaveFile.Folder = Folder;
        [TearDown] public void LeaveFolder() => SaveFile.Folder = null;

        [Test]
        public void ARunWritesItsOwnFileAndOnlyTheLastOnesStay()
        {
            Directory.CreateDirectory(LogWriter.Folder);
            for (int i = 0; i < 5; i++) File.WriteAllText(System.IO.Path.Combine(LogWriter.Folder, $"run-2000010{i + 1}-000000-000.txt"), "old");
            string other = System.IO.Path.Combine(LogWriter.Folder, "match3-20000101-000000-000.txt");
            File.WriteAllText(other, "saved by hand");
            var writer = new GameObject().AddComponent<LogWriter>();
            try
            {
                var fields = new SerializedObject(writer);
                fields.FindProperty("_keep").intValue = Kept;
                fields.ApplyModifiedPropertiesWithoutUndo();
                writer.Use(Cheats);
                writer.Write();
                Assert.IsFalse(File.Exists(writer.File), "nothing to write");
                Cheats.Note(CheatList.Wallet, "Coins +20");
                writer.Write();
                Cheats.Note(CheatList.App, "Saved");
                writer.Write();
                var lines = File.ReadAllLines(writer.File);
                Assert.AreEqual(2, lines.Length);
                StringAssert.EndsWith("Wallet: Coins +20", lines[0]);
                Assert.AreEqual(Kept, Directory.GetFiles(LogWriter.Folder, "run-*").Length);
                Assert.IsTrue(File.Exists(System.IO.Path.Combine(LogWriter.Folder, "run-20000105-000000-000.txt")) && File.Exists(other), "the newest, and what is not of a run");
            }
            finally
            {
                typeof(LogWriter).GetMethod("OnDestroy", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(writer, null); // Unity calls it only in play
                Object.DestroyImmediate(writer.gameObject);
            }
        }
    }
}
