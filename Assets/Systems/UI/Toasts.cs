using System.Collections.Generic;
using PrimeTween;
using TMPro;
using UnityEngine;

namespace Gamebox.UI
{
    // Short messages at the top of the screen, one after another.
    public class Toasts : MonoBehaviour
    {
        [SerializeField] RectTransform _toast;
        [SerializeField] TMP_Text _text;
        [SerializeField] float _slide = 0.3f, _stay = 1.6f, _hidden = 260, _shown = -40; // seconds; places above and below the top edge

        readonly Queue<string> _waiting = new();
        bool _busy;

        public bool IsHeld { get; set; } // while something is shown that they must not cover: they come after it, and one that is there goes

        public async void Show(string text)
        {
            _waiting.Enqueue(text);
            if (_busy) return;
            _busy = true;
            while (_waiting.Count > 0)
            {
                if (IsHeld)
                {
                    _toast.gameObject.SetActive(false); // above a camera hole it would look out
                    await Tween.Delay(_slide, useUnscaledTime: true);
                    if (this == null) return;
                    continue;
                }
                string next = _waiting.Dequeue();
                _text.text = next;
                _toast.anchoredPosition = new Vector2(_toast.anchoredPosition.x, _hidden);
                _toast.gameObject.SetActive(true);
                await Tween.UIAnchoredPositionY(_toast, _hidden, _shown, _slide, Ease.OutBack, useUnscaledTime: true);
                for (float left = _stay; left > 0 && !IsHeld; left -= Time.unscaledDeltaTime)
                {
                    await Awaitable.NextFrameAsync();
                    if (this == null) return;
                }
                await Tween.UIAnchoredPositionY(_toast, _hidden, _slide, Ease.InQuad, useUnscaledTime: true);
                if (this == null) return;
            }
            _toast.gameObject.SetActive(false);
            _busy = false;
        }
    }
}
