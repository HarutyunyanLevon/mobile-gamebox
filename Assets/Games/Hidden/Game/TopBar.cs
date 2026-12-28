using System.Collections.Generic;
using Gamebox.Core;
using Gamebox.Hidden.Rules;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Hidden
{
    // Over the scene: the passengers, or the clock of a rush hour. Below them the combo and the way to the stars.
    // The talk is under the wishes.
    public class TopBar : MonoBehaviour
    {
        [SerializeField] PassengerView[] _passengers;
        [SerializeField] RectTransform _middle; // of the screen, or as near to it as the pause button lets it
        [SerializeField] float _leastMiddle = 612; // canvas units from the left
        [Header("Rush hour")]
        [SerializeField] GameObject _rush;
        [SerializeField] TMP_Text _time, _finds;
        [Header("Combo")]
        [SerializeField] GameObject _combo;
        [SerializeField] RectTransform _bar, _fill;
        [SerializeField] TMP_Text _multiplier;
        [SerializeField] float _barPart = 0.36f; // of the row, all of it in a rush hour
        [Header("Stars")]
        [SerializeField] GameObject _goal;
        [SerializeField] RectTransform _goalFill;
        [SerializeField] RectTransform[] _marks; // for 2 stars, for 3
        [SerializeField] TMP_Text _points;
        [SerializeField] Color _dim = new(0.5f, 0.4f, 0.7f, 1);
        [SerializeField] float _pop = 0.6f, _popTime = 0.5f;
        [Header("Talk")]
        [SerializeField] GameObject _talk;
        [SerializeField] Image _face;
        [SerializeField] TMP_Text _text, _progress; // the progress shows while nobody talks

        readonly Queue<(string Who, string Text, float Seconds)> _next = new();
        HiddenAsset _asset;
        Settings _settings;
        Visit _visit;
        (string Who, string Text)? _kept; // stays until another comes, for lessons
        float _talkLeft;
        int _shownCombo, _shownPoints, _shownTime, _shownFinds, _shownStars;
        float _shownBar, _counted; // they follow the game's

        HiddenLookAsset Look => _asset.Look;
        bool Calm => _settings.ReduceMotion;

        public void Setup(HiddenAsset asset, Settings settings) => (_asset, _settings) = (asset, settings);

        void OnRectTransformDimensionsChange()
        {
            if (_middle != null) _middle.anchoredPosition = new Vector2(Mathf.Max(0, _leastMiddle - ((RectTransform)transform).rect.width / 2), _middle.anchoredPosition.y);
        }

        public void Begin(Visit visit)
        {
            (_visit, _kept, _talkLeft) = (visit, null, 0);
            (_shownCombo, _shownPoints, _shownTime, _shownFinds, _shownStars) = (-1, -1, -1, -1, -1);
            (_shownBar, _counted) = (0, visit.Points);
            _next.Clear();
            Tween.StopAll(_time.transform);
            Tween.StopAll(_multiplier.transform);
            (_time.color, _time.transform.localScale, _multiplier.transform.localScale) = (Color.white, Vector3.one, Vector3.one);
            _goal.SetActive(!visit.Rush);
            _bar.anchorMax = new Vector2(visit.Rush ? 1 : _barPart, 0.5f);
            _rush.SetActive(visit.Rush);
            _combo.SetActive(!visit.Tutorial);
            for (int i = 0; i < _passengers.Length; i++)
            {
                bool here = !visit.Rush && i < visit.Passengers.Count;
                _passengers[i].gameObject.SetActive(here);
                if (here) _passengers[i].Show(_asset.Words.Of(visit.Passengers[i]).Portrait, visit.Wishes.FindAll(w => w.Owner == i).Count, visit.Wishes.FindAll(w => w.Owner == i && w.Found).Count);
            }
            ShowTalk();
        }

        public PassengerView Of(int passenger) => _visit.Rush ? null : _passengers[passenger];
        public Vector2 PlaceOf(int passenger) => _visit.Rush ? _finds.transform.position : _passengers[passenger].Middle;

        // The passengers know the text by name; seconds 0 = as long as nothing else is said. after = when the others have spoken.
        public void Say(string passenger, string text, float seconds, bool nods = true, bool after = false)
        {
            if (after && _talkLeft > 0)
            {
                _next.Enqueue((passenger, text, seconds));
                return;
            }
            if (seconds <= 0) _kept = (passenger, text);
            else _talkLeft = seconds;
            Write(passenger, text);
            int who = _visit.Passengers.IndexOf(passenger);
            if (nods && !_settings.ReduceMotion && !_visit.Rush && who >= 0) _passengers[who].Nod();
            ShowTalk();
        }

        void Write(string passenger, string text) => (_text.text, _face.sprite) = (text, _asset.Words.Of(passenger).Portrait);

        public void StopKeeping() { if (_kept != null) { _kept = null; ShowTalk(); } }

        void ShowTalk()
        {
            bool talks = _talkLeft > 0 || _kept != null;
            if (talks && !_talk.activeSelf && !Calm)
            {
                _talk.transform.localScale = Vector3.one * Look.LineFrom;
                Tween.Scale(_talk.transform, 1, Look.LinePop, Ease.OutBack);
            }
            _talk.SetActive(talks);
            _progress.gameObject.SetActive(!talks && !_visit.Rush);
        }

        public void Tick(HiddenGame game)
        {
            if (_talkLeft > 0 && (_talkLeft -= Time.deltaTime) <= 0)
            {
                if (_next.TryDequeue(out var next)) Say(next.Who, next.Text, next.Seconds);
                else if (_kept is { } kept) Write(kept.Who, kept.Text);
                ShowTalk();
            }
            _shownBar = Mathf.MoveTowards(_shownBar, game.ComboBar, Time.deltaTime / Look.ComboFill);
            _fill.SetPart(_shownBar);
            if (_visit.Combo != _shownCombo) ShowCombo();
            if (_shownPoints != _visit.Points && !_visit.Rush)
            {
                _counted = Mathf.MoveTowards(_counted, _visit.Points, Mathf.Max(Look.SlowestCount, (_visit.Points - _counted) * Look.CountSpeed) * Time.deltaTime);
                if (Mathf.CeilToInt(_counted) != _shownPoints) ShowPoints(game.Config, Mathf.CeilToInt(_counted));
            }
            if (!_visit.Rush)
            {
                if (_visit.Finds != _shownFinds) _progress.SetText("{0} of {1} found", _shownFinds = _visit.Finds, (float)_visit.Wishes.Count);
                return;
            }
            int left = Mathf.CeilToInt(game.RushLeft);
            if (left != _shownTime)
            {
                _shownTime = left;
                _time.SetText("{0}:{1:00}", (float)(left / 60), left % 60);
                if (left <= Look.HurrySeconds) BeatClock();
            }
            if (_visit.Finds != _shownFinds) _finds.SetText("{0}", _shownFinds = _visit.Finds);
        }

        // Also when the clock of a rush hour starts.
        public void BeatClock()
        {
            if (_visit.Rush && _shownTime <= Look.HurrySeconds) _time.color = Look.Hurry;
            if (Calm) return;
            Tween.StopAll(_time.transform);
            _time.transform.localScale = Vector3.one * (1 + Look.HurryPop);
            Tween.Scale(_time.transform, 1, Look.HurryPopTime, Ease.OutQuad);
        }

        public Color ColorOf(int combo) => Look.ComboColors[Mathf.Clamp(combo, 1, Look.ComboColors.Length) - 1];

        // One more pops, more each time. One less sinks in and comes back.
        void ShowCombo()
        {
            bool first = _shownCombo < 0, more = _visit.Combo > _shownCombo;
            _multiplier.SetText("x{0}", Mathf.Max(1, _shownCombo = _visit.Combo));
            _multiplier.color = ColorOf(_visit.Combo);
            if (first || Calm || (_visit.Combo == 1 && more)) return;
            var t = _multiplier.transform;
            Tween.StopAll(t);
            t.localScale = Vector3.one * (more ? 1 + Look.ComboPop + Look.ComboPopMore * _visit.Combo : Look.ComboSag);
            Tween.Scale(t, 1, Look.ComboPopTime, more ? Ease.OutQuad : Ease.OutBack);
        }

        // Everybody has everything: they jump one after another.
        public void Cheer()
        {
            for (int i = 0; i < _visit.Passengers.Count && !Calm; i++) _passengers[i].Cheer(Look.CheerAfter + i * Look.CheerEvery);
        }

        // The bar is full at the last star.
        void ShowPoints(HiddenConfig config, int points)
        {
            _points.SetText("{0}", _shownPoints = points);
            float most = Mathf.Max(1, config.StarPoints[^1]);
            _goalFill.SetPart(_shownPoints == 0 ? 0 : Mathf.Clamp(_shownPoints / most, 0.07f, 1)); // shorter than high, its round ends would be a sliver
            int stars = config.StarsFor(_shownPoints);
            for (int i = 0; i < _marks.Length && stars != _shownStars; i++)
            {
                int star = i + 2;
                _marks[i].gameObject.SetActive(star <= config.StarPoints.Length);
                if (star > config.StarPoints.Length) continue;
                float at = config.StarPoints[star - 1] / most;
                (_marks[i].anchorMin, _marks[i].anchorMax) = (new Vector2(at, 0.5f), new Vector2(at, 0.5f));
                foreach (var image in _marks[i].GetComponentsInChildren<Image>()) image.color = stars >= star ? Color.white : _dim;
                if (_shownStars >= 0 && _shownStars < star && stars >= star && !_settings.ReduceMotion) Tween.PunchScale(_marks[i], Vector3.one * _pop, _popTime, 5);
            }
            _shownStars = stars;
        }
    }
}
