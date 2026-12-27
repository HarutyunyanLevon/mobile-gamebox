#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Gamebox.Cheats;
using Gamebox.Match3.Rules;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Gamebox.Match3
{
    // The match-3 cheats: the board's log on the left of a wide window, the seed, pieces to place and goals on the right.
    public partial class Match3Game
    {
        const string LevelCheats = "Level", BoardCheats = "Board";
        const int MoreTime = 60, MoreMoves = 60;

        readonly GameLog _log = new();
        readonly List<(LogEntry Entry, Label Line)> _lines = new();
        readonly List<(PieceType Type, PieceColor? Color, Button Button)> _pieces = new();
        readonly List<(PieceType Type, Label Left)> _goalLines = new();
        int _seed, _logVersion;
        bool _logged, _followLog, _autoplay, _limitStopped;
        PieceColor _color;
        (PieceType Type, PieceColor? Color)? _picked; // what a click on the board places
        Label _framedLine;
        string _lastProblem;
        Font _evenFont; // keeps the columns of a printed board
        CheatSides _sides;
        TextField _seedField;
        VisualElement _candies, _bonuses, _others, _goals;
        ScrollView _logView;

        static string BoardFile => Path.Combine(Application.persistentDataPath, "match3-board.json");
        bool Playing => _session is { IsOver: false } && !_paused && !_windows.AnyOpen;

        partial void AddCheats()
        {
            _cheats.Add(BoardCheats, "Reshuffle", () => _session?.Reshuffle(), "reshuffle");
            _cheats.Add(BoardCheats, "Destroy everything", () => _session?.DestroyAll(), "destroy", Key.X);
            _cheats.Add(BoardCheats, "Save the board", SaveBoard, "save", Key.S);
            _cheats.Add(BoardCheats, "Load the saved board", LoadBoard, "load", Key.L);
            foreach (var type in _types.Values) _cheats.Add(BoardCheats, $"Place {type.Id}", () => PlaceSomewhere(type));

            _cheats.Add(LevelCheats, "Win", () => { if (Playing) _session.ForceEnd(Result.Won); }, "win", Key.W);
            _cheats.Add(LevelCheats, "Lose", () => { if (Playing) _session.ForceEnd(Result.Lost); }, "lose", Key.E);
            _cheats.Add(LevelCheats, $"+{MoreTime} seconds and +{MoreMoves} moves", () => _session?.Extend(MoreTime, MoreMoves), "more");
            _cheats.Add(LevelCheats, "Play by moves instead of time", () => { if (_session != null) _session.Limit = _session.Limit == Limit.Time ? Limit.Moves : Limit.Time; }, "limit", Key.None, () => _session?.Limit == Limit.Moves);
            _cheats.Add(LevelCheats, "Time and moves do not run out", () => { _limitStopped = !_limitStopped; if (_session != null) _session.LimitStopped = _limitStopped; }, "nolimit", Key.T, () => _limitStopped);
            _cheats.Add(LevelCheats, "Show a possible move", HintNow, "hint", Key.H);
            _cheats.Add(LevelCheats, "Autoplay", () => _autoplay = !_autoplay, "auto", Key.A, () => _autoplay);

            _sides = _cheats.Sides;
            if (_sides == null) return;
            Application.logMessageReceived += LogProblem;
            AddLog();
            AddPieces();
            _sides.MoreKeys.Add(("Right click", "Copy a piece from the board"));
            _sides.MoreKeys.Add(("Esc", "Put the piece away"));
        }

        partial void RemoveCheats()
        {
            _cheats?.Remove(BoardCheats);
            _cheats?.Remove(LevelCheats);
            Application.logMessageReceived -= LogProblem;
            if (_sides == null) return;
            _sides.Left.Clear();
            _sides.Game.Clear();
            _sides.MoreKeys.Clear();
        }

        void AddLog()
        {
            var filters = CheatSides.Section(_sides.Left, "Log");
            foreach (var flag in new[] { LogFlag.Swaps, LogFlag.Matches, LogFlag.Bonuses, LogFlag.Board }) Filter($"{flag}", () => _log.Flags.Contains(flag), on => _log.Show(flag, on));
            foreach (var level in new[] { LogLevel.Info, LogLevel.Warning, LogLevel.Error }) Filter($"{level}", () => _log.Levels.Contains(level), on => _log.Show(level, on));
            _logView = new ScrollView();
            _logView.AddToClassList("log");
            _logView.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => { if (_followLog) _logView.scrollOffset = new Vector2(0, Mathf.Max(0, _logView.contentContainer.layout.height - _logView.contentViewport.layout.height)); });
            _sides.Left.Add(_logView);
            var row = CheatSides.Box(_sides.Left, "row");
            _sides.Icon(row, "board", "Print the board", () => { if (_session != null) _log.Board(_session.Sim.Board); }, Key.P);
            _sides.Icon(row, "clear", "Clear the log", () => _log.Clear(_session?.Elapsed ?? 0), Key.C);
            _sides.Icon(row, "savelog", "Save the log to a file", SaveLog);

            void Filter(string name, Func<bool> isOn, Action<bool> show)
            {
                var chip = _sides.Add(filters, $"Show or hide: {name}", () => show(!isOn()), Key.None, isOn);
                chip.text = name;
                chip.AddToClassList("chip");
            }
        }

        void AddPieces()
        {
            var seed = CheatSides.Section(_sides.Game, "Seed");
            _seedField = new TextField { isDelayed = true };
            _seedField.AddToClassList("seed");
            seed.Add(_seedField);
            _sides.Icon(seed, "generate", "New board from a new seed", () => { if (Playing) StartLevel(_level); }, Key.G);
            _sides.Icon(seed, "restart", "Restart with the seed in the field", Restart, Key.R);

            _goals = CheatSides.Section(_sides.Game, "Goals: click one to finish it");
            _candies = CheatSides.Section(_sides.Game, "Candies: also the colour of the bonuses");
            _bonuses = CheatSides.Section(_sides.Game, "Bonuses");
            _others = CheatSides.Section(_sides.Game, "Other pieces");
            for (int i = 0; i < _game.Config.Config.Colors; i++) PieceButton(_candies, _types["gem"], (PieceColor)i);
            foreach (var type in _types.Values.Where(t => t.HasColor && t.Id != "gem")) PieceButton(_bonuses, type, _color);
            foreach (var type in _types.Values.Where(t => !t.HasColor)) PieceButton(_others, type, null);
        }

        void PieceButton(VisualElement row, PieceType type, PieceColor? color)
        {
            int index = _pieces.Count;
            string name = row == _candies ? $"{color} candy" : type.Id;
            var button = _sides.Add(row, name, () => Pick(_pieces[index].Type, _pieces[index].Color), Key.None, () => _picked is { } p && p.Type == type && (row != _candies || p.Color == color));
            button.name = name;
            button.AddToClassList("piece");
            CheatSides.Box(button, "icon").style.backgroundImage = new StyleBackground(_game.Look.SpriteOf(type, color));
            _pieces.Add((type, color, button));
        }

        // Bonuses take the colour of the last picked candy.
        void Pick(PieceType type, PieceColor? color)
        {
            _picked = (type, color);
            _selected = null;
            if (color is not { } c || c == _color) return;
            _color = c;
            for (int i = 0; i < _pieces.Count; i++)
            {
                var (bonus, _, button) = _pieces[i];
                if (button.parent != _bonuses) continue;
                _pieces[i] = (bonus, c, button);
                button.Q(className: "icon").style.backgroundImage = new StyleBackground(_game.Look.SpriteOf(bonus, c));
            }
        }

        void Restart()
        {
            if (!Playing) return;
            if (int.TryParse(_seedField.value, out int seed)) StartLevel(_level, seed);
            else _log.Warning($"Bad seed '{_seedField.value}': it is a whole number up to {int.MaxValue}");
        }

        partial void CheatsStarted(int seed)
        {
            _seed = seed;
            _session.LimitStopped = _limitStopped;
            _logged = false;
            _log.Clear(_session.Elapsed);
            _log.Info($"{_session.Level.Name}, seed {seed}");
            _log.Board(_session.Sim.Board);
            Frame(null, Array.Empty<Cell>());
            if (_sides == null) return;
            _seedField.SetValueWithoutNotify($"{seed}");
            ShowGoals();
        }

        void ShowGoals()
        {
            _goals.Clear();
            _goalLines.Clear();
            foreach (var (type, _) in _session.GoalsLeft)
            {
                var goal = CheatSides.Box(_goals, "goal");
                var icon = _sides.Add(goal, $"Finish: {type.Id}", () => _session?.SetGoal(type, 0));
                icon.name = $"goal {type.Id}";
                icon.AddToClassList("piece");
                CheatSides.Box(icon, "icon").style.backgroundImage = new StyleBackground(_game.Look.SpriteOf(type, type.HasColor ? default(PieceColor) : null));
                _sides.Icon(goal, "minus", "One less", () => Change(-1)).AddToClassList("small");
                var left = new Label();
                goal.Add(left);
                _sides.Icon(goal, "plus", "One more", () => Change(1)).AddToClassList("small");
                _goalLines.Add((type, left));

                void Change(int by) => _session?.SetGoal(type, _session.GoalsLeft.First(g => g.Type == type).Left + by);
            }
            _goals.parent[_goals.parent.IndexOf(_goals) - 1].style.display = _goalLines.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        partial void CheatsTicked()
        {
            _log.Read(_session);
            if (_framedLine == null && _board.Framed.Count > 0 && _session.Sim.Events.Any(e => e is Swapped)) Frame(null, Array.Empty<Cell>()); // the shown move is old
        }

        partial void CheatsFrame(ref bool taken)
        {
            ShowLog();
            if (_session is { IsOver: true } && !_logged)
            {
                _logged = true;
                _log.End(_session);
            }
            if (_session is { IsOver: false }) _logged = false; // it goes on after the extra time
            _board.Ghost = null;
            if (_session == null) return;
            foreach (var (type, left) in _goalLines) left.text = $"{_session.GoalsLeft.First(g => g.Type == type).Left}";
            if (!Playing || _scenes.IsBusy) return;
            if (_autoplay && !_teaching && _session.TakesInput && _session.Sim.AllIdle() && Time.deltaTime > 0 && Matcher.FindMove(_session.Sim.Board) is var (a, b)) Swap(a, b);
            if (_sides == null || !_sides.IsOpen || !_sides.Fits) { _picked = null; return; }

            if (Keyboard.current is { escapeKey: { wasPressedThisFrame: true } }) (_picked, _pressed) = (null, null);
            if (Mouse.current is not { } mouse) return;
            Cell? at = EventSystem.current.IsPointerOverGameObject() ? null : _board.CellAt(_camera.ScreenToWorldPoint(mouse.position.ReadValue()));
            if (at is { } copied && mouse.rightButton.wasPressedThisFrame) Copy(copied);
            if (_picked is not { } picked) return;
            taken = true;
            if (at is not { } cell) return;
            _board.Ghost = _session.Sim.Board.Fits(cell, picked.Type) ? (picked.Type, picked.Color, cell) : null;
            if (mouse.leftButton.wasPressedThisFrame) Place(cell);
        }

        void Copy(Cell cell)
        {
            if (_session.Sim.Board.Top(cell) is { } piece) Pick(piece.Type, piece.Color);
        }

        void Place(Cell cell)
        {
            if (_picked is not var (type, color)) return;
            if (_session.TakesInput && _session.Sim.Place(cell, type, color)) _log.Info($"Placed {color} {type.Id} at {GameLog.At(cell)}", LogFlag.Bonuses, cell);
            else _log.Warning($"{type.Id} cannot be placed at {GameLog.At(cell)} now", LogFlag.None, cell);
        }

        // For the phone's list: where it fits, on a resting piece.
        void PlaceSomewhere(PieceType type)
        {
            if (!Playing) return;
            var color = type.HasColor ? (PieceColor?)UnityEngine.Random.Range(0, _game.Config.Config.Colors) : null;
            int size = _session.Sim.Board.Size;
            for (int tries = 0; tries < 50; tries++)
                if (_session.Sim.Place(new Cell(UnityEngine.Random.Range(0, size), UnityEngine.Random.Range(0, size)), type, color)) return;
        }

        void HintNow()
        {
            if (!Playing) return;
            if (Matcher.FindMove(_session.Sim.Board) is not var (a, b)) { _log.Warning("No possible move now"); return; }
            _log.Info($"Possible move: {GameLog.At(a)} with {GameLog.At(b)}", LogFlag.None, a, b);
            Frame(null, new[] { a, b });
        }

        void SaveBoard()
        {
            if (_session is not { IsOver: false }) return;
            File.WriteAllText(BoardFile, JsonUtility.ToJson(_session.Save(_seed), true));
            _log.Info($"Board saved to {BoardFile}");
        }

        void LoadBoard()
        {
            if (!Playing) return;
            try
            {
                if (!File.Exists(BoardFile)) { _log.Warning("No board is saved yet"); return; }
                var save = JsonUtility.FromJson<BoardSave>(File.ReadAllText(BoardFile));
                int level = Array.FindIndex(_levels, l => l.Name == save.Level);
                if (level < 0) { _log.Warning($"The saved level '{save.Level}' is gone"); return; }
                Begin(level, GameSession.Load(save, _game.Config.Config, _types, _levels[level]), save.Seed);
            }
            catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { _log.Error($"The saved board cannot be loaded: {e.Message}"); }
        }

        void SaveLog()
        {
            if (_session == null) return;
            string file = Path.Combine(Application.persistentDataPath, $"match3-{DateTime.Now:yyyyMMdd-HHmmss}-{_seed}.txt");
            File.WriteAllText(file, _log.Export(_session, _seed));
            _log.Info($"Log saved to {file}");
        }

        void LogProblem(string text, string stack, LogType type)
        {
            if (text == _lastProblem || type == LogType.Log) return; // one that comes every frame shows once
            _lastProblem = text;
            if (type == LogType.Warning) _log.Warning(text);
            else _log.Error(text);
        }

        // Adds the new lines; a filter or a clear shows all anew. Follows the newest line unless scrolled up.
        void ShowLog()
        {
            if (_logView == null || _logVersion == _log.Version) return;
            _logVersion = _log.Version;
            _followLog = _lines.Count == 0 || _logView.scrollOffset.y >= _logView.contentContainer.layout.height - _logView.contentViewport.layout.height - 2;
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
            var line = new Label(entry.Flag == LogFlag.Board ? entry.Text : $"{FormattableString.Invariant($"{entry.Time:0.00}")}  {entry.Text}") { enableRichText = false };
            if (entry.Flag == LogFlag.Board) line.style.unityFontDefinition = FontDefinition.FromFont(_evenFont ??= Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Menlo", "Courier New" }, 15));
            if (entry.Level != LogLevel.Info) line.AddToClassList(entry.Level == LogLevel.Warning ? "warning" : "error");
            if (entry.Cells.Count > 0)
            {
                line.AddToClassList("cells");
                line.RegisterCallback<ClickEvent>(_ => Frame(line == _framedLine ? null : line, line == _framedLine ? Array.Empty<Cell>() : entry.Cells));
            }
            _logView.Add(line);
            _lines.Add((entry, line));
        }

        // Frames the cells of a clicked log line until it is clicked again.
        void Frame(Label line, IReadOnlyList<Cell> cells)
        {
            _framedLine?.RemoveFromClassList("on");
            line?.AddToClassList("on");
            (_framedLine, _board.Framed) = (line, cells);
        }
    }
}
#endif
