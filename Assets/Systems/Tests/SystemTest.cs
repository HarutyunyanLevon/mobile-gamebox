using System;
using System.IO;
using Gamebox.Cheats;
using Gamebox.Core;
using NUnit.Framework;
using UnityEngine;

namespace Gamebox.Tests
{
    // A save file in a folder of its own, and a clock that stands still until it is moved.
    public abstract class SystemTest
    {
        protected string Folder { get; private set; }
        protected string Path => System.IO.Path.Combine(Folder, "save.json");
        protected SaveFile Save { get; private set; }
        protected Clock Clock { get; private set; }
        protected Signals Signals { get; private set; }
        protected CheatList Cheats { get; private set; }

        [SetUp]
        public void MakeSystems()
        {
            Folder = System.IO.Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString());
            Directory.CreateDirectory(Folder);
            Clock = new Clock(() => new DateTime(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc));
            Signals = new Signals();
            Cheats = new CheatList();
            Save = new SaveFile(Path);
        }

        [TearDown] public void DeleteFolder() => Directory.Delete(Folder, true);

        // As after closing and opening the app.
        protected void Restart()
        {
            Save.Write();
            Save = new SaveFile(Path);
        }

        protected static T Asset<T>(Action<T> fill) where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            return asset;
        }
    }
}
