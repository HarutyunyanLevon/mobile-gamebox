#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Linq;
using System.Threading.Tasks;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Hidden.Rules;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Gamebox.Hidden
{
    // The office's cheats: its log on the left of a wide window, what the next visit is on the right.
    public partial class HiddenScreen
    {
        const string Owner = SaveId; // of the sheet
        const string Rank = "rank", AllScenes = "allscenes", Evening = "evening", Forget = "forgetoddities", Kind = "kind", Arrangement = "arrangement", SceneChoice = "scene";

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
            _cheats.Open(Owner, _log);
            _cheats.Bind(Owner, CommonCheat.NewSeed, () => StartAs(seed: (uint)UnityEngine.Random.Range(1, int.MaxValue)));
            _cheats.Bind(Owner, CommonCheat.Restart, StartWithSeed);
            _cheats.Bind(Owner, CommonCheat.Win, () => _game.FinishNow());
            _cheats.Bind(Owner, CommonCheat.Lose, BreakOff);
            _cheats.Bind(Owner, CommonCheat.Next, Next);
            _cheats.Bind(Owner, CommonCheat.Hint, HintNow);
            _cheats.Bind(Owner, CommonCheat.Autoplay, () => _autoplay = !_autoplay, () => _autoplay);
            _cheats.Bind(Owner, Rank, () => _game.AddRank(_scene));
            _cheats.Bind(Owner, AllScenes, () => { _game.AllScenes = !_game.AllScenes; _stale = true; }, () => _game.AllScenes);
            _cheats.BindAmount(Owner, CommonCheat.More, AddSniffs);
            _cheats.Bind(Owner, CommonCheat.Endless, () => _game.EndlessSniffs = !_game.EndlessSniffs, () => _game.EndlessSniffs);
            _cheats.Bind(Owner, CommonCheat.NoWaiting, () => { _game.ResetDay(); _stale = true; });
            _cheats.Bind(Owner, CommonCheat.Clear, () => _game.OpenParts());
            _cheats.Bind(Owner, CommonCheat.Reveal, () => _outlined = !_outlined, () => _outlined);
            _cheats.Bind(Owner, Evening, SwitchEvening, () => _game.Visit is { Evening: true });
            _cheats.Bind(Owner, Forget, () => { _game.ForgetOddities(); _stale = true; });
            _cheats.Bind(Owner, CommonCheat.Save, SaveVisit);
            _cheats.Bind(Owner, CommonCheat.Load, LoadVisit);
            _cheats.BindChoices(Owner, CommonCheat.Window, () => new[] { new CheatList.Choice(nameof(VisitWindow), () => Background.Run(_windows.ShowSample<VisitWindow>((w, _) => w.Setup(SampleVisit(), _game, _asset)))) });
            _cheats.BindChoices(Owner, Kind, () => Enum.GetValues(typeof(WishKind)).Cast<WishKind>().Select(k => new CheatList.Choice($"{k}", () => StartAs(kind: k), () => _game.Visit is { } v && v.Kind == k)));
            _cheats.BindChoices(Owner, Arrangement, () => _game.Scenes.SelectMany(s => s.arrangements).Distinct().Select(a => new CheatList.Choice(a, () => StartAs(arrangement: a), () => _game.Visit is { } v && v.Arrangement == a)));
            _cheats.BindChoices(Owner, SceneChoice, () => _game.Scenes.Select(s => new CheatList.Choice(s.name, () => { if (CanChoose) Choose(s.name); }, () => _scene == s.name)));

            _sides = _cheats.Sides;
            if (_sides == null) return;
            _console = new LogConsole(_cheats, Owner, () => _log.List(_game), () => _log.Export(_game));
        }

        // A new visit begins with a full dog, so on the station screen they would be lost.
        void AddSniffs(int count)
        {
            if (!_game.IsPlaying) _log.Warning("Sniffs are for a visit");
            else if (count > 0) _sniffs.Add(count, CheatList.Reason);
        }

        // As good as one can be. The window pays nothing.
        VisitFinished SampleVisit()
        {
            var config = _game.Config;
            int stars = config.StarPoints.Length;
            var visit = new Visit { Scene = _scene, Points = config.StarPoints[^1] };
            visit.Passengers.AddRange(config.Passengers.Take(config.PassengersPerVisit));
            return new VisitFinished(visit, stars, 2 * (config.VisitCoins + stars * config.StarCoins), true);
        }

        partial void RemoveCheats()
        {
            _cheats?.Remove(Owner);
            if (_sides == null) return;
            _console.Dispose();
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
