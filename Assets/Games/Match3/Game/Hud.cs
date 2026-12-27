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
        [SerializeField] float _barSpeed = 12, _countSpeed = 10, _beat = 0.18f; // speeds are parts of the way per second
        [SerializeField] float _slowestCount = 60; // points per second
        [SerializeField] float _comboSmall = 0.65f, _comboBounce = 0.4f, _comboFade = 0.4f;

        readonly List<GoalView> _goals = new();
        Match3Asset _game;
        GameSession _session;
        float _bar, _shownScore, _comboAge, _comboQuiet, _moveAge;
        int _chain, _moves;
        int _scoreText = -1, _limitText = -1, _comboText = -1; // the numbers the texts show

        public void Show(GameSession session, Match3Asset game)
        {
            (_session, _game) = (session, game);
            (_bar, _shownScore, _chain, _comboQuiet, _moves, _moveAge) = (1, 0, 0, 0, session.MovesLeft, 1);
            foreach (var goal in _goals) Destroy(goal.gameObject);
            _goals.Clear();
            foreach (var (type, _) in session.GoalsLeft)
            {
                var view = Instantiate(_goal, _goal.transform.parent);
                view.Setup(game.Look, type);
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
            if (_comboQuiet >= _comboFade) _chain = 0;
        }

        // Once per frame.
        public void Refresh(float dt)
        {
            Fit();
            bool timed = _session.Limit == Limit.Time;
            _limitName.text = timed ? "TIME" : "MOVES";
            float left = timed ? _session.TimeLeft : _session.MovesLeft;
            (_moves, _moveAge) = (_session.MovesLeft, _moves == _session.MovesLeft ? _moveAge + dt : 0);

            _shownScore = Mathf.MoveTowards(_shownScore, _session.Score, Mathf.Max(_slowestCount, (_session.Score - _shownScore) * _countSpeed) * dt);
            Write(_score, "{0}", Mathf.CeilToInt(_shownScore), ref _scoreText);

            bool hurry = left <= (timed ? _game.HurrySeconds : _game.HurryMoves);
            float beat = !hurry ? 0 : timed ? left % 1 : Mathf.Max(0, 1 - 2 * _moveAge); // jumps to 1 when the number changes
            Write(_limit, "{0}", Mathf.CeilToInt(left), ref _limitText);
            _limit.color = hurry ? _game.HurryText : Color.white;
            _limit.transform.localScale = Vector3.one * (1 + _beat * beat * beat);
            _bar += (Mathf.Clamp01(left / (timed ? _session.Time : _session.Moves)) - _bar) * Mathf.Min(1, dt * _barSpeed); // a move takes a whole bite off the bar
            _fill.anchorMax = new Vector2(_bar, 1);
            _calm.SetActive(!hurry);
            _hurry.SetActive(hurry);

            for (int i = 0; i < _goals.Count; i++) _goals[i].Show(_session.LeftOf(i));

            _reshuffling.SetActive(_session.Sim.Reshuffling && !_session.IsOver);
            _combo.enabled = _chain > 1;
            if (_chain <= 1) return;
            float heat = Mathf.Clamp01((_chain - 2f) / Mathf.Max(1, _game.Config.Config.MaxMultiplier - 2));
            Write(_combo, "x{0}", _chain, ref _comboText);
            _combo.color = _game.Combo.Evaluate(heat);
            _combo.alpha = 1 - _comboQuiet / _comboFade;
            _combo.transform.localScale = Vector3.one * (Mathf.Lerp(_comboSmall, 1, heat) * _game.Look.Bounce(_comboAge, _comboBounce));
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
