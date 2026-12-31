using System.Collections.Generic;
using UnityEngine;

namespace Gamebox.Economy
{
    // Where on the screen each item is counted, so that a reward can fly there. A label is in it while it is switched on.
    public class Counters
    {
        readonly List<(string Item, RectTransform At)> _all = new();

        public void Add(ItemAsset item, Component at)
        {
            Remove(at);
            _all.Add((item.Id, (RectTransform)at.transform));
        }

        public void Remove(Component at) => _all.RemoveAll(c => c.At == at.transform);

        // The middle of the newest one, in pixels of the screen. Null = nothing on the screen counts it.
        public Vector2? PlaceOf(ItemAsset item)
        {
            var at = _all.FindLast(c => c.Item == item.Id).At;
            return at == null ? null : PlaceOf(at);
        }

        public static Vector2 PlaceOf(RectTransform at)
        {
            var canvas = at.GetComponentInParent<Canvas>().rootCanvas;
            return RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, at.TransformPoint(at.rect.center));
        }
    }
}
