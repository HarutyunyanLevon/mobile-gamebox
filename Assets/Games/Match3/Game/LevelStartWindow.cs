using Gamebox.Match3.Rules;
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
        Progress _progress;

        public bool Play { get; private set; }

        public void Setup(Match3Asset game, Progress progress, Level level, int best)
        {
            (_game, _progress) = (game, progress);
            _title.text = level.Name;
            _goals.text = LevelText.Goals(level);
            _best.text = best > 0 ? $"Best score: {best}" : "";
            _byTime.SetIsOnWithoutNotify(progress.Limit == Limit.Time);
            _byMoves.SetIsOnWithoutNotify(progress.Limit == Limit.Moves);
            _byMoves.onValueChanged.AddListener(moves => { progress.Limit = moves ? Limit.Moves : Limit.Time; ShowRange(); });
            _slider.onValueChanged.AddListener(Pick);
            _play.onClick.AddListener(() => { Play = true; Close(); });
            ShowRange();
        }

        bool ByMoves => _progress.Limit == Limit.Moves;
        Match3Asset.LimitRange Range => ByMoves ? _game.Moves : _game.Seconds;

        void ShowRange()
        {
            // Read first: a new maximum clamps the slider's old value and calls Pick.
            int step = ((ByMoves ? _progress.Moves : _progress.Seconds) - Range.Min) / Range.Step;
            _slider.wholeNumbers = true;
            _slider.minValue = 0;
            _slider.maxValue = (Range.Max - Range.Min) / Range.Step;
            _slider.SetValueWithoutNotify(step);
            Pick(_slider.value);
        }

        void Pick(float step)
        {
            int value = Range.Min + (int)step * Range.Step;
            if (ByMoves) _progress.Moves = value;
            else _progress.Seconds = value;
            _value.text = ByMoves ? $"{value} moves" : $"{value} seconds";
        }
    }
}
