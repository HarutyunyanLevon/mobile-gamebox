using Gamebox.Hidden.Rules;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Hidden
{
    // Over the scene: the passengers, or the clock of a rush hour. Below them the combo. The talk is under the wishes.
    public class TopBar : MonoBehaviour
    {
        [SerializeField] PassengerView[] _passengers;
        [Header("Rush hour")]
        [SerializeField] GameObject _rush;
        [SerializeField] TMP_Text _time, _finds;
        [Header("Combo")]
        [SerializeField] GameObject _combo;
        [SerializeField] RectTransform _fill;
        [SerializeField] TMP_Text _multiplier, _points;
        [Header("Talk")]
        [SerializeField] GameObject _talk;
        [SerializeField] Image _face;
        [SerializeField] TMP_Text _text, _progress; // the progress shows while nobody talks

        HiddenAsset _asset;
        Visit _visit;
        (string Who, string Text)? _kept; // stays until another comes, for lessons
        float _talkLeft;
        int _shownCombo, _shownPoints, _shownTime, _shownFinds;

        public void Setup(HiddenAsset asset) => _asset = asset;

        public void Begin(Visit visit)
        {
            (_visit, _kept, _talkLeft) = (visit, null, 0);
            (_shownCombo, _shownPoints, _shownTime, _shownFinds) = (-1, -1, -1, -1);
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

        // The passengers know the text by name; seconds 0 = as long as nothing else is said.
        public void Say(string passenger, string text, float seconds)
        {
            if (seconds <= 0) _kept = (passenger, text);
            else _talkLeft = seconds;
            Write(passenger, text);
            int who = _visit.Passengers.IndexOf(passenger);
            if (!_visit.Rush && who >= 0) _passengers[who].Nod();
            ShowTalk();
        }

        void Write(string passenger, string text) => (_text.text, _face.sprite) = (text, _asset.Words.Of(passenger).Portrait);

        public void StopKeeping() { if (_kept != null) { _kept = null; ShowTalk(); } }

        void ShowTalk()
        {
            bool talks = _talkLeft > 0 || _kept != null;
            _talk.SetActive(talks);
            _progress.gameObject.SetActive(!talks && !_visit.Rush);
        }

        public void Tick(HiddenGame game)
        {
            if (_talkLeft > 0 && (_talkLeft -= Time.deltaTime) <= 0)
            {
                if (_kept is { } kept) Write(kept.Who, kept.Text);
                ShowTalk();
            }
            _fill.SetPart(game.ComboBar);
            if (_visit.Combo != _shownCombo) _multiplier.SetText("x{0}", Mathf.Max(1, _shownCombo = _visit.Combo));
            if (_visit.Points != _shownPoints) _points.SetText("{0}", _shownPoints = _visit.Points);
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
            }
            if (_visit.Finds != _shownFinds) _finds.SetText("{0}", _shownFinds = _visit.Finds);
        }
    }
}
