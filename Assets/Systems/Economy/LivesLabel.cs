using System;
using Gamebox.Plain;
using TMPro;
using UnityEngine;
using VContainer;

namespace Gamebox.Economy
{
    // How many lives there are, or of another refill, and when the next one comes.
    public class LivesLabel : MonoBehaviour
    {
        const int Full = -1;

        [SerializeField] TMP_Text _count, _next;
        [SerializeField, Tooltip("Empty = the lives")] RefillAsset _refill;

        Counters _counters;
        IRefill _lives;
        int _shownCount = int.MaxValue, _shownNext = -2; // nothing yet

        [Inject]
        public void Construct(Refills refills, EconomyAsset config, Counters counters)
        {
            if (_refill == null) _refill = config.Lives;
            (_lives, _counters) = (refills.Of(_refill), counters);
            if (isActiveAndEnabled) OnEnable();
        }

        void OnEnable()
        {
            _shownCount = int.MaxValue;
            _counters?.Add(_refill.Item, this);
        }

        void OnDisable() => _counters?.Remove(this);

        void Update()
        {
            int count = _counters.Shown(_refill.Item, _lives.Count, _shownCount);
            if (count != _shownCount) _count.SetText("{0}", _shownCount = count);
            if (!_lives.IsFull) SetTime(_next, _lives.Next, ref _shownNext);
            else if (_shownNext != Full)
            {
                _shownNext = Full;
                _next.SetText(_refill.Full);
            }
        }

        // For every frame: TMP builds the text anew with each SetText, so only when the second changes. shown = the seconds on it, below 0 = none.
        public static void SetTime(TMP_Text text, TimeSpan left, ref int shown)
        {
            int seconds = (int)Math.Ceiling(left.TotalSeconds);
            if (seconds == shown) return;
            shown = seconds;
            text.SetText("{0:00}:{1:00}", (float)(seconds / 60), (float)(seconds % 60));
        }
    }
}
