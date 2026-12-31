using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gamebox.Plain;
using UnityEngine;
using UnityEngine.UIElements;

namespace Gamebox.Cheats
{
    // The log of the open scene on the left of a wide window: filters, a search, and lines that frame their cells when clicked.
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
        int _version;
        bool _follow;

        public IReadOnlyList<Cell> Framed { get; private set; } = Array.Empty<Cell>();
        public bool HasFramedLine => _framedLine != null;

        // For the log that the owner has opened. printBoard writes the board, or what the scene has instead. export = the text of a file, null = there is none now.
        public LogConsole(CheatList cheats, string owner, Action printBoard, Func<string> export)
        {
            var sides = cheats.Sides;
            var log = cheats.Log;
            (_sides, _log) = (sides, log);
            cheats.Bind(owner, CommonCheat.Print, printBoard);
            cheats.Bind(owner, CommonCheat.ClearLog, () => log.Clear(log.Time));
            cheats.Bind(owner, CommonCheat.SaveLog, () => { if (export() is { } text) Save(log, owner, text); });
            Filters(cheats.Filters);
            var last = Filters(cheats.OwnFilters);
            sides.Chip(last, cheats.NameOf(CommonCheat.All), () => cheats.ShowAll(true)).name = CommonCheat.All;
            sides.Chip(last, cheats.NameOf(CommonCheat.None), () => cheats.ShowAll(false)).name = CommonCheat.None;
            var row = CheatSides.Box(sides.Left, "row");
            foreach (var level in new[] { LogLevel.Info, LogLevel.Warning, LogLevel.Error }) sides.Chip(row, $"{level}", () => cheats.Show(level, !cheats.Shows(level)), () => cheats.Shows(level));
            var search = new TextField { value = cheats.Search };
            search.textEdition.placeholder = cheats.NameOf(CommonCheat.Search);
            search.AddToClassList("seed");
            search.RegisterValueChangedCallback(e => cheats.Search = e.newValue);
            row.Add(search);
            _view = new ScrollView();
            _view.AddToClassList("log");
            _view.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => { if (_follow) _view.scrollOffset = new Vector2(0, Mathf.Max(0, End)); });
            sides.Left.Add(_view);
            var buttons = CheatSides.Box(sides.Left, "row");
            foreach (var c in cheats.ForLog) sides.Icon(buttons, c.Icon, c.Name, () => cheats.Run(c), c.Key);

            VisualElement Filters(IEnumerable<CheatSheetAsset.Filter> filters)
            {
                var chips = CheatSides.Box(sides.Left, "row");
                foreach (var f in filters) sides.Chip(chips, f.Title, () => cheats.Show(f.Id, !cheats.Shows(f.Id)), () => cheats.Shows(f.Id));
                return chips;
            }
        }

        float End => _view.contentContainer.layout.height - _view.contentViewport.layout.height;

        public void Dispose() => _sides.Left.Clear();

        // Frames cells that no line is about, or none.
        public void Frame(params Cell[] cells) => Frame(null, cells);

        void Frame(Label line, IReadOnlyList<Cell> cells)
        {
            _framedLine?.RemoveFromClassList("on");
            line?.AddToClassList("on");
            (_framedLine, Framed) = (line, cells);
        }

        // Writes the text to a new file and logs where it is.
        static void Save(Log log, string owner, string text)
        {
            string file = LogWriter.NewFile($"{owner}-");
            Directory.CreateDirectory(LogWriter.Folder);
            File.WriteAllText(file, text);
            log.Info($"Log saved to {file}");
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
