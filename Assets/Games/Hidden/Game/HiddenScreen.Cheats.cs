#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Linq;
using System.Threading.Tasks;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Hidden.Rules;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Gamebox.Hidden
{
    // The office's cheats: its log on the left of a wide window, what the next visit is on the right.
    public partial class HiddenScreen
    {
        const string Owner = "Lost property office";
        const int MoreSniffs = 5;

        HiddenLog _log;
        LogConsole _console;
        CheatSides _sides;
        StateFile<Visit> _saved;
        Visit _logged; // the one the log is about
        SceneOutlines _outlines;
        Robot _robot;
        bool _autoplay, _outlined;
        int _framed = -1; // layer

        partial void AddCheats()
        {
            _log = new HiddenLog();
            _outlines = new GameObject("Outlines").AddComponent<SceneOutlines>();
            _outlines.transform.SetParent(_view.Scene.transform.parent, false);

            _saved = new StateFile<Visit>("hidden-visit.json", "visit", _log);
            _cheats.Add(Owner, CommonCheat.NewSeed, "New visit from a new seed", () => StartAs(seed: (uint)UnityEngine.Random.Range(1, int.MaxValue)));
            _cheats.Add(Owner, CommonCheat.Restart, "New visit with the seed in the field", StartWithSeed);
            _cheats.Add(Owner, CommonCheat.Win, "Finish the visit", () => _game.FinishNow());
            _cheats.Add(Owner, CommonCheat.Lose, "Break the visit off", BreakOff);
            _cheats.Add(Owner, CommonCheat.Next, "Find the next wish, or repair for free", Next);
            _cheats.Add(Owner, CommonCheat.Hint, "Show where a wish is", HintNow);
            _cheats.Add(Owner, CommonCheat.Autoplay, "Autoplay", () => _autoplay = !_autoplay, () => _autoplay);
            _cheats.Add(Owner, CommonCheat.Level, "+1 rank", () => _game.AddRank(_scene), "plus");
            _cheats.Add(Owner, CommonCheat.Level, "All scenes are open", () => { _game.AllScenes = !_game.AllScenes; _stale = true; }, "board", isOn: () => _game.AllScenes);
            _cheats.Add(Owner, CommonCheat.More, $"+{MoreSniffs} sniffs", () => { if (!_game.AddSniffs(MoreSniffs)) _log.Warning("Sniffs are for a visit"); });
            _cheats.Add(Owner, CommonCheat.Endless, "Endless sniffs", () => _game.EndlessSniffs = !_game.EndlessSniffs, () => _game.EndlessSniffs);
            _cheats.Add(Owner, CommonCheat.NoWaiting, "A new day", () => { _game.ResetDay(); _stale = true; });
            _cheats.Add(Owner, CommonCheat.Clear, "Open all parts", () => _game.OpenParts());
            _cheats.Add(Owner, CommonCheat.Reveal, "Outline what a finger can hit", () => _outlined = !_outlined, () => _outlined);
            _cheats.Add(Owner, CommonCheat.Board, "Evening or day", SwitchEvening, "limit", Key.V, () => _game.Visit is { Evening: true });
            _cheats.Add(Owner, CommonCheat.Board, "Forget the oddities", () => { _game.ForgetOddities(); _stale = true; }, "forget");
            _cheats.Add(Owner, CommonCheat.Save, "Save the visit", SaveVisit);
            _cheats.Add(Owner, CommonCheat.Load, "Load the saved visit", LoadVisit);
            foreach (WishKind kind in Enum.GetValues(typeof(WishKind))) _cheats.AddChip(Owner, "A visit with", $"{kind}", () => StartAs(kind: kind), () => _game.Visit is { } v && v.Kind == kind);
            foreach (string a in _game.Scenes.SelectMany(s => s.arrangements).Distinct()) _cheats.AddChip(Owner, "Arrangement", a, () => StartAs(arrangement: a), () => _game.Visit is { } v && v.Arrangement == a);
            foreach (var scene in _game.Scenes) _cheats.AddChip(Owner, "Scene", scene.name, () => { if (CanChoose) Choose(scene.name); }, () => _scene == scene.name);

            _sides = _cheats.Sides;
            if (_sides == null) return;
            _console = new LogConsole(_cheats, Owner, _log, LogFlag.All, () => _log.List(_game), () => LogConsole.Save(_log, "hidden", _log.Export(_game)));
            _sides.MoreKeys.Add(("Click a card", "Find that wish"));
            _sides.MoreKeys.Add(("Right click", "Another wish instead"));
        }

        partial void RemoveCheats()
        {
            _cheats?.Remove(Owner);
            if (_sides == null) return;
            _console.Dispose();
            _sides.MoreKeys.Clear();
        }

        partial void CheatsStarted()
        {
            _robot = new Robot(_game, _game.Visit.Seed);
            _framed = -1;
            _console?.Frame();
            if (_logged != _game.Visit) _log.Clear(Time.timeSinceLevelLoad); // not when a left one goes on
            _logged = _game.Visit;
            _log.List(_game);
            _cheats.Seed = $"{_game.Visit.Seed}";
        }

        partial void CheatsRead() => _log.Read(_game);

        partial void CheatsFrame(float dt)
        {
            _log.Time = Time.timeSinceLevelLoad;
            _console?.Refresh();
            if (_station.IsOpen && _story.SkipsAll && _game.SkipTutorial()) _stale = true;
            if (_sides != null)
            {
                _sides.KeepBetween((RectTransform)_view.transform);
                _sides.KeepBetween((RectTransform)_station.transform);
            }
            if (_view.Scene.Data is not { } scene) return;
            int framed = _console?.Framed is { Count: > 0 } cells ? cells[0].Row : -1;
            if (framed != _framed && framed >= 0) _view.View.LookAt(scene.layers[framed].Middle, _game.Config.ButtonZoom);
            _framed = framed;
            bool draws = _outlined || framed >= 0;
            if (_outlines.gameObject.activeSelf != draws) _outlines.gameObject.SetActive(draws);
            if (_outlines.isActiveAndEnabled) _outlines.Show(_game, scene, _outlined, framed, _view.View);
            if (dt > 0 && _autoplay && _robot?.Step(dt) is { } at) _game.Tap(at, _view.View.PxPerDp);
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
            if (uint.TryParse(_cheats.Seed, out uint seed) && seed > 0) StartAs(seed: seed);
            else _log.Warning($"Bad seed '{_cheats.Seed}': it is a whole number from 1 to {uint.MaxValue}");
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

        // In a visit a wish, on the station screen a repair.
        void Next()
        {
            if (_game.IsPlaying) { _game.FindNext(); return; }
            if (!CanChoose) return;
            if (_game.NextRepair(_scene) == null) _log.Warning("Everything is repaired here");
            _game.RepairFree(_scene);
        }

        void SaveVisit()
        {
            if (_game.IsPlaying && !_game.Visit.Rush) _saved.Save(_game.Visit);
            else _log.Warning("Only a normal visit can be saved, while it is played");
        }

        void LoadVisit()
        {
            if (_pictures != null && (CanPlay || CanChoose)) _saved.Load(visit => Background.Run(Open(visit)));
        }

        // One of another scene opens that scene first.
        async Task Open(Visit visit)
        {
            if (visit.Scene != _scene && _game.Scenes.Any(s => s.name == visit.Scene))
            {
                _game.Leave();
                ShowStation();
                _scene = visit.Scene;
                await Load();
                if (this == null || _scene != visit.Scene || _pictures == null || !CanChoose) return;
            }
            if (visit.Scene == _scene && _game.Load(visit))
            {
                _lessons.Stop();
                EnterVisit();
            }
            else _log.Warning("The saved visit does not fit its scene any more");
        }
    }
}
#endif
