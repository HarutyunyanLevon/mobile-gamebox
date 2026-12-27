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

        public void Show(GameSession session, Match3Asset game)
        {
            (_session, _game) = (session, game);
            (_bar, _shownScore, _chain, _comboQuiet, _moves, _moveAge) = (1, 0, 0, 0, session.MovesLeft, 1);
            foreach (var goal in _goals) Destroy(goal.gameObject);
            _goals.Clear();
            foreach (var (type, _) in session.GoalsLeft)
            {
                var view = Instantiate(_goal, _goal.transform.parent);
                view.Setup(game.Look, type, session.Sim.Types["gem"]);
                _goals.Add(view);
            }
            Refresh(0);
        }

        // On the screen, or null if this piece counts for no open goal.
        public Vector2? GoalPlace(PieceType type)
        {
            int i = 0;
            foreach (var (goal, _) in _session.GoalsLeft)
                if (_goals[i++] is { IsOpen: true } view && goal.Id == type.Id) return view.Middle;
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
            bool timed = _session.Limit == Limit.Time;
            _limitName.text = timed ? "TIME" : "MOVES";
            float left = timed ? _session.TimeLeft : _session.MovesLeft;
            (_moves, _moveAge) = (_session.MovesLeft, _moves == _session.MovesLeft ? _moveAge + dt : 0);

            _shownScore = Mathf.MoveTowards(_shownScore, _session.Score, Mathf.Max(_slowestCount, (_session.Score - _shownScore) * _countSpeed) * dt);
            _score.SetText("{0}", Mathf.Ceil(_shownScore));

            bool hurry = left <= (timed ? _game.HurrySeconds : _game.HurryMoves);
            float beat = !hurry ? 0 : timed ? left % 1 : Mathf.Max(0, 1 - 2 * _moveAge); // jumps to 1 when the number changes
            _limit.SetText("{0}", Mathf.Ceil(left));
            _limit.color = hurry ? _game.HurryText : Color.white;
            _limit.transform.localScale = Vector3.one * (1 + _beat * beat * beat);
            _bar += (Mathf.Clamp01(left / (timed ? _session.Time : _session.Moves)) - _bar) * Mathf.Min(1, dt * _barSpeed); // a move takes a whole bite off the bar
            _fill.anchorMax = new Vector2(_bar, 1);
            _calm.SetActive(!hurry);
            _hurry.SetActive(hurry);

            int i = 0;
            foreach (var (_, wanted) in _session.GoalsLeft) _goals[i++].Show(wanted);

            _reshuffling.SetActive(_session.Sim.Reshuffling && !_session.IsOver);
            _combo.enabled = _chain > 1;
            if (_chain <= 1) return;
            float heat = Mathf.Clamp01((_chain - 2f) / Mathf.Max(1, _game.Config.Config.MaxMultiplier - 2));
            _combo.SetText("x{0}", _chain);
            _combo.color = _game.Combo.Evaluate(heat);
            _combo.alpha = 1 - _comboQuiet / _comboFade;
            _combo.transform.localScale = Vector3.one * (Mathf.Lerp(_comboSmall, 1, heat) * _game.Look.Bounce(_comboAge, _comboBounce));
        }
    }
}
