using System;
using Gamebox.Hidden.Rules;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Gamebox.Hidden
{
    // The play area: an invisible graphic between the bars that takes the fingers, so one that starts on a bar moves nothing.
    public class ScenePointer : Graphic, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler, IScrollHandler
    {
        public const float UnitsPerDp = 3; // of the canvas: 1080 for 360 dp

        [SerializeField] float _wheelStep = 1.15f; // zoom for one step of the mouse wheel

        PanZoom _view;
        Fingers _fingers;

        public event Action Resized, Touched;
        public event Action<System.Numerics.Vector2> Tapped; // dp in the play area

        public Vector2 Size => rectTransform.rect.size / UnitsPerDp;
        public bool IsDragging => _fingers is { IsDragging: true };

        public void Use(HiddenConfig config, PanZoom view) => (_view, _fingers) = (view, new Fingers(config, view));
        public void Cancel() => _fingers?.Cancel();

        public void OnPointerDown(PointerEventData e)
        {
            if (_fingers == null || e.button != PointerEventData.InputButton.Left) return;
            Touched?.Invoke();
            _fingers.Down(e.pointerId, PlaceOf(e), Time.unscaledTime);
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false; // Fingers has its own
        public void OnDrag(PointerEventData e) => _fingers?.Move(e.pointerId, PlaceOf(e), Time.unscaledTime);

        public void OnPointerUp(PointerEventData e)
        {
            if (_fingers == null) return;
            var at = PlaceOf(e);
            if (_fingers.Up(e.pointerId, at, Time.unscaledTime)) Tapped?.Invoke(at);
        }

        public void OnScroll(PointerEventData e)
        {
            var at = PlaceOf(e);
            _view?.Pinch(at, at, Mathf.Pow(_wheelStep, Mathf.Clamp(e.scrollDelta.y, -1, 1)));
        }

        System.Numerics.Vector2 PlaceOf(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, e.pressEventCamera, out var local);
            var area = rectTransform.rect;
            return new((local.x - area.xMin) / UnitsPerDp, (area.yMax - local.y) / UnitsPerDp);
        }

        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            Resized?.Invoke();
        }

        protected override void OnPopulateMesh(VertexHelper mesh) => mesh.Clear();
    }
}
