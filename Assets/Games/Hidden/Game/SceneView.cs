using System;
using Gamebox.Core;
using Gamebox.Hidden.Rules;
using PrimeTween;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Gamebox.Hidden
{
    // The picture: one renderer for each layer, made once for a scene. Which ones show is up to the rules.
    public class SceneView : MonoBehaviour
    {
        struct Mover { public Transform Pivot; public HiddenLookAsset.Motion Motion; public SpriteRenderer Renderer; }

        [SerializeField] HiddenLookAsset _look;
        [SerializeField] Material _material;

        SpriteRenderer[] _layers = Array.Empty<SpriteRenderer>();
        Mover[] _movers = Array.Empty<Mover>();
        SceneAsset _pictures;
        Settings _settings;

        public void Use(Settings settings) => _settings = settings;

        public SceneData Data { get; private set; }

        public void Show(SceneData data, SceneAsset pictures)
        {
            if (_pictures == pictures) return;
            Clear();
            (Data, _pictures) = (data, pictures);
            _layers = new SpriteRenderer[data.layers.Length];
            var movers = new System.Collections.Generic.List<Mover>();
            for (int i = 0; i < _layers.Length; i++)
            {
                var (layer, sprite) = (data.layers[i], pictures.Layers[i]);
                var r = new GameObject(layer.file).AddComponent<SpriteRenderer>();
                (r.sprite, r.sharedMaterial, r.sortingOrder) = (sprite, _material, i);
                r.transform.SetParent(transform, false);
                r.transform.localPosition = layer.Middle.ToWorld();
                r.transform.localScale = new Vector3(layer.w / sprite.rect.width, layer.h / sprite.rect.height, 1);
                _layers[i] = r;
                if (Array.Find(_look.Motions, m => layer.file.StartsWith(m.Layer)) is not { } motion) continue;
                var pivot = new GameObject(layer.file + " pivot").transform;
                pivot.SetParent(transform, false);
                pivot.localPosition = new System.Numerics.Vector2(layer.px, layer.py).ToWorld();
                r.transform.SetParent(pivot, true);
                movers.Add(new Mover { Pivot = pivot, Motion = motion, Renderer = r });
            }
            _movers = movers.ToArray();
        }

        // Before its pictures are released.
        public void Clear()
        {
            foreach (Transform child in transform) Destroy(child.gameObject);
            (_layers, _movers, _pictures, Data) = (Array.Empty<SpriteRenderer>(), Array.Empty<Mover>(), null, null);
        }

        public void Refresh(Func<LayerData, bool> isShown)
        {
            for (int i = 0; i < _layers.Length; i++) _layers[i].enabled = isShown(Data.layers[i]);
        }

        public int IndexOf(string thing, string arrangement) => Array.FindIndex(Data.layers, l => l.thing == thing && l.IsIn(arrangement));
        public int IndexOfClosed(string part) => Array.FindIndex(Data.layers, l => l.part == part && !l.open);
        public Sprite SpriteOf(int layer) => _layers[layer].sprite;
        public Sprite CardOf(ThingData thing) => _pictures.Cards[Array.IndexOf(Data.things, thing)];
        public AssetReferenceSprite LargeCardOf(ThingData thing) => _pictures.LargeCards[Array.IndexOf(Data.things, thing)];

        public void Shake(int layer)
        {
            if (_settings.ReduceMotion) { Pop(l => l == Data.layers[layer]); return; }
            var t = _layers[layer].transform;
            Tween.StopAll(t);
            t.localRotation = Quaternion.identity;
            Tween.PunchLocalRotation(t, new Vector3(0, 0, _look.ShakeAngle), _look.ShakeTime, _look.ShakeTimes / _look.ShakeTime);
        }

        // A part that has opened, or something that was repaired.
        public void Pop(Predicate<LayerData> which)
        {
            for (int i = 0; i < _layers.Length; i++)
            {
                if (!_layers[i].enabled || !which(Data.layers[i])) continue;
                var (t, layer, sprite) = (_layers[i].transform, Data.layers[i], _layers[i].sprite);
                var size = new Vector3(layer.w / sprite.rect.width, layer.h / sprite.rect.height, 1);
                Tween.StopAll(t);
                Tween.Scale(t, size * _look.PopSize, size, _look.PopTime, Ease.OutBack);
            }
        }

        void Update()
        {
            foreach (var m in _movers)
            {
                if (!m.Renderer.enabled) continue;
                float wave = Mathf.Sin(Time.time * 2 * Mathf.PI / m.Motion.Seconds);
                switch (m.Motion.Move)
                {
                    case HiddenLookAsset.Move.Swing: Turn(m.Pivot, wave * m.Motion.Angle); break;
                    case HiddenLookAsset.Move.HourHand: Turn(m.Pivot, (float)(-DateTime.Now.TimeOfDay.TotalHours * 30)); break;
                    case HiddenLookAsset.Move.MinuteHand: Turn(m.Pivot, (float)(-DateTime.Now.TimeOfDay.TotalMinutes * 6)); break;
                    case HiddenLookAsset.Move.Steam:
                        Turn(m.Pivot, wave * m.Motion.Angle);
                        m.Pivot.localScale = new Vector3(1, 1 + 0.08f * wave, 1);
                        m.Renderer.color = new Color(1, 1, 1, 0.75f + 0.25f * wave);
                        break;
                }
            }

            static void Turn(Transform pivot, float degrees) => pivot.localRotation = Quaternion.Euler(0, 0, degrees);
        }
    }
}
