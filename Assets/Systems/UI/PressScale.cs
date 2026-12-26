using PrimeTween;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Gamebox.UI
{
    // A button that squashes a little under the finger.
    public class PressScale : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] float _scale = 0.93f, _time = 0.08f, _back = 0.25f;

        public void OnPointerDown(PointerEventData _) => Tween.Scale(transform, _scale, _time, useUnscaledTime: true);
        public void OnPointerUp(PointerEventData _) => Tween.Scale(transform, 1, _back, Ease.OutBack, useUnscaledTime: true);
    }
}
