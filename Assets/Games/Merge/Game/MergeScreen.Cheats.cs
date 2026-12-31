#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using Gamebox.Cheats;
using Gamebox.Merge.Rules;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Gamebox.Merge
{
    // The flower shop's cheats: its log on the left of a wide window, orders and items to place on the right.
    public partial class MergeScreen
    {
        const string Owner = SaveId; // of the sheet
        const string NoPause = "nopause", ClearItems = "clearitems", Orders = "orders", FinishOrder = "finishorder", OtherOrder = "otherorder", Generators = "generators";
        const float RobotPause = 0.25f; // seconds of game time between two steps

        MergeLog _log;
        LogConsole _console;
        CheatSides _sides;
        StateFile<MergeState> _saved;
        VisualElement _orderRows;
        Robot _robot;
        bool _autoplay;
        float _robotWaits;
        (string Kind, int Level)? _picked; // what a click on the board places

        partial void AddCheats()
        {
            _log = new MergeLog(_asset.Config.Config);
            _saved = new StateFile<MergeState>("merge-board.json", "board", _log);
            _cheats.Open(Owner, _log);
            _cheats.Bind(Owner, CommonCheat.NewSeed, () => Restart((uint)UnityEngine.Random.Range(1, int.MaxValue)));
            _cheats.Bind(Owner, CommonCheat.Restart, RestartWithSeed);
            _cheats.Bind(Owner, CommonCheat.Win, () => { for (int i = 0; i < _game.Orders.Count; i++) _game.FinishOrder(i); });
            _cheats.Bind(Owner, CommonCheat.Next, RepairNext);
            _cheats.Bind(Owner, CommonCheat.Hint, HintNow);
            _cheats.Bind(Owner, CommonCheat.Autoplay, () => _autoplay = !_autoplay, () => _autoplay);
            _cheats.BindAmount(Owner, CommonCheat.More, n => _game.Energy.Set(Math.Max(0, _game.Energy.Count + n), "a cheat"));
            _cheats.Bind(Owner, CommonCheat.Endless, () => _game.EndlessEnergy = !_game.EndlessEnergy, () => _game.EndlessEnergy);
            _cheats.Bind(Owner, CommonCheat.NoWaiting, () => { _game.EndRests(); _stale = true; });
            _cheats.Bind(Owner, NoPause, () => _game.NoPause = !_game.NoPause, () => _game.NoPause);
            _cheats.Bind(Owner, CommonCheat.Clear, () => _game.ClearWeeds());
            _cheats.Bind(Owner, CommonCheat.Shuffle, () => _game.ReplaceOrders());
            _cheats.Bind(Owner, ClearItems, () => { _game.ClearItems(); _stale = true; });
            _cheats.Bind(Owner, CommonCheat.Save, () => _saved.Save(_state));
            _cheats.Bind(Owner, CommonCheat.Load, LoadBoard);
            _cheats.BindChoices(Owner, CommonCheat.Window, () => new[] { new CheatList.Choice(nameof(BookWindow), () => Gamebox.Core.Background.Run(_windows.ShowSample<BookWindow>((w, _) => w.Setup(_game, _asset.Look)))) });

            _sides = _cheats.Sides;
            if (_sides == null) return;
            _console = new LogConsole(_cheats, Owner, () => _log.Board(_game), () => _log.Export(_game));
            _orderRows = CheatSides.Section(_sides.Game, _cheats.NameOf(Owner, Orders));
            for (int i = 0; i < _asset.Config.Config.Orders.Length; i++) AddOrder(i);
            foreach (var chain in _asset.Config.Config.Chains)
            {
                var row = CheatSides.Section(_sides.Game, chain.Title);
                for (int level = 1; level <= chain.Items.Length; level++) PieceButton(row, chain.Id, level, chain.Items[level - 1]);
            }
            var generators = CheatSides.Section(_sides.Game, _cheats.NameOf(Owner, Generators));
            foreach (var generator in _asset.Config.Config.Generators) PieceButton(generators, generator.Id, 1, generator.Title);
        }

        partial void RemoveCheats()
        {
            _cheats.Remove(Owner);
            if (_sides == null) return;
            _console.Dispose();
            _sides.Game.Clear();
        }

        void AddOrder(int slot)
        {
            var row = CheatSides.Box(_orderRows, "goal");
            var button = _sides.Add(row, $"{_cheats.NameOf(Owner, FinishOrder)} {slot + 1}", () => _game.FinishOrder(slot));
            (button.name, button.text) = ($"order {slot + 1}", $"{slot + 1}");
            button.AddToClassList("chip");
            _sides.Icon(row, "reshuffle", _cheats.NameOf(Owner, OtherOrder), () => _game.ReplaceOrder(slot)).AddToClassList("small");
        }

        void PieceButton(VisualElement row, string kind, int level, string title)
        {
            var button = _sides.Add(row, title, () => Pick(kind, level), () => _picked == (kind, level));
            button.name = $"{kind} {level}";
            button.AddToClassList("piece");
            CheatSides.Box(button, "icon").style.backgroundImage = new StyleBackground(_asset.Look.SpriteOf(kind, level));
        }

        void Pick(string kind, int level) => _picked = (kind, level);

        partial void CheatsStarted()
        {
            _robot = new Robot(_game);
            _log.Clear(Time.timeSinceLevelLoad);
            _log.Info($"Flower shop, seed {_game.Seed}");
            _log.Read(_game);
            _log.Board(_game);
            _console?.Frame();
            _cheats.Seed = $"{_game.Seed}";
        }

        partial void CheatsRead()
        {
            _log.Read(_game);
            if (_console is { HasFramedLine: false, Framed: { Count: > 0 } }) _console.Frame(); // the shown merge is old
        }

        partial void CheatsFrame(ref bool taken)
        {
            _log.Time = Time.timeSinceLevelLoad;
            _console?.Refresh();
            _board.Ghost = null;
            _board.Framed = _console?.Framed ?? Array.Empty<Cell>();
            if (!CanPlay) return;
            if (_autoplay && (_robotWaits += Time.deltaTime) >= RobotPause)
            {
                _robotWaits = 0;
                _robot.Step();
                _shop.Show(_game); // it repairs too
            }
            if (_sides == null || !_sides.IsOpen || !_sides.Fits) { _picked = null; return; }
            if (Mouse.current is not { } mouse) return;
            Cell? at = EventSystem.current.IsPointerOverGameObject() ? null : _board.CellAt(_camera.ScreenToWorldPoint(mouse.position.ReadValue()));
            if (at is { } copied && mouse.rightButton.wasPressedThisFrame) Copy(copied);
            if (_picked is not var (kind, level)) return;
            taken = true;
            if (at is not { } cell) return;
            if (_game.WeedsAt(cell) == 0) _board.Ghost = (kind, level, cell);
            if (mouse.leftButton.wasPressedThisFrame) Place(cell);
        }

        partial void CheatsBack(ref bool taken)
        {
            taken = _picked != null;
            _picked = null;
        }

        void Copy(Cell cell)
        {
            if (_game[cell] is { } piece) Pick(piece.Kind, piece.Level);
        }

        void Place(Cell cell)
        {
            if (_picked is not var (kind, level)) return;
            if (_game.Place(cell, kind, level)) _log.Info($"Placed {_game.Config.TitleOf(kind, level)} at {MergeLog.At(cell)}", LogFlag.Merges, cell);
            else _log.Warning($"Nothing can be placed at {MergeLog.At(cell)}", "", cell);
            _stale = true;
        }

        void HintNow()
        {
            if (_game.FindPair() is not var (a, b)) { _log.Warning("No possible merge now"); return; }
            _log.Info($"Possible merge: {MergeLog.At(a)} with {MergeLog.At(b)}", LogFlag.Merges, a, b);
            _console?.Frame(a, b);
        }

        void RepairNext()
        {
            if (_game.NextPart == null) { _log.Warning("Every part is repaired"); return; }
            _game.RestoreFree();
            _shop.Show(_game);
        }

        // Coins and energy stay, also when a board is loaded: they belong to the shared systems.
        void Restart(uint seed)
        {
            if (!CanChange()) return;
            _state.Started = false;
            Begin(seed);
        }

        void RestartWithSeed()
        {
            if (uint.TryParse(_cheats.Seed, out uint seed) && seed > 0) Restart(seed);
            else _log.Warning($"Bad seed '{_cheats.Seed}': it is a whole number from 1 to {uint.MaxValue}");
        }

        bool CanChange()
        {
            if (!CanPlay) _log.Warning("Not now: close the window first");
            return CanPlay;
        }

        void LoadBoard()
        {
            if (!CanChange()) return;
            _saved.Load(state =>
            {
                JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(state), _state); // the save file holds this one
                Begin();
                _save.Changed();
            });
        }
    }
}
#endif
