#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Hidden.Rules;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Gamebox.Hidden
{
    // The office's cheats: its log on the left of a wide window, the seed and what the next visit is on the right.
    public partial class HiddenScreen
    {
        const string VisitCheats = "Visit", OfficeCheats = "Lost property office";

        HiddenLog _log;
        const float PhoneWidth = 1080; // of the canvas

        LogConsole _console;
        CheatSides _sides;
        TextField _seedField;
        SceneOutlines _outlines;
        Robot _robot;
        bool _autoplay, _outlined;
        int _framed = -1; // layer

        static string VisitFile => Path.Combine(SaveFile.Folder, "hidden-visit.json");

        partial void AddCheats()
        {
            _log = new HiddenLog();
            _outlines = new GameObject("Outlines").AddComponent<SceneOutlines>();
            _outlines.transform.SetParent(_view.Scene.transform.parent, false);

            _cheats.Add(OfficeCheats, "+1 rank", () => _game.AddRank(_scene), "more");
            _cheats.Add(OfficeCheats, "All scenes are open", () => { _game.AllScenes = !_game.AllScenes; _stale = true; }, "nolimit", Key.None, () => _game.AllScenes);
            _cheats.Add(OfficeCheats, "Next repair for free", FreeRepair, "items");
            _cheats.Add(OfficeCheats, "Forget the oddities", () => { _game.ForgetOddities(); _stale = true; }, "clear");
            _cheats.Add(OfficeCheats, "A new day", () => { _game.ResetDay(); _stale = true; }, "clock", Key.Y);

            _cheats.Add(VisitCheats, "Finish the visit", () => _game.FinishNow(), "win", Key.W);
            _cheats.Add(VisitCheats, "Find the next wish", () => _game.FindNext(), "play", Key.N);
            _cheats.Add(VisitCheats, "Endless sniffs", () => _game.EndlessSniffs = !_game.EndlessSniffs, "nolimit", Key.T, () => _game.EndlessSniffs);
            _cheats.Add(VisitCheats, "Show where a wish is", HintNow, "hint", Key.H);
            _cheats.Add(VisitCheats, "Autoplay", () => _autoplay = !_autoplay, "auto", Key.A, () => _autoplay);
            _cheats.Add(VisitCheats, "Break the visit off", BreakOff, "lose", Key.E);
            _cheats.Add(VisitCheats, "Evening or day", SwitchEvening, "limit", Key.V, () => _game.Visit is { Evening: true });
            _cheats.Add(VisitCheats, "Open all parts", () => _game.OpenParts(), "destroy", Key.X);
            _cheats.Add(VisitCheats, "Outline what a finger can hit", () => _outlined = !_outlined, "board", Key.O, () => _outlined);
            _cheats.Add(VisitCheats, "Save the visit", SaveVisit, "save", Key.S);
            _cheats.Add(VisitCheats, "Load the saved visit", LoadVisit, "load", Key.L);

            _sides = _cheats.Sides;
            if (_sides == null) return;
            _console = new LogConsole(_sides, _log, LogFlag.All, () => _log.List(_game), () => _log.Clear(), () => LogConsole.Save(_log, "hidden", _log.Export(_game)));
            var seed = CheatSides.Section(_sides.Game, "Seed");
            _seedField = new TextField { isDelayed = true };
            _seedField.AddToClassList("seed");
            seed.Add(_seedField);
            _sides.Icon(seed, "generate", "New visit from a new seed", () => StartAs(seed: (uint)UnityEngine.Random.Range(1, int.MaxValue)), Key.G);
            _sides.Icon(seed, "restart", "New visit with the seed in the field", StartWithSeed, Key.R);
            var kinds = CheatSides.Section(_sides.Game, "A visit with");
            foreach (WishKind kind in Enum.GetValues(typeof(WishKind))) Chip(kinds, $"{kind}", () => StartAs(kind: kind), () => _game.Visit is { } v && v.Kind == kind);
            var arrangements = CheatSides.Section(_sides.Game, "Arrangement");
            foreach (string a in _game.Scenes.SelectMany(s => s.arrangements).Distinct()) Chip(arrangements, a, () => StartAs(arrangement: a), () => _game.Visit is { } v && v.Arrangement == a);
            var scenes = CheatSides.Section(_sides.Game, "Scene");
            foreach (var scene in _game.Scenes) Chip(scenes, scene.name, () => { if (CanChoose) Choose(scene.name); }, () => _scene == scene.name);
            _sides.MoreKeys.Add(("Click a card", "Find that wish"));
            _sides.MoreKeys.Add(("Right click", "Another wish instead"));

            void Chip(VisualElement row, string name, Action run, Func<bool> isOn)
            {
                var chip = _sides.Add(row, name, run, Key.None, isOn);
                (chip.name, chip.text) = (name, name);
                chip.AddToClassList("chip");
            }
        }

        partial void RemoveCheats()
        {
            _cheats?.Remove(OfficeCheats);
            _cheats?.Remove(VisitCheats);
            if (_sides == null) return;
            _console.Dispose();
            _sides.Game.Clear();
            _sides.MoreKeys.Clear();
        }

        partial void CheatsStarted()
        {
            _robot = new Robot(_game, _game.Visit.Seed);
            _framed = -1;
            _console?.Frame();
            _log.List(_game);
            _seedField?.SetValueWithoutNotify($"{_game.Visit.Seed}");
        }

        partial void CheatsRead() => _log.Read(_game);

        partial void CheatsFrame(float dt)
        {
            _log.Time = Time.timeSinceLevelLoad;
            _console?.Refresh();
            KeepBetweenSides();
            if (_view.Scene.Data is not { } scene) return;
            int framed = _console?.Framed is { Count: > 0 } cells ? cells[0].Row : -1;
            if (framed != _framed && framed >= 0) _view.View.LookAt(scene.layers[framed].Middle, _game.Config.ButtonZoom);
            _framed = framed;
            bool draws = _outlined || framed >= 0;
            if (_outlines.gameObject.activeSelf != draws) _outlines.gameObject.SetActive(draws);
            if (_outlines.isActiveAndEnabled) _outlines.Show(_game, scene, _outlined, framed, _view.View);
            if (dt > 0 && _autoplay && _robot?.Step(dt) is { } at) _game.Tap(at, _view.View.PxPerDp);
        }

        // The bars of a wide window reach under the open sides, so the visit gets the width of a phone.
        void KeepBetweenSides()
        {
            var visit = (RectTransform)_view.transform;
            float edge = _sides != null && _sides.IsOpen && _sides.Fits ? 0.5f : 0;
            if (visit.anchorMin.x == edge) return;
            (visit.anchorMin, visit.anchorMax) = (new Vector2(edge, 0), new Vector2(1 - edge, 1));
            visit.sizeDelta = new Vector2(edge > 0 ? PhoneWidth : 0, 0);
        }

        // Only beside the open sides: on a phone the cards work as for a player.
        partial void CheatsWish(int slot, PointerEventData.InputButton button, ref bool taken)
        {
            if (_sides == null || !_sides.IsOpen || !_sides.Fits) return;
            taken = true;
            if (button == PointerEventData.InputButton.Left) _game.FindWish(slot);
            else if (button == PointerEventData.InputButton.Right && !_game.SwapWish(slot)) _log.Warning("Nothing else is left to ask for");
        }

        // What is not given stays as in the visit of now, or as planned.
        void StartAs(WishKind? kind = null, string arrangement = null, uint? seed = null)
        {
            if (_pictures == null || !(CanPlay || CanChoose)) return;
            var now = _game.Visit is { Rush: false } v ? v : null;
            _game.StartAs(_scene, kind ?? now?.Kind, arrangement ?? now?.Arrangement, now?.Evening, seed);
            _lessons.Stop();
            EnterVisit();
        }

        void StartWithSeed()
        {
            if (uint.TryParse(_seedField.value, out uint seed) && seed > 0) StartAs(seed: seed);
            else _log.Warning($"Bad seed '{_seedField.value}': it is a whole number from 1 to {uint.MaxValue}");
        }

        void HintNow()
        {
            for (int slot = 0; slot < _game.Config.Slots; slot++)
            {
                if (_game.WishAt(slot) is not { } wish || _game.TargetOf(wish) is not { } layer) continue;
                int index = Array.IndexOf(_view.Scene.Data.layers, layer);
                _log.Info($"{wish.Thing} is layer {index}{(string.IsNullOrEmpty(layer.inside) ? "" : $", in {layer.inside}")}", LogFlag.Hints, new Cell(index, 0));
                _console?.Frame(new Cell(index, 0));
                return;
            }
            _log.Warning("Nothing is asked for now");
        }

        void BreakOff()
        {
            if (!CanPlay) return;
            _game.BreakOff();
            ShowStation();
        }

        void SwitchEvening()
        {
            if (!CanPlay) return;
            _game.SetEvening(!_game.Visit.Evening);
            _view.ShowLight();
            _loop.Play(_game.Visit.Evening ? _asset.Sounds.Evening : _asset.Sounds.Day);
        }

        void FreeRepair()
        {
            if (CanChoose) _game.RepairFree(_scene);
            else _log.Warning("Repairs are for the station screen");
        }

        void SaveVisit()
        {
            if (!_game.IsPlaying) return;
            File.WriteAllText(VisitFile, JsonUtility.ToJson(_game.Visit, true));
            _log.Info($"Visit saved to {VisitFile}");
        }

        void LoadVisit()
        {
            if (_pictures == null || !(CanPlay || CanChoose)) return;
            try
            {
                if (!File.Exists(VisitFile)) { _log.Warning("No visit is saved yet"); return; }
                var visit = JsonUtility.FromJson<Visit>(File.ReadAllText(VisitFile));
                if (visit.Scene == _scene && _game.Load(visit)) EnterVisit();
                else _log.Warning("The saved visit does not fit this scene any more");
            }
            catch (Exception e) when (e is IOException or ArgumentException) { _log.Error($"The saved visit cannot be loaded: {e.Message}"); }
        }
    }
}
#endif
