using PrimeTween;
using TMPro;
using UnityEngine;

namespace Gamebox.Meta
{
    // Shows what to do: a text and a hand that moves from one place on the screen to another. It never blocks a touch.
    public class TutorialOverlay : MonoBehaviour
    {
        [SerializeField] CanvasGroup _group;
        [SerializeField] TMP_Text _text;
        [SerializeField] RectTransform _hand;
        [SerializeField] float _fade = 0.25f, _move = 0.8f, _rest = 0.4f;

        Sequence _loop;

        // from and to are in screen pixels.
        public void Show(string text, Vector2 from, Vector2 to)
        {
            Stop();
            _text.text = text;
            Tween.Alpha(_group, 1, _fade, useUnscaledTime: true);
            _hand.position = from;
            _loop = Sequence.Create(-1, useUnscaledTime: true)
                .Chain(Tween.Position(_hand, from, to, _move, Ease.InOutQuad, useUnscaledTime: true))
                .ChainDelay(_rest);
        }

        public void Hide()
        {
            Stop();
            if (_group.alpha > 0) Tween.Alpha(_group, 0, _fade, useUnscaledTime: true);
        }

        void Stop() { if (_loop.isAlive) _loop.Stop(); }
        void OnDestroy() => Stop();
    }
}
