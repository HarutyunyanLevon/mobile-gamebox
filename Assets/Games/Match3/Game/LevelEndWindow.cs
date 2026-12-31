using Gamebox.Core;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.Match3
{
    // After a level that was not lost.
    public class LevelEndWindow : UI.Window
    {
        [SerializeField] TMP_Text _title, _score, _best;
        [SerializeField] Transform[] _crown; // bonus candies that pop up on the top edge after a win
        [SerializeField] Button _next, _again;
        [SerializeField] float _delay = 0.25f, _step = 0.15f, _pop = 0.4f, _count = 0.8f;

        public bool Next { get; private set; }
        public bool Again { get; private set; }

        public void Setup(string title, string scoreText, bool won, int score, bool isBest, bool hasNext)
        {
            _title.text = title;
            _best.gameObject.SetActive(isBest);
            _next.gameObject.SetActive(hasNext);
            _next.Bind(() => { Next = true; Close(); });
            _again.Bind(() => { Again = true; Close(); });
            Tween.Custom(_score, 0, score, _count, (text, value) => text.SetText(scoreText, Mathf.Round(value)), startDelay: _delay, useUnscaledTime: true);
            for (int i = 0; i < _crown.Length; i++)
            {
                _crown[i].gameObject.SetActive(won);
                if (won) Tween.Scale(_crown[i], 0, 1, _pop, Ease.OutBack, startDelay: _delay + i * _step, useUnscaledTime: true);
            }
        }
    }
}
