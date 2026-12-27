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
        readonly List<(PieceType Type, PieceColor? Color, Button Button)> _pieces = new();
        readonly List<(PieceType Type, Label Left)> _goalLines = new();
        int _seed, _pair;
        bool _logged, _autoplay, _limitStopped;
        PieceColor _color;
        (PieceType Type, PieceColor? Color)? _picked; // what a click on the board places
        CheatSides _sides;
        TextField _seedField;
        VisualElement _candies, _bonuses, _others, _goals;
        LogConsole _console;

        static string BoardFile => Path.Combine(Application.persistentDataPath, "match3-board.json");
        bool Playing => _session is { IsOver: false } && !_paused && !_windows.AnyOpen;

        partial void AddCheats()
        {
            _cheats.Add(BoardCheats, "Reshuffle", () => _session?.TryReshuffle(), "reshuffle");
            _cheats.Add(BoardCheats, "Destroy everything", () => _session?.DestroyAll(), "destroy", Key.X);
            _cheats.Add(BoardCheats, "Save the board", SaveBoard, "save", Key.S);
            _cheats.Add(BoardCheats, "Load the saved board", LoadBoard, "load", Key.L);
            _cheats.Add(BoardCheats, "Place two bonuses side by side: another pair each time", PlacePair, "star", Key.B);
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
            _console = new LogConsole(_sides, _log, LogFlag.All, () => { if (_session != null) _log.Board(_session.Sim.Board); }, () => _log.Clear(_session?.Elapsed ?? 0), SaveLog);
            AddPieces();
            _sides.MoreKeys.Add(("Right click", "Copy a piece from the board"));
            _sides.MoreKeys.Add(("Esc", "Put the piece away"));
        }

        partial void RemoveCheats()
        {
            _cheats?.Remove(BoardCheats);
            _cheats?.Remove(LevelCheats);
            if (_sides == null) return;
            _console.Dispose();
            _sides.Game.Clear();
            _sides.MoreKeys.Clear();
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
            _candies = CheatSides.Section(_sides.Game, "Candies: also the colour of paint and chameleons");
            _bonuses = CheatSides.Section(_sides.Game, "Bonuses");
            _others = CheatSides.Section(_sides.Game, "Other pieces");
            for (int i = 0; i < _config.Game.Colors; i++) PieceButton(_candies, _types["gem"], (PieceColor)i);
            foreach (var type in _types.Values.Where(t => t.Id != "gem")) PieceButton(type.Effect != Effect.None ? _bonuses : _others, type, type.HasColor ? _color : null);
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

        // Paint and chameleons take the colour of the last picked candy.
        void Pick(PieceType type, PieceColor? color)
        {
            _picked = (type, color);
            _selected = null;
            if (color is not { } c || c == _color) return;
            _color = c;
            for (int i = 0; i < _pieces.Count; i++)
            {
                var (colored, _, button) = _pieces[i];
                if (button.parent == _candies || !colored.HasColor) continue;
                _pieces[i] = (colored, c, button);
                button.Q(className: "icon").style.backgroundImage = new StyleBackground(_game.Look.SpriteOf(colored, c));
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
            if (_sides == null) return;
            _console.Frame();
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
            if (_console is { HasFramedLine: false, Framed: { Count: > 0 } } && _session.Sim.Events.Any(e => e is Swapped or Fired { By: FiredBy.Tap })) _console.Frame(); // the shown move is old
        }

        partial void CheatsFrame(ref bool taken)
        {
            _console?.Refresh();
            if (_session is { IsOver: true } && !_logged)
            {
                _logged = true;
                _log.End(_session);
            }
            if (_session is { IsOver: false }) _logged = false; // it goes on after the extra time
            _board.Ghost = null;
            _board.Framed = _console?.Framed ?? Array.Empty<Cell>();
            if (_session == null) return;
            foreach (var (type, left) in _goalLines) left.text = $"{_session.GoalsLeft.First(g => g.Type == type).Left}";
            if (!Playing || _scenes.IsBusy) return;
            if (_autoplay && !_teaching && _session.TakesInput && _session.Sim.AllIdle() && Time.deltaTime > 0 && Matcher.FindMove(_session.Sim.Board) is var (a, b)) Swap(a, b);
            if (_sides == null || !_sides.IsOpen || !_sides.Fits) { _picked = null; return; }

            if (Mouse.current is not { } mouse) return;
            Cell? at = EventSystem.current.IsPointerOverGameObject() ? null : _board.CellAt(_camera.ScreenToWorldPoint(mouse.position.ReadValue()));
            if (at is { } copied && mouse.rightButton.wasPressedThisFrame) Copy(copied);
            if (_picked is not { } picked) return;
            taken = true;
            if (at is not { } cell) return;
            _board.Ghost = _session.Sim.Board.Fits(cell, picked.Type) ? (picked.Type, picked.Color, cell) : null;
            if (mouse.leftButton.wasPressedThisFrame) Place(cell);
        }

        // Puts the picked piece away.
        partial void CheatsBack(ref bool taken)
        {
            if (_session == null || _picked == null) return;
            (_picked, _pressed, taken) = (null, null, true);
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
            var color = type.HasColor ? (PieceColor?)UnityEngine.Random.Range(0, _config.Game.Colors) : null;
            int size = _session.Sim.Board.Size;
            for (int tries = 0; tries < 50; tries++)
                if (_session.Sim.Place(new Cell(UnityEngine.Random.Range(0, size), UnityEngine.Random.Range(0, size)), type, color)) return;
        }

        // Goes through every combo, in the middle of the board where it can.
        void PlacePair()
        {
            if (!Playing || !_session.TakesInput) return;
            var bonuses = _types.Values.Where(t => t.Combines && t.Effect != Effect.LineV).ToList();
            var pairs = (from i in Enumerable.Range(0, bonuses.Count) from j in Enumerable.Range(i, bonuses.Count - i) select (bonuses[i], bonuses[j])).ToList();
            var (left, right) = pairs[_pair % pairs.Count];
            var board = _session.Sim.Board;
            foreach (var at in board.Cells.OrderBy(c => Mathf.Abs(c.Row - board.Size / 2) + Mathf.Abs(c.Col + 1 - board.Size / 2)))
            {
                var beside = new Cell(at.Row, at.Col + 1);
                if (!board.InBounds(beside) || !board.CanSwap(at) || !board.CanSwap(beside) || board[at].State != PieceState.Idle || board[beside].State != PieceState.Idle) continue;
                _session.Sim.Place(at, left, null);
                _session.Sim.Place(beside, right, null);
                _log.Info($"Placed {left.Id} and {right.Id} at {GameLog.At(at)}", LogFlag.Bonuses, at, beside);
                _pair++;
                return;
            }
            _log.Warning("No two free cells side by side now");
        }

        void HintNow()
        {
            if (!Playing) return;
            if (Matcher.FindMove(_session.Sim.Board) is not var (a, b)) { _log.Warning("No possible move now"); return; }
            _log.Info(a == b ? $"Possible move: tap {GameLog.At(a)}" : $"Possible move: {GameLog.At(a)} with {GameLog.At(b)}", LogFlag.None, a, b);
            _console?.Frame(a, b);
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
                Begin(level, GameSession.Load(save, _config, _types, _levels[level]), save.Seed);
            }
            catch (Exception e) when (e is IOException or InvalidDataException or ArgumentException) { _log.Error($"The saved board cannot be loaded: {e.Message}"); }
        }

        void SaveLog()
        {
            if (_session == null) return;
            LogConsole.Save(_log, "match3", _log.Export(_session, _seed));
        }
    }
}
#endif
