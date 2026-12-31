using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Gamebox.Cheats;
using Gamebox.Core;
using Gamebox.Economy;
using Gamebox.Match3.Rules;
using Gamebox.Meta;
using Gamebox.Plain;
using Gamebox.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;
using VContainer;

namespace Gamebox.Match3
{
    // The match-3 scene: the list of levels, and the game that is played.
    public partial class Match3Game : MonoBehaviour
    {
        const string Id = "match3", SwapTutorial = "match3.swap", BonusTutorial = "match3.bonus", ComboTutorial = "match3.combo";
        const float SkipBudget = 0.006f; // seconds of a frame for a finale that is skipped
        const float ListCalm = 1; // seconds without a touch until the list of levels is drawn at half the frame rate
        const float LongestFrame = 0.1f; // seconds: after a stall the game goes on slower instead of jumping

        [SerializeField] Match3Asset _game;
        [SerializeField] Camera _camera;
        [SerializeField] GameObject _levelsView, _playView;
        [SerializeField] LevelTile _tile; // copied for each level
        [SerializeField] BoardView _board;
        [SerializeField] Hud _hud;
        [SerializeField] BoosterButton _hammer, _shuffle, _extra;
        [SerializeField] Button _leave, _home, _hub, _settingsButton; // _home and _settingsButton are on the list of levels, the others in a level
        [SerializeField] Flights _flights; // what counts for a goal flies there
        [SerializeField] float _dragDistance = 0.4f; // cells: a drag this far swaps
        [SerializeField] Vector2 _tapHintFrom = new(0, -0.9f), _tapHintTo = new(0, -0.3f); // cells from a bonus: the hand comes from below and leaves it in sight

        readonly List<LevelTile> _tiles = new();
        Match3WordsAsset Words => _game.Words;
        GameConfig _config;
        Dictionary<string, PieceType> _types;
        Level[] _levels;
        GameSession _session;
        int _level;
        Cell? _selected, _pressed;
        Piece _selectedPiece, _pressedPiece;
        float _selectedFor;
        int _second; // shown on the clock
        bool _paused, _toHub; // _toHub = the way out of this level
        bool _saw; // the finale to its end
        bool _skipping, _hurried; // the finale is played fast; the pause after it is cut short
        float _calmFor; // seconds without a touch
        bool _saved, _best; // the win of this game is saved; it is a new best score
        (string Title, ItemAmount[] Items) _reward; // given with it
        (string Id, Cell A, Cell B)? _lesson; // what the tutorial shows; the same cell twice = a tap
        (Cell A, Cell B)? _hint; // a possible swap that is shown
        float _idleFor; // seconds of game time since the board came to rest or was touched

        // For Match3Game.Cheats.cs, which a release build has not.
        partial void AddCheats();
        partial void RemoveCheats();
        partial void CheatsStarted(int seed);
        partial void CheatsFrame(ref bool taken); // taken = the pointer is not for playing
        partial void CheatsTicked();
        partial void CheatsTapped(Cell cell);
        partial void CheatsBack(ref bool taken); // taken = the back button was for them

        Windows _windows;
        Scenes _scenes;
        SoundPlayer _sounds;
        Haptics _haptics;
        Settings _settings;
        Signals _signals;
        Inventory _inventory;
        IRefill _lives;
        Boosters _boosters;
        Rewards _rewards;
        Story _story;
        CheatList _cheats;
        Progress _progress;
        Match3State _state;

        [Inject]
        public void Construct(Windows windows, Scenes scenes, SoundPlayer sounds, Haptics haptics, Signals signals, Inventory inventory, Refills refills,
            Boosters boosters, Rewards rewards, Story story, Progress progress, CheatList cheats, SaveFile save, Settings settings)
        {
            (_windows, _scenes, _sounds, _haptics, _signals, _inventory) = (windows, scenes, sounds, haptics, signals, inventory);
            (_lives, _boosters, _rewards, _story, _progress, _cheats, _state, _settings) = (refills.Lives, boosters, rewards, story, progress, cheats, new Match3State(save, _game), settings);

            _config = _game.CreateConfig();
            _config.Validate();
            _types = _game.CreateTypes();
            _levels = Array.ConvertAll(_game.Levels, l => Level.Create(l.Level, _config, _types));
            for (int i = 0; i < _levels.Length; i++)
            {
                int level = i;
                var tile = Instantiate(_tile, _tile.transform.parent);
                tile.Setup(i, _levels[i], _game, _types, () => Background.Run(Open(level)));
                _tiles.Add(tile);
            }
            _hammer.Setup(_game.Hammer, boosters, () => UseBooster(_hammer, _game.Hammer));
            _shuffle.Setup(_game.Shuffle, boosters, () => UseBooster(_shuffle, _game.Shuffle));
            _extra.Setup(_game.Extra, boosters, () => UseBooster(_extra, _game.Extra));
            _home.Bind(() => { if (!_windows.AnyOpen) Background.Run(scenes.OpenHub()); });
            _leave.Bind(() => Background.Run(AskToLeave()));
            _hub.Bind(() => Background.Run(AskToLeave(true)));
            _settingsButton.Bind(() => { if (!_windows.AnyOpen && !_scenes.IsBusy) Background.Run(_windows.Show<SettingsWindow>()); });
            windows.BackPressed += GoBack;
            story.SetTales(new(SwapTutorial, Words.SwapHint), new(BonusTutorial, Words.BonusHint), new(ComboTutorial, Words.ComboHint));
            AddCheats();
            TakeLife(); // the app was closed in a level
            ShowLevels();
            Background.Run(_board.WarmUp());
        }

        void ShowLevels()
        {
            _session = null;
            StopTeaching();
            _playView.SetActive(false);
            _board.gameObject.SetActive(false);
            _levelsView.SetActive(true);
            for (int i = 0; i < _tiles.Count; i++) _tiles[i].Refresh(IsWon(i));
            _progress.Tell(Id, Enumerable.Range(0, _levels.Length).Count(IsWon), _levels.Length); // for the hub
        }

        bool IsWon(int level) => _progress.IsWon(Id, _game.Levels[level].name);
        int Best(int level) => _progress.Best(Id, _game.Levels[level].name);
        bool Record(Outcome outcome) => _progress.Record(Id, _game.Levels[_level].name, outcome, _session.Score);
        string Reason => $"level {_level + 1}"; // for the log

        // From the start window to the end of the level, and on to the next.
        async Task Open(int level)
        {
            if (_windows.AnyOpen) return;
            while (true)
            {
                var start = await _windows.Show<LevelStartWindow>(w => w.Setup(_game, _state, _levels[level], Best(level)));
                if (this == null) return;
                if (!start.Play) { ShowLevels(); return; }
                if (Costs(level) && _lives.Count == 0)
                {
                    await _windows.Show<NoLivesWindow>();
                    if (this == null) return;
                    if (_lives.Count == 0) { ShowLevels(); return; }
                }
                StartLevel(level);
                bool? next = await PlayToTheEnd();
                if (this == null) return;
                if (next == null)
                {
                    if (_toHub) await _scenes.OpenHub();
                    else ShowLevels();
                    return;
                }
                level = next == true ? _level + 1 : _level;
            }
        }

        void StartLevel(int level, int? withSeed = null)
        {
            int seed = withSeed ?? UnityEngine.Random.Range(0, int.MaxValue);
            Begin(level, new GameSession(_config, new System.Random(seed), _types, _levels[level], _state.Seconds, _state.Moves) { Limit = _state.Limit }, seed);
        }

        void Begin(int level, GameSession session, int seed)
        {
            (_level, _session) = (level, session);
            StopTeaching();
            (_selected, _pressed, _second, _paused, _toHub, _idleFor, _saved, _saw, _skipping, _hurried) = (null, null, 0, false, false, 0, false, false, false, false);
            _hammer.Armed = _shuffle.Armed = false;
            _state.Playing = Costs(level);
            _levelsView.SetActive(false);
            _playView.SetActive(true);
            _board.gameObject.SetActive(true);
            _board.Show(_session.Sim, _game, _sounds, _haptics, _settings);
            _hud.Show(_session, _game);
            _board.Draw(null, 0);
            CheatsStarted(seed);
        }

        bool Costs(int level) => _levels[level].Goals.Count > 0; // a life, if it is not won

        // Once the board is at rest, the hand shows what is new to the player, until the next move.
        void Teach()
        {
            if (!_session.TakesInput) { StopTeaching(); return; }
            if (!_session.Sim.AllIdle() || _hammer.Armed) return;
            var next = NextLesson();
            if (next == _lesson) return;
            StopTeaching();
            _lesson = next;
            if (next is not var (id, a, b)) return;
            Vector3 from = _board.WorldOf(a), to = _board.WorldOf(b);
            if (a == b) (from, to) = (from + (Vector3)_tapHintFrom, to + (Vector3)_tapHintTo);
            string text = id == SwapTutorial ? Words.SwapHint : id == BonusTutorial ? Words.BonusHint : Words.ComboHint;
            _story.Teach(id, text, _camera.WorldToScreenPoint(from), _camera.WorldToScreenPoint(to));
        }

        (string Id, Cell A, Cell B)? NextLesson()
        {
            var board = _session.Sim.Board;
            if (_story.IsNew(SwapTutorial))
            {
                if (_lesson is { } shown && Matcher.IsMove(board, shown.A, shown.B)) return shown;
                return Matcher.FindMove(board) is var (a, b) ? (SwapTutorial, a, b) : null;
            }
            bool bonus = _story.IsNew(BonusTutorial), combo = _story.IsNew(ComboTutorial);
            for (int r = 0; r < board.Size && (bonus || combo); r++)
                for (int c = 0; c < board.Size; c++)
                {
                    Cell at = new(r, c), right = new(r, c + 1), below = new(r + 1, c);
                    if (!Matcher.CanFire(board, at)) continue;
                    if (bonus) return (BonusTutorial, at, at);
                    if (!board[at].Type.Combines) continue;
                    if (Combines(right)) return (ComboTutorial, at, right);
                    if (Combines(below)) return (ComboTutorial, at, below);
                }
            return null;

            bool Combines(Cell at) => Matcher.CanFire(board, at) && board[at].Type.Combines;
        }

        void StopTeaching()
        {
            _lesson = null;
            _story.StopTeaching();
        }

        // True = the next level, false = the same again, null = back to the levels, or to the hub.
        async Task<bool?> PlayToTheEnd()
        {
            while (true)
            {
                while (_session is { IsOver: false }) await Awaitable.NextFrameAsync(destroyCancellationToken);
                StopTeaching();
                if (_session == null) return null; // left
                bool won = _session.Result == Result.Won, lost = _session.Result == Result.Lost;
                if (_saw) Background.Run(PlayAfter(_game.Sounds.Win, _game.Sounds.FinaleEnd.length)); // not both at once
                else _sounds.Play(lost ? _game.Sounds.GameOver : _game.Sounds.Win);
                _haptics.Play(Haptic.Heavy);
                if (!lost) return await Finish(won);

                string extra = _session.Limit == Limit.Time ? string.Format(Words.ExtraSeconds, _game.ExtraSeconds) : string.Format(Words.ExtraMoves, _game.ExtraMoves);
                var fail = await _windows.Show<LevelFailWindow>(w => w.Setup(WhyOver, _session.Score, _session.CanExtend, extra, _game.Extra, _inventory, _boosters, Words, Reason));
                if (this == null) return null;
                if (fail.Continue)
                {
                    _session.Extend(_game.ExtraSeconds, _game.ExtraMoves);
                    continue;
                }
                Lose();
                return fail.Again ? false : null;
            }
        }

        async Task PlayAfter(AudioClip clip, float seconds)
        {
            await Awaitable.WaitForSecondsAsync(seconds, destroyCancellationToken);
            _sounds.Play(clip);
        }

        string WhyOver => _session.Sim.IsStuck ? Words.NoMoves : _session.Limit == Limit.Time ? Words.TimeUp : Words.OutOfMoves;

        // Once for each level with goals that was begun and not won.
        void TakeLife()
        {
            if (!_state.Playing) return;
            _state.Playing = false;
            _lives.TrySpend(1, _session == null ? "a level that was left" : Reason);
        }

        void Lose()
        {
            TakeLife();
            Record(Outcome.Lost);
            _signals.Send(SignalKind.LevelLost, Id);
        }

        // Once the goals are reached: closing the app in the finale or on a window loses nothing but the points still to come.
        void SaveWin()
        {
            _state.Playing = false;
            _reward = IsWon(_level) ? (Words.Reward, _game.Win) : (Words.FirstWin, _game.FirstWin);
            _best = Record(Outcome.Won);
            _rewards.Give(_reward.Items, Reason);
            _signals.Send(SignalKind.LevelWon, Id);
            _saved = true;
        }

        void SkipFinale()
        {
            _skipping = true;
            _board.Skip();
        }

        // Over several frames, so that a slow phone does not stand still. What is earned counts, without sounds and effects.
        void SkipOn()
        {
            float until = Time.realtimeSinceStartup + SkipBudget;
            _session.SkipFinale(Count, () => Time.realtimeSinceStartup >= until);
            if (_session.IsOver) _board.Skip();
        }

        async Task<bool?> Finish(bool won)
        {
            if (won && !_saved) SaveWin();
            _state.Playing = false;
            bool best = Record(Outcome.Played) | (won && _best);
            _signals.Send(SignalKind.ScoreGained, Id, _session.Score);
            for (float t = 0; _saw && !_hurried && t < _game.Finale.EndPause; t += Time.deltaTime) await Awaitable.NextFrameAsync(destroyCancellationToken); // to see the last blast
            if (_scenes.IsBusy) return null; // a cheat goes elsewhere
            if (won) await _rewards.Show(_reward.Title, _reward.Items);
            else if (best) await _rewards.GiveAndShow(Words.Reward, _game.Win, Reason);
            if (this == null || _toHub) return null;
            var end = await _windows.Show<LevelEndWindow>(w => w.Setup(won ? Words.Won : WhyOver, Words.Score, won, _session.Score, best, _level + 1 < _levels.Length));
            return end.Next ? true : end.Again ? false : null;
        }

        void GoBack()
        {
            bool taken = false;
            CheatsBack(ref taken);
            if (!taken) Background.Run(_session == null ? _scenes.OpenHub() : AskToLeave());
        }

        // The pause window, or for the home button (toHub) its own question.
        async Task AskToLeave(bool toHub = false)
        {
            if (_session == null || _windows.AnyOpen) return;
            if (_session.Result == Result.Won) // in the pause after the finale: the reward comes at once
            {
                _hurried = true;
                _toHub |= toHub;
            }
            if (_session.IsOver) return;
            if (_session.IsWon) // nothing to lose any more
            {
                _toHub = toHub;
                SkipFinale();
                return;
            }
            _paused = true;
            bool costs = Costs(_level);
            bool leaves;
            if (toHub)
            {
                var ask = await _windows.Show<MessageWindow>(w => w.Setup(Words.Leave, costs ? Words.LeaveLife : Words.LeaveScore));
                leaves = ask.Confirmed;
            }
            else
            {
                var pause = await _windows.Show<PauseWindow>(w => w.Setup(costs ? Words.PauseLife : Words.PauseScore, Words.ToLevels));
                (leaves, toHub) = (pause.Choice != PauseChoice.GoOn, pause.Choice == PauseChoice.Games);
            }
            _paused = false;
            if (this == null || !leaves || _session is not { IsOver: false }) return;
            if (costs) Lose();
            (_session, _toHub) = (null, toHub);
        }

        void UseBooster(BoosterButton button, ItemAsset item)
        {
            if (_session is not { TakesInput: true } || _paused) return;
            if (_boosters.Count(item) == 0) { Background.Run(BuyBoosters()); return; }
            if (button == _hammer) { _hammer.Armed = !_hammer.Armed; _selected = null; return; } // spent once it hits
            if (button == _shuffle) { _shuffle.Armed |= _session.TryReshuffle(); return; } // spent once it starts
            _session.Extend(_game.ExtraSeconds, _game.ExtraMoves);
            _boosters.TryUse(item, Reason);
        }

        async Task BuyBoosters()
        {
            _paused = true;
            await _windows.Show<InventoryWindow>();
            _paused = false;
        }

        void Update()
        {
            bool taken = false;
            CheatsFrame(ref taken);
            float time = Mathf.Min(Time.deltaTime, LongestFrame);
            bool held = _paused || _windows.AnyOpen; // also a window that a cheat shows
            if (_session == null || (held && !_session.IsOver)) Fx.Step(time); // the backdrop goes on
            SaveBattery();
            if (_session == null) return;
            bool plays = !_session.IsOver && !held && !_scenes.IsBusy;
            if (!plays || !_session.TakesInput) _pressed = null; // or a finger that is still down would move something later
            if (plays && _skipping)
            {
                SkipOn();
                _board.StepEffects(_board.Pass(time));
            }
            else if (plays)
            {
                Teach();
                if (!taken) ReadInput(); // first, so that what is touched moves in this frame
                Simulate(_board.Pass(time));
                ShowHint(Time.deltaTime);
            }
            else if (_session.IsOver) _board.StepEffects(_board.Pass(time));
            if (_selected is { } s && (!_session.TakesInput || _session.Sim.Board[s] != _selectedPiece || _selectedPiece.State != PieceState.Idle)) _selected = null;
            _selectedFor += Time.deltaTime;
            _hud.Refresh(Time.deltaTime);
            _board.Hurry = _session.IsOver || _session.IsWon ? null : _hud.Hurry;
            _board.Draw(_selected, _selectedFor);
        }

        // Nothing moves fast on the list of levels, but scrolling and windows do.
        void SaveBattery()
        {
            _calmFor = _session != null || _windows.AnyOpen || _scenes.IsBusy || Pointer.current is { press: { isPressed: true } } ? 0 : _calmFor + Time.unscaledDeltaTime;
            OnDemandRendering.renderFrameInterval = _calmFor > ListCalm ? 2 : 1;
        }

        // After a while of doing nothing a possible move shows itself.
        void ShowHint(float time)
        {
            bool idle = _lesson == null && _game.Hints.HintAfter > 0 && _pressed == null && _selected == null && _session.TakesInput && _session.Sim.AllIdle();
            float before = _idleFor;
            _idleFor = idle ? _idleFor + time : 0;
            if (_idleFor < _game.Hints.HintAfter || !idle) _hint = null;
            else if (before < _game.Hints.HintAfter) _hint = Matcher.FindMove(_session.Sim.Board);
            _board.Hint = _hint is { } swap ? (swap, _idleFor - _game.Hints.HintAfter) : null;
        }

        void OnApplicationPause(bool paused) { if (paused && _session is { IsOver: false } && !_paused) Background.Run(AskToLeave()); }

        // Events hold only the last step, so each step is read at once.
        void Simulate(float time)
        {
            float dt = 1f / _config.Game.StepsPerSecond;
            _session.ClockStopped = _lesson != null;
            for (int n = _session.Steps(time); n > 0 && !_session.IsOver; n--)
            {
                _session.Tick(dt);
                foreach (var e in _session.Sim.Events) Read(e);
                CheatsTicked();
                _board.Step(dt);
                _hud.Step(dt);
            }
            if (_session.IsWon && !_saved) SaveWin();
            int second = Mathf.CeilToInt(_session.TimeLeft);
            if (_session.Limit == Limit.Time && second != _second && second > 0 && second <= _game.Hud.HurrySeconds) _sounds.Play(second <= _game.Hud.LastSeconds ? _game.Sounds.LastTick : _game.Sounds.Tick);
            _second = second;
        }

        void Read(SimEvent e)
        {
            _sounds.Play(_game.Sounds.Of(e), _game.Sounds.GapOf(e), _game.Screen.Of(_game.Screen.StrengthOf(e)).Volume, _game.Sounds.PitchOf(e, _config));
            Count(e);
            switch (e)
            {
                case Killed k:
                    if (_hud.GoalPlace(k.Type) is { } goal) _flights.Fly(_game.Look.SpriteOf(k.Type, k.Color ?? default), _camera.WorldToScreenPoint(_board.WorldOf(k.Cell)), goal, _game.Hud.FlightSize);
                    break;
                case FinaleEnded: _saw = true; break;
                case ReshuffleStarted r:
                    if (_shuffle.Armed && r.Requested) _boosters.TryUse(_game.Shuffle, Reason); // a board without moves is reshuffled for free
                    _shuffle.Armed = false;
                    break;
            }
        }

        // For quests and achievements.
        void Count(SimEvent e)
        {
            switch (e)
            {
                case Killed k: _signals.Send(SignalKind.PieceCleared, k.Type.Id); break;
                case Fired { By: not FiredBy.Butterfly } f: _signals.Send(SignalKind.BonusFired, f.Effect.ToString()); break; // one carried there counted in its combo
                case ComboStarted c:
                    _signals.Send(SignalKind.BonusFired, c.Dragged.Effect.ToString());
                    _signals.Send(SignalKind.BonusFired, c.Other.Effect.ToString());
                    break;
            }
        }

        // A tap selects a candy and a second tap beside it swaps; a drag swaps at once. A bonus fires when it is let go without a drag.
        void ReadInput()
        {
            if (Pointer.current is not { } pointer) return;
            if (_session.InFinale && pointer.press.wasPressedThisFrame && !EventSystem.current.IsPointerOverGameObject()) SkipFinale();
            if (!_session.TakesInput) return;
            Vector2 world = _camera.ScreenToWorldPoint(pointer.position.ReadValue());
            if (pointer.press.wasPressedThisFrame)
            {
                _pressed = EventSystem.current.IsPointerOverGameObject() ? null : _board.CellAt(world);
                if (_pressed is { } cell) Tap(cell);
            }
            else if (_pressed is { } from)
            {
                // Also in the frame of the release: a quick swipe may move and end in one.
                Vector2 way = world - (Vector2)_board.WorldOf(from);
                bool dragged = Mathf.Max(Mathf.Abs(way.x), Mathf.Abs(way.y)) >= 0.5f + _dragDistance / 2;
                bool released = !pointer.press.isPressed;
                if (dragged || released) _pressed = null;
                if (released && !dragged && _pressedPiece == _session.Sim.Board[from] && Matcher.CanFire(_session.Sim.Board, from)) Swap(from, from); // not what a candy became meanwhile
                if (!dragged) return;
                var to = Mathf.Abs(way.x) > Mathf.Abs(way.y) ? new Cell(from.Row, from.Col + (int)Mathf.Sign(way.x)) : new Cell(from.Row - (int)Mathf.Sign(way.y), from.Col);
                if (_session.Sim.Board.InBounds(to)) Swap(from, to);
            }
        }

        void Tap(Cell cell)
        {
            CheatsTapped(cell);
            var board = _session.Sim.Board;
            _pressedPiece = board[cell];
            if (_pressedPiece is { State: PieceState.Idle } && board.CanSwap(cell)) _board.Press(_pressedPiece);
            if (_hammer.Armed)
            {
                _hammer.Armed = false;
                _pressed = null;
                if (_session.TrySmash(cell)) _boosters.TryUse(_game.Hammer, Reason);
            }
            else if (Matcher.CanFire(board, cell)) _selected = null; // once it is let go
            else if (_selected is { } s && s.IsAdjacent(cell)) Swap(s, cell);
            else if (_selected != cell && board.Top(cell) is { State: PieceState.Idle } p && p == board[cell] && board.CanSwap(cell))
            {
                (_selected, _selectedPiece, _selectedFor) = (cell, p, 0);
                _sounds.Play(_game.Sounds.Select);
                _haptics.Play(Haptic.Tick);
            }
            else _selected = null;
        }

        // The same cell twice = a tap on a bonus.
        void Swap(Cell a, Cell b)
        {
            _selected = _pressed = null;
            if (!_session.TryMove(a, b)) return;
            if (a != b) _sounds.Play(_game.Sounds.Swap);
            if (_lesson is not { } shown) return;
            _story.MarkSeen(shown.Id);
            StopTeaching();
        }

        void OnDestroy()
        {
            RemoveCheats();
            OnDemandRendering.renderFrameInterval = 1;
            if (_windows != null) _windows.BackPressed -= GoBack;
            if (_story == null) return;
            _story.StopTeaching();
            _story.SetTales();
        }
    }
}
