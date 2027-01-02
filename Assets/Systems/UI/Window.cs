using System.Threading.Tasks;
using Gamebox.Core;
using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace Gamebox.UI
{
    // Base of all windows. Its prefab is an Addressable with the class name as its address.
    // Whoever opens it awaits it and then reads the choice from its fields.
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class Window : MonoBehaviour
    {
        [SerializeField] RectTransform _panel;
        [SerializeField] Button _close; // optional

        readonly TaskCompletionSource<bool> _closed = new();
        CanvasGroup _group;
        float _fade; // seconds
        bool _closing;

        internal string Chosen; // the button pressed last
        internal Task Closed => _closed.Task;

        // calm = with less motion
        internal void Open(WindowMotion motion, bool calm)
        {
            _group = GetComponent<CanvasGroup>();
            _fade = motion.Time / 2;
            if (_close != null) _close.Bind(Close);
            _group.alpha = 0;
            var home = _panel.anchoredPosition;
            Tween.Alpha(_group, 1, _fade, useUnscaledTime: true);
            if (motion.Offset != Vector2.zero) Tween.UIAnchoredPosition(_panel, home + motion.Offset, home, motion.Time, motion.Curve, useUnscaledTime: true);
            if (motion.Scale != 1 && !calm) Tween.Scale(_panel, motion.Scale, 1, motion.Time, motion.Curve, useUnscaledTime: true);
            if (motion.Tilt != 0 && !calm) Tween.LocalRotation(_panel, new Vector3(0, 0, motion.Tilt), Vector3.zero, motion.Time, motion.Curve, useUnscaledTime: true);
            OnOpen();
        }

        protected virtual void OnOpen() { }

        // The Android back button. A window that needs an answer overrides it.
        public virtual void Back() => Close();

        public async void Close()
        {
            if (_closing) return;
            _closing = true;
            _group.interactable = false;
            await Tween.Alpha(_group, 0, _fade, useUnscaledTime: true);
            if (this != null) Destroy(gameObject);
        }

        // Also when its scene goes away, so that nobody waits forever.
        protected virtual void OnDestroy() => _closed.TrySetResult(true);
    }
}
