using Gamebox.Core;
using Gamebox.Match3.Rules;
using Gamebox.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Match3
{
    // Before a level: its goals, and time or moves with how many.
    public class LevelStartWindow : UI.Window
    {
        [SerializeField] TMP_Text _title, _goals, _best, _value;
        [SerializeField] Toggle _byTime, _byMoves;
        [SerializeField] Slider _slider;
        [SerializeField] Button _play;

        Match3Asset _game;
        Match3State _state;

        public bool Play { get; private set; }

        public void Setup(Match3Asset game, Match3State state, Level level, int best)
        {
            (_game, _state) = (game, state);
            _title.text = level.Name;
            _goals.text = LevelText.Goals(level, game.Words);
            _best.text = best > 0 ? string.Format(game.Words.BestScore, best) : "";
            _byTime.SetIsOnWithoutNotify(state.Limit == Limit.Time);
            _byMoves.SetIsOnWithoutNotify(state.Limit == Limit.Moves);
            _byMoves.onValueChanged.AddListener(moves => { state.Limit = moves ? Limit.Moves : Limit.Time; ShowRange(); });
            _slider.onValueChanged.AddListener(Pick);
            _play.Bind(() => { Play = true; Close(); });
            ShowRange();
        }

        bool ByMoves => _state.Limit == Limit.Moves;
        Match3Asset.LimitRange Range => ByMoves ? _game.Moves : _game.Seconds;

        void ShowRange()
        {
            foreach (var toggle in new[] { _byTime, _byMoves }) toggle.GetComponentInChildren<ThemedText>().Role = toggle.isOn ? TextRole.Tile : TextRole.Groove;
            // Read first: a new maximum clamps the slider's old value and calls Pick.
            int step = ((ByMoves ? _state.Moves : _state.Seconds) - Range.Min) / Range.Step;
            _slider.wholeNumbers = true;
            _slider.minValue = 0;
            _slider.maxValue = (Range.Max - Range.Min) / Range.Step;
            _slider.SetValueWithoutNotify(step);
            Pick(_slider.value);
        }

        void Pick(float step)
        {
            int value = Range.Min + (int)step * Range.Step;
            if (ByMoves) _state.Moves = value;
            else _state.Seconds = value;
            _value.text = ByMoves ? string.Format(_game.Words.Moves, value) : string.Format(_game.Words.Seconds, value);
        }
    }
}
