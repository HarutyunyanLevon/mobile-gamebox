using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Gamebox.Plain;
using UnityEngine.InputSystem;
using Debug = UnityEngine.Debug;

namespace Gamebox.Cheats
{
    // Every module adds its cheats here. In a release build the calls to Add, Remove and Note are left out, with what they carry.
    public class CheatList
    {
        public class Cheat
        {
            public string Owner, Group, Name, Icon; // no icon = only in the phone's list
            public Action Run;
            public Key Key;
            public Func<bool> IsOn; // for a switch
            public CommonCheat Common; // null = only this owner has it
            public bool IsChip; // its name on a small button, such as a level or a kind
        }

        public const string Wallet = "Wallet", Quests = "Quests", Windows = "Windows"; // log filters that all games have
        public static readonly string[] NoteFlags = { Wallet, Quests, Windows };

        readonly List<Cheat> _all = new();
        string _seed = "";
        (CommonCheat Common, string Group, string Name)? _last; // not the cheat itself: it would keep a closed game alive
        bool _running;

        // The common groups in their order, then the owner's other ones, then the shared systems.
        public IEnumerable<IGrouping<string, Cheat>> Groups => _all.OrderBy(c => c.Common?.Order ?? int.MaxValue).GroupBy(c => c.Group).OrderBy(Place);
        public IReadOnlyList<Cheat> All => _all;
        public int Version { get; private set; }
        public CheatSides Sides { get; set; } // null in a release build
        public Log Log { get; private set; } // of the open game or the hub
        public Log AppLog { get; } = new(); // the hub's: keeps the notes of the whole run
        public IReadOnlyList<string> LogFlags { get; private set; } = NoteFlags; // that Log is filtered by
        public string LastName => _last?.Name;

        // The one that Z repeats: also in another game, where the same key may have another name. Null = the open scene has none like it.
        public Cheat Last => _last is var (common, group, name) ? _all.Find(c => common != null ? c.Common == common : (c.Group, c.Name) == (group, name)) : null;

        // The text of the seed field, beside the game and on the phone.
        public string Seed { get => _seed; set { if (_seed == value) return; _seed = value; SeedChanged?.Invoke(); } }
        public event Action SeedChanged;

        // A cheat that means the same in every game.
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Add(string owner, CommonCheat common, string name, Action run, Func<bool> isOn = null) =>
            Add(new Cheat { Owner = owner, Group = common.Group, Name = name, Run = run, Icon = common.Icon, Key = common.Key, IsOn = isOn, Common = common });

        // One that only this owner has. Its key must be free in all games.
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Add(string owner, string group, string name, Action run, string icon = null, Key key = Key.None, Func<bool> isOn = null)
        {
            if (CommonCheat.MeaningOf(key) is { } meaning)
            {
                Debug.LogError($"Cheat '{name}' of {owner} cannot have {key}: it means '{meaning}' everywhere");
                key = Key.None;
            }
            Add(new Cheat { Owner = owner, Group = group, Name = name, Run = run, Icon = icon, Key = key, IsOn = isOn });
        }

        // One of several that belong together, such as the levels.
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void AddChip(string owner, string group, string text, Action run, Func<bool> isOn = null) =>
            Add(new Cheat { Owner = owner, Group = group, Name = text, Run = run, IsOn = isOn, IsChip = true });

        void Add(Cheat cheat)
        {
            if (cheat.Key != Key.None && _all.Find(c => c.Key == cheat.Key) is { } other)
            {
                Debug.LogError($"Cheats '{other.Name}' and '{cheat.Name}' are both on {cheat.Key}");
                cheat.Key = Key.None;
            }
            _all.Add(cheat);
            Version++;
        }

        // For a scene that closes: its cheats and its log go.
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Remove(string owner)
        {
            _all.RemoveAll(c => c.Owner == owner);
            (Log, LogFlags, Seed) = (null, NoteFlags, "");
            Version++;
        }

        // Of the scene that opens. The hub takes AppLog.
        public void Use(Log log, IEnumerable<string> flags = null) => (Log, LogFlags) = (log, flags == null ? NoteFlags : flags.Concat(NoteFlags).ToArray());

        // What the shared systems tell, in every log.
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Note(string flag, string text)
        {
            if (_running) text += " (cheat)";
            AppLog.Time = UnityEngine.Time.realtimeSinceStartup;
            AppLog.Info(text, flag);
            if (Log != null && Log != AppLog) Log.Info(text, flag);
        }

        // All buttons and keys come through here, so that the last one can be repeated.
        public void Run(Cheat cheat)
        {
            _last = (cheat.Common, cheat.Group, cheat.Name);
            _running = true;
            try { cheat.Run(); }
            finally { _running = false; }
        }

        public void RunLast()
        {
            if (Last is { } cheat) Run(cheat);
            else (Log ?? AppLog).Warning(_last == null ? "No cheat to repeat yet" : $"'{LastName}' is not here");
        }

        static int Place(IGrouping<string, Cheat> group)
        {
            if (group.All(c => c.Owner == Shared)) return int.MaxValue;
            return CommonCheat.All.FirstOrDefault(c => c.Group == group.Key)?.Order ?? int.MaxValue - 1;
        }

        public const string Shared = "Shared"; // the owner of what the app and its systems add
    }
}
