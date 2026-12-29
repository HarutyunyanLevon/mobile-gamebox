using System;
using System.IO;
using Gamebox.Core;
using Gamebox.Plain;
using UnityEngine;

namespace Gamebox.Cheats
{
    // One saved state of a game, for its Save and Load cheats.
    public class StateFile<T> where T : class
    {
        readonly string _path, _what;
        readonly Log _log;

        public StateFile(string file, string what, Log log) => (_path, _what, _log) = (Path.Combine(SaveFile.Folder, file), what, log);

        public void Save(T state)
        {
            File.WriteAllText(_path, JsonUtility.ToJson(state, true));
            _log.Info($"The {_what} is saved to {_path}");
        }

        // use may refuse the state with an InvalidDataException that says why.
        public void Load(Action<T> use)
        {
            try
            {
                if (File.Exists(_path)) use(JsonUtility.FromJson<T>(File.ReadAllText(_path)));
                else _log.Warning($"No {_what} is saved yet");
            }
            catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { _log.Error($"The saved {_what} cannot be loaded: {e.Message}"); }
        }
    }
}
