using System.Collections.Generic;
using Gamebox.Match3.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Match3
{
    // Above the board: score, combo, time or moves left and their bar, goals. Moves in game time.
    public class Hud : MonoBehaviour
    {
        [SerializeField] TMP_Text _score, _limitName, _limit, _combo;
        [SerializeField] RectTransform _top; // all that is above the board, with its pivot at the bottom
        [SerializeField] RectTransform _fill;
        [SerializeField] GameObject _calm, _hurry; // the bar's two colours
        [SerializeField] GoalView _goal; // copied for each goal
        [SerializeField] GameObject _reshuffling;

        readonly List<GoalView> _goals = new();
        Match3Asset _game;
        GameSession _session;
        float _bar, _shownScore, _comboAge, _comboQuiet, _moveAge;
        int _chain, _moves;
        int _scoreText = -1, _limitText = -1, _comboText = -1; // the numbers the texts show

        // Seconds since the last tick or move once there are few left, else null.
        public float? Hurry { get; private set; }

        HudAsset Look => _game.Hud;

        public void Show(GameSession session, Match3Asset game)
        {
            (_session, _game) = (session, game);
            (_bar, _shownScore, _chain, _comboQuiet, _moves, _moveAge) = (1, 0, 0, 0, session.MovesLeft, 1);
            foreach (var goal in _goals) Destroy(goal.gameObject);
            _goals.Clear();
            foreach (var (type, _) in session.GoalsLeft)
            {
                var view = Instantiate(_goal, _goal.transform.parent);
                view.Setup(game.Look, game.Hud, type);
                _goals.Add(view);
            }
            Refresh(0);
        }

        // On the screen, or null if this piece counts for no open goal.
        public Vector2? GoalPlace(PieceType type)
        {
            for (int i = 0; i < _goals.Count; i++)
                if (_goals[i].IsOpen && _session.Level.Goals[i].Type.Id == type.Id) return _goals[i].Middle;
            return null;
        }

        // Call after each simulation step; its events are gone after the next one.
        public void Step(float dt)
        {
            _comboAge += dt;
            _comboQuiet = _session.Sim.Chain > 0 ? 0 : _comboQuiet + dt;
            foreach (var e in _session.Sim.Events)
                if (e is Matched { Chain: > 1 } m) (_chain, _comboAge) = (m.Chain, 0);
            if (_comboQuiet >= Look.ComboFadeTime) _chain = 0;
        }

        // Once per frame.
        public void Refresh(float dt)
        {
            Fit();
            bool timed = _session.Limit == Limit.Time;
            _limitName.text = timed ? _game.Words.TimeLeft : _game.Words.MovesLeft;
            float left = timed ? _session.TimeLeft : _session.MovesLeft;
            (_moves, _moveAge) = (_session.MovesLeft, _moves == _session.MovesLeft ? _moveAge + dt : 0);

            _shownScore = Mathf.MoveTowards(_shownScore, _session.Score, Mathf.Max(Look.SlowestCount, (_session.Score - _shownScore) * Look.CountSpeed) * dt);
            Write(_score, "{0}", Mathf.CeilToInt(_shownScore), ref _scoreText);

            bool hurry = left <= (timed ? Look.HurrySeconds : Look.HurryMoves);
            Hurry = !hurry || left <= 0 ? null : timed ? 1 - left % 1 : _moveAge;
            Write(_limit, "{0}", Mathf.CeilToInt(left), ref _limitText);
            _limit.color = hurry ? Look.HurryText : Color.white;
            _limit.transform.localScale = Vector3.one * (Hurry is { } since ? Look.Beat.Evaluate(since / Look.BeatTime) : 1);
            _bar += (Mathf.Clamp01(left / (timed ? _session.Time : _session.Moves)) - _bar) * Mathf.Min(1, dt * Look.BarSpeed); // a move takes a whole bite off the bar
            _fill.anchorMax = new Vector2(_bar, 1);
            _calm.SetActive(!hurry);
            _hurry.SetActive(hurry);

            for (int i = 0; i < _goals.Count; i++) _goals[i].Show(_session.LeftOf(i));

            _reshuffling.SetActive(_session.Sim.Reshuffling && !_session.IsOver);
            _combo.enabled = _chain > 1;
            if (_chain <= 1) return;
            float heat = Mathf.Clamp01((_chain - 2f) / Mathf.Max(1, _game.Score.Rules.MaxMultiplier - 2));
            Write(_combo, "x{0}", _chain, ref _comboText);
            _combo.color = Look.Combo.Evaluate(heat);
            _combo.alpha = Look.ComboFade.Evaluate(_comboQuiet / Look.ComboFadeTime);
            _combo.transform.localScale = Vector3.one * (Look.ComboSize.Evaluate(heat) * Look.ComboPop.Evaluate(_comboAge / Look.ComboPopTime));
        }

        // Shrinks towards the board where a camera hole leaves too little room. A SafeArea would move it onto the board.
        void Fit()
        {
            var screen = ((RectTransform)transform).rect;
            float room = screen.yMin + screen.height * Screen.safeArea.yMax / Screen.height - _top.localPosition.y;
            float scale = Mathf.Min(1, room / _top.rect.height);
            if (_top.localScale.x != scale) _top.localScale = Vector3.one * scale;
        }

        // SetText builds the text anew even if it is the same.
        static void Write(TMP_Text text, string format, int number, ref int shown)
        {
            if (number == shown) return;
            shown = number;
            text.SetText(format, number);
        }
    }
}
