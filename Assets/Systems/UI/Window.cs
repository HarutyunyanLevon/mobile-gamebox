using System;
using System.Threading.Tasks;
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
        [SerializeField] float _time = 0.35f, _drop = 160, _overshoot = 1.3f; // pops in from this far above

        readonly TaskCompletionSource<bool> _closed = new();
        CanvasGroup _group;
        bool _closing;

        internal Action Clicked;
        internal Task Closed => _closed.Task;

        internal void Open()
        {
            _group = GetComponent<CanvasGroup>();
            if (_close != null) _close.onClick.AddListener(Close);
            foreach (var button in GetComponentsInChildren<Button>(true)) button.onClick.AddListener(() => Clicked?.Invoke());
            _group.alpha = 0;
            var home = _panel.anchoredPosition;
            Tween.Alpha(_group, 1, _time / 2, useUnscaledTime: true);
            Tween.UIAnchoredPosition(_panel, home + new Vector2(0, _drop), home, _time, Easing.Overshoot(_overshoot), useUnscaledTime: true);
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
            await Tween.Alpha(_group, 0, _time / 2, useUnscaledTime: true);
            if (this != null) Destroy(gameObject);
        }

        // Also when its scene goes away, so that nobody waits forever.
        protected virtual void OnDestroy() => _closed.TrySetResult(true);
    }
}
