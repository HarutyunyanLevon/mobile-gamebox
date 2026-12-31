using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Gamebox.Core
{
    // The player's progress: one JSON file with a part for each system.
    // A write goes to a new file first, and the last good file stays as a backup.
    public class SaveFile
    {
        const int Version = 2;

        // Where the games keep their files. Tests play in a folder of their own.
        public static string Folder { get => _folder ?? Application.persistentDataPath; set => _folder = value; }
        static string _folder;

        [Serializable] class Section { public string Key; public string Json; }
        [Serializable] class Content { public int Version; public List<Section> Parts = new(); }

        readonly string _path;
        readonly Dictionary<string, object> _live = new();
        Content _content;
        bool _replaced;

        public SaveFile(string path)
        {
            _path = path;
            string good = path;
            _content = Read(path) ?? Read(good = Backup);
            if (_content is { Version: not Version }) KeepOld(good, _content.Version);
            _content ??= new Content();
        }

        string Backup => _path + ".bak";
        string Old => Path.ChangeExtension(_path, ".old.json");
        public bool IsDirty { get; private set; }
        public event Action Written;
        public bool IsUrgent { get; private set; }

        // The system's own object: it changes the fields and calls Changed.
        public T Part<T>(string key) where T : class, new()
        {
            if (_live.TryGetValue(key, out var live)) return (T)live;
            var part = _content.Parts.Find(p => p.Key == key);
            var data = part == null ? new T() : JsonUtility.FromJson<T>(part.Json);
            _live[key] = data;
            return data;
        }

        public void Changed() => IsDirty = true;

        // For what a crash must not lose, such as coins: written within a second or so.
        public void ChangedUrgently() => IsDirty = IsUrgent = true;

        public void Write()
        {
            if (!IsDirty || _replaced) return;
            _content.Version = Version;
            foreach (var (key, data) in _live)
            {
                var part = _content.Parts.Find(p => p.Key == key);
                if (part == null) _content.Parts.Add(part = new Section { Key = key });
                part.Json = JsonUtility.ToJson(data);
            }
            string fresh = _path + ".new";
            File.WriteAllText(fresh, JsonUtility.ToJson(_content));
            if (File.Exists(_path)) File.Replace(fresh, _path, Backup);
            else File.Move(fresh, _path);
            IsDirty = IsUrgent = false;
            Written?.Invoke();
        }

        // Nothing is written until the next change. The systems keep their old objects, so restart the app after this.
        public void Delete()
        {
            File.Delete(_path);
            File.Delete(Backup);
            _live.Clear();
            _content = new Content();
            IsDirty = IsUrgent = false;
        }

        // For cheats: another save in place of this one, a line "key json" for each part. What it leaves out is as for a new player.
        // The systems still have their old objects, so this file writes nothing more: start the app again.
        public void Replace(string parts)
        {
            _live.Clear();
            _content = new Content();
            foreach (string line in parts.Split('\n'))
                if (line.IndexOf(' ') is > 0 and var i) _content.Parts.Add(new Section { Key = line[..i], Json = line[(i + 1)..].Trim() });
            IsDirty = true;
            Write();
            _replaced = true;
        }

        // A file of another version is set aside whole, and the player starts anew. good = the one that could be read.
        void KeepOld(string good, int version)
        {
            _content = null;
            Debug.LogWarning($"Save {_path} is of version {version}, not {Version}: it is kept as {Old}");
            try
            {
                File.Copy(good, Old, true);
                File.Delete(_path);
                File.Delete(Backup);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Debug.LogError($"Save {_path} cannot be set aside: {e.Message}"); }
        }

        static Content Read(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var content = JsonUtility.FromJson<Content>(File.ReadAllText(path));
                if (content is { Version: > 0 }) return content;
                Debug.LogError($"Save {path} has no version");
            }
            catch (Exception e) when (e is ArgumentException or IOException) { Debug.LogError($"Save {path} cannot be read: {e.Message}"); }
            return null;
        }
    }
}
