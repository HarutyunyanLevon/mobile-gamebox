using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gamebox.Plain;
using UnityEngine;
using UnityEngine.UIElements;

namespace Gamebox.Cheats
{
    // A game's log on the left of a wide window: filters, lines that frame their cells when clicked, and what Unity reports as a problem.
    // Follows the newest line unless scrolled up.
    public class LogConsole : IDisposable
    {
        const int BoardLetters = 15;

        readonly CheatSides _sides;
        readonly Log _log;
        readonly ScrollView _view;
        readonly List<(LogEntry Entry, Label Line)> _lines = new();
        Label _framedLine;
        Font _evenFont; // keeps the columns of a printed board
        string _lastProblem;
        int _version;
        bool _follow;

        public IReadOnlyList<Cell> Framed { get; private set; } = Array.Empty<Cell>();
        public bool HasFramedLine => _framedLine != null;

        // Makes log the one of the open scene. printBoard writes the board, or what the scene has instead.
        public LogConsole(CheatList cheats, string owner, Log log, IEnumerable<string> flags, Action printBoard, Action save)
        {
            var sides = cheats.Sides;
            (_sides, _log) = (sides, log);
            cheats.Use(log, flags);
            cheats.Add(owner, CommonCheat.Print, CommonCheat.Print.Meaning, printBoard);
            cheats.Add(owner, CommonCheat.ClearLog, CommonCheat.ClearLog.Meaning, () => log.Clear(log.Time));
            cheats.Add(owner, CommonCheat.Log, "Save the log to a file", save, "savelog");
            var filters = CheatSides.Section(sides.Left, "Log");
            foreach (string flag in cheats.LogFlags) Filter(flag, () => log.Shows(flag), on => log.Show(flag, on));
            foreach (var level in new[] { LogLevel.Info, LogLevel.Warning, LogLevel.Error }) Filter($"{level}", () => log.Shows(level), on => log.Show(level, on));
            _view = new ScrollView();
            _view.AddToClassList("log");
            _view.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => { if (_follow) _view.scrollOffset = new Vector2(0, Mathf.Max(0, End)); });
            sides.Left.Add(_view);
            var row = CheatSides.Box(sides.Left, "row");
            foreach (var c in cheats.All.Where(c => c.Group == CommonCheat.Log)) sides.Icon(row, c.Icon, c.Name, () => cheats.Run(c), c.Key);
            Application.logMessageReceived += AddProblem;

            void Filter(string name, Func<bool> isOn, Action<bool> show)
            {
                sides.Chip(filters, name, () => show(!isOn()), isOn, $"Show or hide: {name}");
            }
        }

        float End => _view.contentContainer.layout.height - _view.contentViewport.layout.height;

        public void Dispose()
        {
            Application.logMessageReceived -= AddProblem;
            _sides.Left.Clear();
        }

        // Frames cells that no line is about, or none.
        public void Frame(params Cell[] cells) => Frame(null, cells);

        void Frame(Label line, IReadOnlyList<Cell> cells)
        {
            _framedLine?.RemoveFromClassList("on");
            line?.AddToClassList("on");
            (_framedLine, Framed) = (line, cells);
        }

        // Writes the text to a new file and logs where it is.
        public static void Save(Log log, string game, string text)
        {
            string file = Path.Combine(Application.persistentDataPath, $"{game}-{DateTime.Now:yyyyMMdd-HHmmss}.txt");
            File.WriteAllText(file, text);
            log.Info($"Log saved to {file}");
        }

        void AddProblem(string text, string stack, LogType type)
        {
            if (text == _lastProblem || type == LogType.Log) return; // one that comes every frame shows once
            _lastProblem = text;
            if (type == LogType.Warning) _log.Warning(text);
            else _log.Error(text);
        }

        // Once per frame. Adds the new lines; a filter or a clear shows all anew.
        public void Refresh()
        {
            if (_version == _log.Version) return;
            _version = _log.Version;
            _follow = _lines.Count == 0 || _view.scrollOffset.y >= End - 2;
            var visible = _log.Visible.ToList();
            int gone = visible.Count == 0 ? -1 : _lines.FindIndex(l => ReferenceEquals(l.Entry, visible[0])); // lines at the top that are not visible any more
            int kept = _lines.Count - gone;
            if (gone < 0 || kept > visible.Count || !ReferenceEquals(_lines[^1].Entry, visible[kept - 1])) (gone, kept) = (_lines.Count, 0);
            foreach (var (_, line) in _lines.Take(gone)) line.RemoveFromHierarchy();
            _lines.RemoveRange(0, gone);
            foreach (var entry in visible.Skip(kept)) AddLine(entry);
        }

        void AddLine(LogEntry entry)
        {
            var line = new Label(entry.IsBoard ? entry.Text : $"{FormattableString.Invariant($"{entry.Time:0.00}")}  {entry.Text}") { enableRichText = false };
            if (entry.IsBoard) line.style.unityFontDefinition = FontDefinition.FromFont(_evenFont ??= Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Menlo", "Courier New" }, BoardLetters));
            if (entry.Level != LogLevel.Info) line.AddToClassList(entry.Level == LogLevel.Warning ? "warning" : "error");
            if (entry.Cells.Count > 0)
            {
                line.AddToClassList("cells");
                line.RegisterCallback<ClickEvent>(_ => Frame(line == _framedLine ? null : line, line == _framedLine ? Array.Empty<Cell>() : entry.Cells));
            }
            _view.Add(line);
            _lines.Add((entry, line));
        }
    }
}
