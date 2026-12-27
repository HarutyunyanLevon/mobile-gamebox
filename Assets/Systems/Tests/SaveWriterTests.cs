using System.IO;
using System.Text.RegularExpressions;
using Gamebox.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Gamebox.Tests
{
    // With the delays the class starts with: 10 seconds, 1 when urgent.
    public class SaveWriterTests : SystemTest
    {
        SaveWriter _writer;

        [SetUp]
        public void MakeWriter()
        {
            _writer = new GameObject("Writer").AddComponent<SaveWriter>();
            _writer.Use(Save);
        }

        [TearDown] public void DeleteWriter() => Object.DestroyImmediate(_writer.gameObject);

        [Test]
        public void AChangeWaitsAndAnUrgentOneDoesNot()
        {
            Save.Changed();
            _writer.Step(9);
            Assert.IsTrue(Save.IsDirty);
            _writer.Step(1);
            Assert.IsFalse(Save.IsDirty);

            Save.ChangedUrgently();
            _writer.Step(0.5f);
            Assert.IsTrue(Save.IsDirty);
            _writer.Step(0.5f);
            Assert.AreEqual((false, false), (Save.IsDirty, Save.IsUrgent));
        }

        [Test]
        public void AFailedWriteIsLoggedOnceAndTriedAgainAfterTheDelay()
        {
            string blocker = Path + ".new"; // a folder where the file should go
            Directory.CreateDirectory(blocker);
            LogAssert.Expect(LogType.Exception, new Regex(".*"));
            Save.ChangedUrgently();
            _writer.Step(1);
            _writer.Step(10); // fails again, silently
            Directory.Delete(blocker);
            _writer.Step(9);
            Assert.IsTrue(Save.IsDirty);
            _writer.Step(1);
            Assert.IsFalse(Save.IsDirty);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
