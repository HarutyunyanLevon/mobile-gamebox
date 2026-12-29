#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Gamebox.Core;
using Gamebox.Cheats;
using Gamebox.Match3.Rules;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using Background = Gamebox.Core.Background;

namespace Gamebox.Match3
{
    // The match-3 cheats: the board's log on the left of a wide window, pieces to place and goals on the right.
    public partial class Match3Game
    {
        const string Owner = "Match-3";
        const int MoreTime = 60, MoreMoves = 60;

        readonly GameLog _log = new();
        readonly List<(PieceType Type, PieceColor? Color, Button Button)> _pieces = new();
        readonly List<(PieceType Type, Label Left)> _goalLines = new();
        int _seed, _pair;
        bool _logged, _autoplay, _limitStopped;
        PieceColor _color;
        (PieceType Type, PieceColor? Color)? _picked; // what a click on the board places
        CheatSides _sides;
        VisualElement _candies, _bonuses, _others, _goals;
        LogConsole _console;
        StateFile<BoardSave> _file;

        bool Playing => _session is { IsOver: false } && !_paused && !_windows.AnyOpen && !_scenes.IsBusy;

        partial void AddCheats()
        {
            _file = new StateFile<BoardSave>("match3-board.json", "board", _log);
            InLevel(CommonCheat.NewSeed, "New board from a new seed", () => StartLevel(_level));
            InLevel(CommonCheat.Restart, "New board with the seed in the field", StartWithSeed);
            InLevel(CommonCheat.Win, "Win", () => _session.ForceEnd(Result.Won));
            InLevel(CommonCheat.Lose, "Lose", () => _session.ForceEnd(Result.Lost));
            _cheats.Add(Owner, CommonCheat.Next, "Next level", NextLevel);
            InLevel(CommonCheat.Hint, "Show a possible move", HintNow);
            _cheats.Add(Owner, CommonCheat.Autoplay, "Autoplay", () => _autoplay = !_autoplay, () => _autoplay);
            InLevel(CommonCheat.More, $"+{MoreTime} seconds and +{MoreMoves} moves", () => _session.Extend(MoreTime, MoreMoves));
            _cheats.Add(Owner, CommonCheat.Endless, "Time and moves do not run out", () => { _limitStopped = !_limitStopped; if (_session != null) _session.LimitStopped = _limitStopped; }, () => _limitStopped);
            _cheats.Add(Owner, CommonCheat.Runs, "Play by moves instead of time", () => { if (Playing) _session.Limit = _session.Limit == Limit.Time ? Limit.Moves : Limit.Time; }, "limit", isOn: () => _session?.Limit == Limit.Moves);
            InLevel(CommonCheat.Clear, "Destroy everything", () => _session.DestroyAll());
            InLevel(CommonCheat.Shuffle, "Reshuffle", () => _session.TryReshuffle());
            InLevel(CommonCheat.Bonus, "Place two bonuses side by side: another pair each time", PlacePair);
            InLevel(CommonCheat.Save, "Save the board", () => _file.Save(_session.Save(_seed)));
            _cheats.Add(Owner, CommonCheat.Load, "Load the saved board, also of another level", () => _file.Load(LoadBoard));
            for (int i = 0; i < _levels.Length; i++)
            {
                int level = i;
                _cheats.AddChip(Owner, "Go to level", $"{level + 1}", () => Change(() => StartLevel(level)), () => _session != null && _level == level);
            }
            foreach (var type in _types.Values) _cheats.Add(Owner, "Place", type.Id, () => PlaceSomewhere(type)); // the sides have the pieces themselves

            _sides = _cheats.Sides;
            if (_sides == null) return;
            _console = new LogConsole(_cheats, Owner, _log, LogFlag.All, () => { if (_session != null) _log.Board(_session.Sim.Board); }, () => { if (_session != null) LogConsole.Save(_log, "match3", _log.Export(_session, _seed)); });
            AddPieces();
            _sides.MoreKeys.Add(("Right click", "Copy a piece from the board"));
            _sides.MoreKeys.Add(("Esc", "Put the piece away"));

            void InLevel(CommonCheat common, string name, Action run) => _cheats.Add(Owner, common, name, () => { if (Playing) run(); });
        }

        partial void RemoveCheats()
        {
            _cheats?.Remove(Owner);
            if (_sides == null) return;
            _console.Dispose();
            _sides.Game.Clear();
            _sides.MoreKeys.Clear();
        }

        void AddPieces()
        {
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

        void StartWithSeed()
        {
            if (int.TryParse(_cheats.Seed, out int seed)) StartLevel(_level, seed);
            else _log.Warning($"Bad seed '{_cheats.Seed}': it is a whole number up to {int.MaxValue}");
        }

        // From the list of levels: the first one that is not won.
        void NextLevel()
        {
            int next = _session != null ? _level + 1 : Array.FindIndex(_game.Levels, l => !_progress.IsWon(l));
            if (next >= 0 && next < _levels.Length) Change(() => StartLevel(next));
            else _log.Warning("There is no next level");
        }

        // Another board in place of the running one, whose PlayToTheEnd goes on with it, or from the list of levels, where none runs.
        void Change(Action begin)
        {
            if (Playing) begin();
            else if (_session == null && _levelsView.activeSelf && !_windows.AnyOpen && !_scenes.IsBusy) Background.Run(PlayFromList(begin));
            else _log.Warning("Not now: close the window first");
        }

        async Task PlayFromList(Action begin)
        {
            begin();
            bool? next = await PlayToTheEnd();
            if (this == null) return;
            if (next != null) await Open(next == true ? _level + 1 : _level);
            else if (_toHub) await _scenes.OpenHub();
            else ShowLevels();
        }

        partial void CheatsStarted(int seed)
        {
            _seed = seed;
            _session.LimitStopped = _limitStopped;
            _logged = false;
            _log.Clear(_session.Elapsed);
            _log.Info($"{_session.Level.Name}, seed {seed}");
            _log.Board(_session.Sim.Board);
            _cheats.Seed = $"{seed}";
            if (_sides == null) return;
            _console.Frame();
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
            if (_sides != null) _sides.KeepBetween((RectTransform)_levelsView.transform);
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
            if (!Playing) return;
            if (_autoplay && _session.TakesInput && _session.Sim.AllIdle() && Time.deltaTime > 0 && Matcher.FindMove(_session.Sim.Board) is var (a, b)) Swap(a, b);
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

        void LoadBoard(BoardSave save)
        {
            int level = Array.FindIndex(_levels, l => l.Name == save.Level);
            if (level < 0) throw new InvalidDataException($"its level '{save.Level}' is gone");
            var session = GameSession.Load(save, _config, _types, _levels[level]);
            Change(() => Begin(level, session, save.Seed));
        }
    }
}
#endif
