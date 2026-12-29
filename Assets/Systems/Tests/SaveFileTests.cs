using System;
using System.IO;
using System.Text.RegularExpressions;
using Gamebox.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gamebox.Tests
{
    public class SaveFileTests : SystemTest
    {
        [Serializable] class Data { public int Number; }

        void Set(int number)
        {
            Save.Part<Data>("a").Number = number;
            Save.Changed();
            Save.Write();
        }

        [Test]
        public void PartsComeBack()
        {
            Set(7);
            Save.Part<Data>("b").Number = 8;
            Save.Changed();
            Restart();
            Assert.AreEqual((7, 8, 0), (Save.Part<Data>("a").Number, Save.Part<Data>("b").Number, Save.Part<Data>("c").Number));
        }

        [Test]
        public void APartNobodyReadIsKept()
        {
            Set(7);
            Restart();
            Save.Part<Data>("b").Number = 8;
            Save.Changed();
            Restart();
            Assert.AreEqual(7, Save.Part<Data>("a").Number);
        }

        [Test]
        public void AReplacedSaveIsNotOverwrittenByTheOldOne()
        {
            Set(7);
            Save.Replace("b {\"Number\":3}\n");
            Save.Part<Data>("a").Number = 9;
            Save.Changed();
            Restart();
            Assert.AreEqual((0, 3), (Save.Part<Data>("a").Number, Save.Part<Data>("b").Number));
        }

        [Test]
        public void OnlyChangesAreWritten()
        {
            Save.Part<Data>("a").Number = 1;
            Save.Write();
            Assert.IsFalse(File.Exists(Path));
        }

        [TestCase("")]
        [TestCase("{\"Version\":1,\"Parts\":[{\"Key\"")]
        [TestCase("{\"Version\":99}")]
        public void ABrokenFileFallsBackToTheBackup(string broken)
        {
            Set(1);
            Set(2);
            File.WriteAllText(Path, broken);
            LogAssert.Expect(LogType.Error, new Regex("^Save .*"));
            Assert.AreEqual(1, new SaveFile(Path).Part<Data>("a").Number);
        }

        [Test]
        public void DeleteStartsOver()
        {
            Set(1);
            Set(2);
            Save.Delete();
            Restart();
            Assert.AreEqual(0, Save.Part<Data>("a").Number);
        }
    }
}
