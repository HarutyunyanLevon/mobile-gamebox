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
        Transform _box;
        Vector3 _boxHome;

        void Awake() => (_box, _boxHome) = (_text.transform.parent, _text.transform.parent.localPosition);

        // Without a text there is only the hand. All places are in screen pixels. textAt = where the text does not hide what it is about.
        public void Show(string text, Vector2 from, Vector2 to, Vector2? textAt = null)
        {
            Stop();
            if (textAt is { } at) _box.position = at;
            else _box.localPosition = _boxHome;
            _text.text = text;
            _box.gameObject.SetActive(!string.IsNullOrEmpty(text));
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
