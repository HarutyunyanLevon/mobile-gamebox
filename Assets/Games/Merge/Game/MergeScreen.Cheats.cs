#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;
using System.IO;
using Gamebox.Core;
using Gamebox.Cheats;
using Gamebox.Merge.Rules;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Gamebox.Merge
{
    // The flower shop's cheats: its log on the left of a wide window, the seed, orders and items to place on the right.
    public partial class MergeScreen
    {
        const string ShopCheats = "Shop", BoardCheats = "Flower board";
        const int MoreEnergy = 100;
        const float RobotPause = 0.25f; // seconds of game time between two steps

        MergeLog _log;
        LogConsole _console;
        CheatSides _sides;
        TextField _seedField;
        VisualElement _orderRows;
        Robot _robot;
        bool _autoplay;
        float _robotWaits;
        (string Kind, int Level)? _picked; // what a click on the board places

        static string BoardFile => Path.Combine(SaveFile.Folder, "merge-board.json");

        partial void AddCheats()
        {
            _log = new MergeLog(_asset.Config.Config);
            _cheats.Add(BoardCheats, "Clear the weeds", () => _game.ClearWeeds(), "destroy", Key.X);
            _cheats.Add(BoardCheats, "Clear the items", () => { _game.ClearItems(); _stale = true; }, "clear");
            _cheats.Add(BoardCheats, "Save the board", SaveBoard, "save", Key.S);
            _cheats.Add(BoardCheats, "Load the saved board", LoadBoard, "load", Key.L);

            _cheats.Add(ShopCheats, "Finish all orders", () => { for (int i = 0; i < _game.Orders.Count; i++) _game.FinishOrder(i); }, "win", Key.W);
            _cheats.Add(ShopCheats, $"+{MoreEnergy} energy", () => _game.Energy.Add(MoreEnergy), "more", Key.E);
            _cheats.Add(ShopCheats, "Endless energy", () => _game.EndlessEnergy = !_game.EndlessEnergy, "nolimit", Key.T, () => _game.EndlessEnergy);
            _cheats.Add(ShopCheats, "End all rests and pauses", () => { _game.EndRests(); _stale = true; }, "clock", Key.Y);
            _cheats.Add(ShopCheats, "Orders come at once", () => _game.NoPause = !_game.NoPause, "limit", Key.None, () => _game.NoPause);
            _cheats.Add(ShopCheats, "Repair the next part for free", () => { _game.RestoreFree(); _shop.Show(_game); }, "items");
            _cheats.Add(ShopCheats, "Show a possible merge", HintNow, "hint", Key.H);
            _cheats.Add(ShopCheats, "Autoplay", () => _autoplay = !_autoplay, "auto", Key.A, () => _autoplay);

            _sides = _cheats.Sides;
            if (_sides == null) return;
            _console = new LogConsole(_sides, _log, LogFlag.All, () => _log.Board(_game), () => _log.Clear(), () => LogConsole.Save(_log, "merge", _log.Export(_game)));
            var seed = CheatSides.Section(_sides.Game, "Seed");
            _seedField = new TextField { isDelayed = true };
            _seedField.AddToClassList("seed");
            seed.Add(_seedField);
            _sides.Icon(seed, "generate", "New shop from a new seed", () => Restart((uint)UnityEngine.Random.Range(1, int.MaxValue)), Key.G);
            _sides.Icon(seed, "restart", "New shop with the seed in the field", RestartWithSeed, Key.R);
            _orderRows = CheatSides.Section(_sides.Game, "Orders: click one to finish it, the arrows bring another");
            for (int i = 0; i < _asset.Config.Config.Orders.Length; i++) AddOrder(i);
            foreach (var chain in _asset.Config.Config.Chains)
            {
                var row = CheatSides.Section(_sides.Game, chain.Title);
                for (int level = 1; level <= chain.Items.Length; level++) PieceButton(row, chain.Id, level, chain.Items[level - 1]);
            }
            var generators = CheatSides.Section(_sides.Game, "Generators");
            foreach (var generator in _asset.Config.Config.Generators) PieceButton(generators, generator.Id, 1, generator.Title);
            _sides.MoreKeys.Add(("Right click", "Copy a piece from the board"));
            _sides.MoreKeys.Add(("Esc", "Put the piece away"));
        }

        partial void RemoveCheats()
        {
            _cheats?.Remove(BoardCheats);
            _cheats?.Remove(ShopCheats);
            if (_sides == null) return;
            _console.Dispose();
            _sides.Game.Clear();
            _sides.MoreKeys.Clear();
        }

        void AddOrder(int slot)
        {
            var row = CheatSides.Box(_orderRows, "goal");
            var button = _sides.Add(row, $"Finish order {slot + 1}", () => _game.FinishOrder(slot));
            (button.name, button.text) = ($"order {slot + 1}", $"{slot + 1}");
            button.AddToClassList("chip");
            _sides.Icon(row, "reshuffle", "Another order", () => _game.ReplaceOrder(slot)).AddToClassList("small");
        }

        void PieceButton(VisualElement row, string kind, int level, string title)
        {
            var button = _sides.Add(row, title, () => Pick(kind, level), Key.None, () => _picked == (kind, level));
            button.name = $"{kind} {level}";
            button.AddToClassList("piece");
            CheatSides.Box(button, "icon").style.backgroundImage = new StyleBackground(_asset.Look.SpriteOf(kind, level));
        }

        void Pick(string kind, int level) => _picked = (kind, level);

        partial void CheatsStarted()
        {
            _robot = new Robot(_game);
            _log.Clear();
            _log.Info($"Flower shop, seed {_game.Seed}");
            _log.Read(_game);
            _log.Board(_game);
            _console?.Frame();
            _seedField?.SetValueWithoutNotify($"{_game.Seed}");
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

        // Coins stay: they belong to all games.
        void Restart(uint seed)
        {
            if (!CanPlay) return;
            _state.Started = false;
            Begin(seed);
        }

        void RestartWithSeed()
        {
            if (uint.TryParse(_seedField.value, out uint seed) && seed > 0) Restart(seed);
            else _log.Warning($"Bad seed '{_seedField.value}': it is a whole number from 1 to {uint.MaxValue}");
        }

        void SaveBoard()
        {
            File.WriteAllText(BoardFile, JsonUtility.ToJson(_state, true));
            _log.Info($"Board saved to {BoardFile}");
        }

        void LoadBoard()
        {
            if (!CanPlay) return;
            try
            {
                if (!File.Exists(BoardFile)) { _log.Warning("No board is saved yet"); return; }
                JsonUtility.FromJsonOverwrite(File.ReadAllText(BoardFile), _state);
                Begin();
                _save.Changed();
            }
            catch (Exception e) when (e is IOException or ArgumentException) { _log.Error($"The saved board cannot be loaded: {e.Message}"); }
        }
    }
}
#endif
