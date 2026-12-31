using System;
using System.IO;
using System.Linq;
using System.Text;
using Gamebox.Core;
using Gamebox.Plain;
using UnityEngine;

namespace Gamebox.Cheats
{
    // Writes what every log tells into one file for each run, and puts Unity's own warnings and errors into the logs.
    public class LogWriter : MonoBehaviour
    {
        const string FolderName = "logs", RunFile = "run-";

        [SerializeField, Min(1), Tooltip("Runs that are kept")] int _keep = 10;
        [SerializeField, Tooltip("Seconds until new lines are written")] float _every = 20;
        [SerializeField, Tooltip("Seconds after an error")] float _soon = 1;

        readonly StringBuilder _new = new();
        CheatList _cheats;
        string _file, _lastProblem;
        float _writeAt = float.MaxValue;

        public static string Folder => Path.Combine(SaveFile.Folder, FolderName);
        public string File => _file;

        // A time in the name sorts by itself.
        public static string NewFile(string name) => Path.Combine(Folder, $"{name}{DateTime.Now:yyyyMMdd-HHmmss-fff}.txt");

        public void Use(CheatList cheats)
        {
            _cheats = cheats;
            _file = NewFile(RunFile);
            cheats.Written += Add;
            Application.logMessageReceived += AddProblem;
        }

        void Add(string line)
        {
            _new.Append(line).Append('\n');
            WriteWithin(_every);
        }

        void WriteWithin(float seconds) => _writeAt = Mathf.Min(_writeAt, Time.realtimeSinceStartup + seconds);

        void AddProblem(string text, string stack, LogType type)
        {
            if (type == LogType.Log || text == _lastProblem) return; // one that comes every frame shows once
            _lastProblem = text;
            _cheats.Note("", text, type == LogType.Warning ? LogLevel.Warning : LogLevel.Error);
            if (type == LogType.Warning) return;
            _new.Append(stack);
            WriteWithin(_soon);
        }

        void Update() { if (Time.realtimeSinceStartup >= _writeAt) Write(); }
        void OnApplicationPause(bool paused) { if (paused) Write(); }

        // The file is never held open: tests and players delete the folder.
        public void Write()
        {
            _writeAt = float.MaxValue;
            if (_new.Length == 0) return;
            try
            {
                bool first = !System.IO.File.Exists(_file);
                Directory.CreateDirectory(Folder);
                System.IO.File.AppendAllText(_file, _new.ToString());
                _new.Clear();
                if (first)
                    foreach (string old in Directory.GetFiles(Folder, RunFile + "*").OrderByDescending(f => f, StringComparer.Ordinal).Skip(_keep)) System.IO.File.Delete(old);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { _new.Clear(); } // a full disk: a log must not trouble the game
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= AddProblem;
            if (_cheats == null) return;
            _cheats.Written -= Add;
            Write();
        }
    }
}
