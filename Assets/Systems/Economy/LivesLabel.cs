using System;
using TMPro;
using UnityEngine;
using VContainer;

namespace Gamebox.Economy
{
    public class LivesLabel : MonoBehaviour
    {
        [SerializeField] TMP_Text _count, _next;

        Lives _lives;

        [Inject] public void Construct(Lives lives) => _lives = lives;

        void Update()
        {
            _count.SetText("{0}", _lives.Count);
            if (_lives.IsFull) _next.SetText("Full");
            else SetTime(_next, _lives.Next);
        }

        internal static void SetTime(TMP_Text text, TimeSpan left)
        {
            int seconds = (int)Math.Ceiling(left.TotalSeconds);
            text.SetText("{0:00}:{1:00}", (float)(seconds / 60), (float)(seconds % 60));
        }
    }
}
