using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gamebox.Economy
{
    // Where on the screen each item is counted, so that a reward can fly there, and how many of it still fly. A label is in it while it is switched on.
    public class Counters
    {
        readonly List<(string Item, RectTransform At)> _all = new();
        readonly Dictionary<string, int> _flying = new(); // the player owns them already, no label shows them yet

        public event Action<ItemAsset> TookOff, Landed;

        public void Add(ItemAsset item, Component at)
        {
            Remove(at);
            _all.Add((item.Id, (RectTransform)at.transform));
        }

        public void Remove(Component at) => _all.RemoveAll(c => c.At == at.transform);

        // What a label shows of what the player owns: what flies comes later, but it never goes back below what it showed before. shown = what it shows now, int.MaxValue = nothing yet.
        public int Shown(ItemAsset item, int owned, int shown) => Math.Max(Math.Min(shown, owned), owned - _flying.GetValueOrDefault(item.Id));

        // count of them in some pictures. Each picture that lands calls what this returns: it takes its share out of the air, the last one the rest.
        public Action TakeOff(ItemAsset item, int count, int pictures)
        {
            Fly(item, count, TookOff);
            return () =>
            {
                int share = count / pictures--;
                count -= share;
                Fly(item, -share, Landed);
            };
        }

        void Fly(ItemAsset item, int by, Action<ItemAsset> happened)
        {
            _flying[item.Id] = _flying.GetValueOrDefault(item.Id) + by;
            happened?.Invoke(item);
        }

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
