using System;
using System.Collections.Generic;
using System.Linq;

namespace Gamebox.Plain;

public enum LogLevel { Info, Warning, Error }

// Time = game seconds. Flag = what kind of thing it is about, for the filters; empty = always shown.
public record LogEntry(float Time, LogLevel Level, string Flag, string Text)
{
    public IReadOnlyList<Cell> Cells { get; init; } = []; // that it is about
    public bool IsBoard => Flag == Log.BoardFlag;
    public string Prefix => FormattableString.Invariant($"[{Time:0.00}] {Level}:");
    public string Line => Prefix + (IsBoard ? "\n" : " ") + Text;
}

// The text log of a game for the cheats. Filters hide entries, never delete them. Each game adds how its events read.
public class Log
{
    public const string BoardFlag = "Board"; // a printed board: needs letters of even width
    public const int MaxVisible = 500;

    readonly List<LogEntry> _entries = [];
    readonly HashSet<LogLevel> _hiddenLevels = [];
    readonly HashSet<string> _hiddenFlags = [];

    public int Version { get; private set; }
    public float Time { get; set; } // what the next entries carry
    public IEnumerable<LogEntry> Visible => _entries.Where(e => Shows(e.Level) && (e.Flag == "" || Shows(e.Flag))).TakeLast(MaxVisible);
    public string AsText => string.Join('\n', Lines);
    protected IEnumerable<string> Lines => _entries.Select(e => e.Line);

    public bool Shows(LogLevel level) => !_hiddenLevels.Contains(level);
    public bool Shows(string flag) => !_hiddenFlags.Contains(flag);
    public void Show(LogLevel level, bool on) { if (on ? _hiddenLevels.Remove(level) : _hiddenLevels.Add(level)) Version++; }
    public void Show(string flag, bool on) { if (on ? _hiddenFlags.Remove(flag) : _hiddenFlags.Add(flag)) Version++; }

    public void Info(string text, string flag = "", params Cell[] cells) => Add(LogLevel.Info, flag, text, cells);
    public void Warning(string text, string flag = "", params Cell[] cells) => Add(LogLevel.Warning, flag, text, cells);
    public void Error(string text, string flag = "", params Cell[] cells) => Add(LogLevel.Error, flag, text, cells);

    // A new game starts at time 0; clearing in the middle of a game keeps its time.
    public void Clear(float time = 0)
    {
        _entries.Clear();
        Time = time;
        Version++;
    }

    void Add(LogLevel level, string flag, string text, Cell[] cells)
    {
        _entries.Add(new(Time, level, flag, text) { Cells = cells });
        Version++;
    }

    // 1-based, so a person can count the cells on screen.
    public static string At(Cell c) => $"({c.Row + 1},{c.Col + 1})";
}
