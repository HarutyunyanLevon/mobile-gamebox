using System;
using System.Collections.Generic;
using Gamebox.Core;
using Gamebox.Hidden.Rules;
using Gamebox.UI;
using PrimeTween;
using UnityEngine;

namespace Gamebox.Hidden
{
    // What happens in the picture for a moment: a thing hops out in a flash, dust puffs. It is over the darkness.
    public class SceneEffects : MonoBehaviour
    {
        [SerializeField] HiddenLookAsset _look;
        [SerializeField] SpriteRenderer _plain, _light; // copied: a picture, and light behind or over it
        [SerializeField] ParticleSystem _grains;

        readonly Stack<SpriteRenderer> _freePlain = new(), _freeLight = new();
        Settings _settings;
        (SpriteRenderer Thing, SpriteRenderer Flash, SpriteRenderer Glow)? _hopping; // for a hint

        public void Use(Settings settings) => _settings = settings;

        // The thing leaves the picture: a short hop in a flash of light, then it is somebody else's.
        public void HopOut(LayerData layer, Sprite sprite, PanZoom view, Action then)
        {
            var (thing, flash, glow) = Raise(layer, sprite);
            flash.color = flash.color.Faded(_look.FlashAlpha);
            Tween.Alpha(flash, _look.FlashAlpha, 0, _look.FlashTime);
            Tween.Alpha(glow, 1, 0, _look.FlashTime + _look.HopTime);
            Burst(layer.Middle, _look.BurstCount, _look.BurstSpeed, view, _look.BurstColors);
            Tween.Scale(thing.transform, 1, _settings.ReduceMotion ? _look.CalmHop : _look.HopSize, _look.HopTime, _look.Hop).OnComplete(() =>
            {
                Free(thing, flash, glow);
                then();
            });
        }

        // A hint: the thing hops in its place, over whatever covers it, or the part that it is in.
        public void HopInPlace(LayerData layer, Sprite sprite, float size)
        {
            EndHop();
            _hopping = Raise(layer, sprite);
            var (thing, flash, glow) = _hopping.Value;
            glow.color = flash.color = flash.color.Faded(0); // it begins as it lies there
            Tween.Alpha(glow, 0, 1, _look.HintHopTime / 2, Ease.InOutSine, 2 * _look.HintHops, CycleMode.Yoyo);
            float half = _look.HintHopTime / 2;
            Tween.Alpha(flash, 0, _look.FlashAlpha / 2, half, Ease.InOutSine, 2 * _look.HintHops, CycleMode.Yoyo);
            Tween.Scale(thing.transform, 1, _settings.ReduceMotion ? _look.CalmHop : size, half, Ease.InOutSine, 2 * _look.HintHops, CycleMode.Yoyo).OnComplete(EndHop);
        }

        // Also when the thing is taken in the middle of it.
        public void EndHop()
        {
            if (_hopping is not { } h) return;
            _hopping = null;
            Tween.StopAll(h.Thing.transform);
            Free(h.Thing, h.Flash, h.Glow);
        }

        public void Sparkle(System.Numerics.Vector2 px, PanZoom view) => Burst(px, _look.BurstCount, _look.BurstSpeed, view, _look.BurstColors);
        public void Dust(System.Numerics.Vector2 px, PanZoom view) => Burst(px, _look.DustCount, _look.DustSpeed, view, _look.DustColors);

        public void Flash(System.Numerics.Vector2 px, float sizePx)
        {
            if (_settings.ReduceMotion) return;
            var glow = Take(_freeLight, _light);
            glow.sprite = _look.Glow;
            glow.transform.SetParent(transform, false);
            glow.transform.localPosition = px.ToWorld();
            glow.transform.localScale = Vector3.one * (sizePx / SceneAsset.PixelsPerUnit / glow.sprite.bounds.size.x);
            Tween.Alpha(glow, _look.RepairGlow, 0, _look.RepairFlash).OnComplete(() => Give(_freeLight, glow));
        }

        (SpriteRenderer Thing, SpriteRenderer Flash, SpriteRenderer Glow) Raise(LayerData layer, Sprite sprite)
        {
            var (thing, flash, glow) = (Take(_freePlain, _plain), Take(_freeLight, _light), Take(_freeLight, _light));
            (thing.sprite, flash.sprite, glow.sprite) = (sprite, sprite, _look.Glow);
            (flash.sortingOrder, glow.sortingOrder) = (thing.sortingOrder + 1, thing.sortingOrder - 1);
            thing.transform.localPosition = layer.Middle.ToWorld();
            thing.transform.localScale = Vector3.one;
            foreach (var r in new[] { flash, glow })
            {
                r.transform.SetParent(thing.transform, false);
                r.transform.localPosition = Vector3.zero;
            }
            flash.transform.localScale = Vector3.one;
            glow.transform.localScale = Vector3.one * (Mathf.Max(layer.w, layer.h) * _look.GlowSize / SceneAsset.PixelsPerUnit / glow.sprite.bounds.size.x);
            return (thing, flash, glow);
        }

        void Free(SpriteRenderer thing, SpriteRenderer flash, SpriteRenderer glow)
        {
            Tween.StopAll(flash);
            Tween.StopAll(glow);
            Give(_freeLight, flash);
            Give(_freeLight, glow);
            Give(_freePlain, thing);
        }

        SpriteRenderer Take(Stack<SpriteRenderer> free, SpriteRenderer copied)
        {
            if (!free.TryPop(out var r)) r = Instantiate(copied, transform);
            r.color = Color.white;
            r.gameObject.SetActive(true);
            return r;
        }

        void Give(Stack<SpriteRenderer> free, SpriteRenderer r)
        {
            r.gameObject.SetActive(false);
            r.transform.SetParent(transform, false);
            free.Push(r);
        }

        // Its sizes are dp, whatever the zoom.
        void Burst(System.Numerics.Vector2 px, int count, float speed, PanZoom view, Color[] colors)
        {
            var (dp, grain) = (view.DpInWorld(), _look.Grain);
            (grain.MinSize, grain.MaxSize) = (grain.MinSize * dp, grain.MaxSize * dp);
            _grains.Burst(px.ToWorld(), count, speed * dp, grain, colors);
        }
    }
}
