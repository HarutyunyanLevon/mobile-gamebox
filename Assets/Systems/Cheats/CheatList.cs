using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Gamebox.Plain;
using UnityEngine.InputSystem;
using Debug = UnityEngine.Debug;

namespace Gamebox.Cheats
{
    // What the cheats do and what the log tells. Names, icons, keys and amounts are in the sheets; code binds an id to an action.
    // In a release build the calls that return nothing are left out, with what they carry.
    public class CheatList
    {
        // One of several that belong together, such as the levels.
        public class Choice
        {
            public string Text;
            public Action Run;
            public Func<bool> IsOn;

            public Choice(string text, Action run, Func<bool> isOn = null) => (Text, Run, IsOn) = (text, run, isOn);
        }

        public class Cheat
        {
            public string Owner, Id, Name, Group, Icon, Ask;
            public Key Key;
            public int[] Amounts;
            public bool Closes, OnlyPhone, Sets;
            // One of these three
            public Action Run;
            public Action<int> Give;
            public Func<IEnumerable<Choice>> Choices;
            public Func<bool> IsOn; // for a switch

            public string TextOf(int amount) => Sets ? $"{amount}" : $"{amount:+0;-0}";
        }

        public const string Reason = "a cheat"; // why, for the systems that log "from ..."

        // The log filters that are the same everywhere.
        public const string Windows = "Windows", Buttons = "Buttons", Wallet = "Wallet", Lives = "Lives", Boosters = "Boosters", Quests = "Quests", Story = "Story", Themes = "Themes", App = "App", Sounds = "Sounds";

        readonly CheatSheetAsset[] _sheets;
        readonly CheatSheetAsset _common;
        readonly List<CheatSheetAsset> _tabs = new();
        readonly List<Cheat> _all = new();
        readonly HashSet<(string Owner, string Id)> _named = new(); // that the owner draws itself
        readonly HashSet<string> _known = new(), _hidden = new(); // filters
        readonly HashSet<LogLevel> _hiddenLevels = new();
        string _seed = "", _search = "", _tab;
        (string Owner, string Id, string Choice, int? Amount)? _last; // not the cheat itself: it would keep a closed game alive
        string _lastName;
        int _checked, _lastNameOf = -1; // versions
        bool _running, _repeats; // a note goes to two logs

        public CheatList(params CheatSheetAsset[] sheets)
        {
            (_sheets, _common) = (sheets, Array.Find(sheets, s => s.Id == CommonCheat.Sheet));
            AppLog.Added += Write;
        }

        public IReadOnlyList<Cheat> All => _all;
        public int Version { get; private set; }
        public CheatSides Sides { get; set; } // null in a release build
        public Log Log { get; private set; } // of the open game or the hub
        public Log AppLog { get; } = new(); // the hub's: keeps the notes of the whole run
        public Action<string, string, Action> Asks { get; set; } // title, text, what yes does

        public event Action Closing; // before a cheat whose result is behind the phone's list, however it was started

        // The text of the seed field, beside the game and on the phone.
        public string Seed { get => _seed; set { if (_seed == value) return; _seed = value; SeedChanged?.Invoke(); } }
        public event Action SeedChanged;
        public event Action<string> Written; // a line of any log, once

        // The open game first, then the systems. The chosen one stays, also after a while in another scene.
        public IReadOnlyList<CheatSheetAsset> Tabs => _tabs;
        public CheatSheetAsset Tab // read every frame: no garbage
        {
            get
            {
                foreach (var tab in _tabs) if (tab.Id == _tab) return tab;
                return _tabs.Count > 0 ? _tabs[0] : null;
            }
        }

        public void Choose(string tab) { _tab = tab; Version++; }

        // In the order of its sheet, without what stands beside the log.
        public IEnumerable<Cheat> In(CheatSheetAsset tab) => _all.Where(c => c.Owner == tab.Id && !IsForLog(c)).OrderBy(c => Array.FindIndex(tab.Cheats, e => e.Id == c.Id));
        public IEnumerable<Cheat> ForLog => _all.Where(IsForLog);
        static bool IsForLog(Cheat cheat) => cheat.Id is CommonCheat.Print or CommonCheat.ClearLog or CommonCheat.SaveLog;

        // Shows the tab of a system or a game. log = what the game itself tells.
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Open(string owner, Log log = null)
        {
            if (Array.Find(_sheets, s => s.Id == owner) is { } sheet)
            {
                _tabs.Add(sheet);
                _tabs.Sort((a, b) => a.Order.CompareTo(b.Order));
                foreach (var filter in sheet.Filters)
                    if (_known.Add(filter.Id) && !filter.Shown) Show(filter.Id, false);
            }
            if (log != null) Use(log);
            Version++;
        }

        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Bind(string owner, string id, Action run, Func<bool> isOn = null) => Add(owner, id, c => (c.Run, c.IsOn) = (run, isOn));

        // One button for each amount of the sheet, and a field for any other.
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void BindAmount(string owner, string id, Action<int> give) => Add(owner, id, c => c.Give = give);

        // Asked anew whenever the tab is drawn.
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void BindChoices(string owner, string id, Func<IEnumerable<Choice>> choices) => Add(owner, id, c => c.Choices = choices);

        // For what a game draws itself in CheatSides.Game: its name in the sheet.
        public string NameOf(string owner, string id)
        {
            _named.Add((owner, id));
            return EntryOf(owner, id)?.Name ?? id;
        }

        public string NameOf(string id) => _common.Find(id).Name;
        public Key KeyOf(string id) => _common.Find(id).Key;

        // The tab shows other choices now.
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Redraw() => Version++;

        // For a scene that closes: its cheats and its log go.
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Remove(string owner)
        {
            _all.RemoveAll(c => c.Owner == owner);
            _tabs.RemoveAll(t => t.Id == owner);
            _named.RemoveWhere(n => n.Owner == owner);
            if (Log != null && Log != AppLog) Log.Added -= Write;
            (Log, Seed) = (null, "");
            Version++;
        }

        void Add(string owner, string id, Action<Cheat> fill)
        {
            if (EntryOf(owner, id) is not { } entry)
            {
                Debug.LogError($"Cheat '{id}' of {owner} is not in its sheet");
                return;
            }
            var common = _common == null ? null : _common.Find(id);
            var cheat = new Cheat
            {
                Owner = owner, Id = id, Name = entry.Name, Ask = entry.Ask, Amounts = entry.Amounts, Closes = entry.Closes || common?.Closes == true, OnlyPhone = entry.OnlyPhone, Sets = entry.Sets, Key = common?.Key ?? entry.Key,
                Group = Or(entry.Group, common?.Group), Icon = Or(entry.Icon, common?.Icon),
            };
            fill(cheat);
            if (cheat.Key != Key.None && OtherOn(cheat.Key, id) is { } other)
            {
                Debug.LogError($"Cheats '{other}' and '{cheat.Name}' are both on {cheat.Key}");
                cheat.Key = Key.None;
            }
            _all.Add(cheat);
            Version++;

            static string Or(string own, string common) => string.IsNullOrEmpty(own) ? common : own;
        }

        // A common one does not have to be in the owner's sheet too.
        CheatSheetAsset.Entry EntryOf(string owner, string id) => Array.Find(_sheets, s => s.Id == owner)?.Find(id) ?? (_common == null ? null : _common.Find(id));

        string OtherOn(Key key, string id) => _all.Find(c => c.Key == key)?.Name ?? (_common == null ? null : Array.Find(_common.Cheats, c => c.Key == key && c.Id != id)?.Name);

        // What a sheet promises and no code does. The view calls it, so nobody has to.
        public void Check()
        {
            if (_checked == Version) return;
            _checked = Version;
            foreach (var tab in _tabs)
                foreach (var entry in tab.Cheats)
                    if (!_named.Contains((tab.Id, entry.Id)) && !_all.Exists(c => c.Owner == tab.Id && c.Id == entry.Id)) Debug.LogError($"Cheat '{entry.Id}' is in the sheet of {tab.Id}, but nothing does it");
        }

        // All buttons and keys come through these, so that the last one can be repeated.
        public void Run(Cheat cheat) // one with amounts: the first of them
        {
            if (cheat.Run != null) Do(cheat, null, null, cheat.Run);
            else if (cheat.Give != null && cheat.Amounts.Length > 0) Run(cheat, cheat.Amounts[0]);
        }

        public void Run(Cheat cheat, Choice choice) => Do(cheat, choice.Text, null, choice.Run);
        public void Run(Cheat cheat, int amount) => Do(cheat, null, amount, () => cheat.Give(amount));

        void Do(Cheat cheat, string choice, int? amount, Action run)
        {
            if (cheat.Owner != CommonCheat.Sheet) (_last, _lastNameOf) = ((cheat.Owner, cheat.Id, choice, amount), -1); // else it is one of the panel
            if (!string.IsNullOrEmpty(cheat.Ask) && Asks != null) Asks($"{choice ?? cheat.Name}?", cheat.Ask, Now);
            else Now();

            void Now()
            {
                if (cheat.Closes) Closing?.Invoke();
                _running = true;
                try { run(); }
                finally { _running = false; }
            }
        }

        public string LastName // read every frame too
        {
            get
            {
                if (_lastNameOf != Version) (_lastName, _lastNameOf) = (FindLastName(), Version);
                return _lastName;
            }
        }

        string FindLastName() => _last is not { } last ? null : (LastCheat?.Name ?? last.Id) + (last.Choice != null ? $" {last.Choice}" : last.Amount is { } n ? $" {LastCheat?.TextOf(n) ?? $"{n}"}" : "");

        // Also in another game, where the same key may have another name. Null = the open scene has none like it.
        Cheat LastCheat => _last is { } last ? _all.Find(c => c.Id == last.Id && (c.Owner == last.Owner || (_common != null && _common.Find(c.Id) != null))) : null;

        public void RunLast()
        {
            if (_last is not { } last) { (Log ?? AppLog).Warning("No cheat to repeat yet"); return; }
            var cheat = LastCheat;
            var choice = last.Choice == null ? null : cheat?.Choices?.Invoke().FirstOrDefault(c => c.Text == last.Choice);
            if (cheat == null || (last.Choice != null && choice == null)) (Log ?? AppLog).Warning($"'{LastName}' is not here");
            else if (choice != null) Run(cheat, choice);
            else if (last.Amount is { } amount) Run(cheat, amount);
            else Run(cheat);
        }

        // Of the scene that opens. The hub takes AppLog.
        void Use(Log log)
        {
            Log = log;
            if (log == AppLog) return;
            log.Added += Write;
            log.Search = _search;
            foreach (string flag in _hidden) log.Show(flag, false);
            foreach (var level in _hiddenLevels) log.Show(level, false);
        }

        void Write(LogEntry entry)
        {
            if (!_repeats) Written?.Invoke($"{FormattableString.Invariant($"[{UnityEngine.Time.realtimeSinceStartup:0.00}]")} {(entry.Level == LogLevel.Info ? "" : $"{entry.Level} ")}{entry.Flag}: {entry.Text}");
        }

        // What the shared systems tell, in every log.
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public void Note(string flag, string text, LogLevel level = LogLevel.Info)
        {
            if (_running && !text.EndsWith(Reason, StringComparison.Ordinal)) text += " (cheat)";
            AppLog.Time = UnityEngine.Time.realtimeSinceStartup;
            AppLog.Add(level, flag, text);
            if (Log == null || Log == AppLog) return;
            _repeats = true;
            Log.Add(level, flag, text);
            _repeats = false;
        }

        // The filters of the systems, and those of the open game. Several systems may share one.
        public IEnumerable<CheatSheetAsset.Filter> Filters => FiltersOf(t => t.Order > 0);
        public IEnumerable<CheatSheetAsset.Filter> OwnFilters => FiltersOf(t => t.Order == 0);
        IEnumerable<CheatSheetAsset.Filter> FiltersOf(Func<CheatSheetAsset, bool> where) => _tabs.Where(where).SelectMany(t => t.Filters).GroupBy(f => f.Id).Select(g => g.First());

        public bool Shows(string flag) => !_hidden.Contains(flag);
        public bool Shows(LogLevel level) => !_hiddenLevels.Contains(level);

        public void Show(string flag, bool on)
        {
            if (on) _hidden.Remove(flag);
            else _hidden.Add(flag);
            AppLog.Show(flag, on);
            Log?.Show(flag, on);
        }

        public void Show(LogLevel level, bool on)
        {
            if (on) _hiddenLevels.Remove(level);
            else _hiddenLevels.Add(level);
            AppLog.Show(level, on);
            Log?.Show(level, on);
        }

        public void ShowAll(bool on)
        {
            foreach (var filter in Filters.Concat(OwnFilters)) Show(filter.Id, on);
        }

        public string Search
        {
            get => _search;
            set
            {
                AppLog.Search = _search = value;
                if (Log != null) Log.Search = value;
            }
        }
    }
}
