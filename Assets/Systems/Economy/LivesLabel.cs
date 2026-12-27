using System;
using TMPro;
using UnityEngine;
using VContainer;

namespace Gamebox.Economy
{
    public class LivesLabel : MonoBehaviour
    {
        [SerializeField] TMP_Text _count, _next;

        const int Full = -1;

        Lives _lives;
        int _shownCount = -1, _shownNext = -2; // nothing yet

        [Inject] public void Construct(Lives lives) => _lives = lives;

        void Update()
        {
            int count = _lives.Count;
            if (count != _shownCount) _count.SetText("{0}", _shownCount = count);
            if (!_lives.IsFull) SetTime(_next, _lives.Next, ref _shownNext);
            else if (_shownNext != Full)
            {
                _shownNext = Full;
                _next.SetText("Full");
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
