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
                pivot.localPosition = (motion.Move == HiddenLookAsset.Move.Breathe ? new System.Numerics.Vector2(layer.Middle.X, layer.y + layer.h) : new(layer.px, layer.py)).ToWorld();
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
        public int CatIn(string arrangement) => Array.FindIndex(Data.layers, l => l.file == arrangement + "_cat");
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
            Tween.Scale(t, SizeOf(layer) * _look.ClosePop, SizeOf(layer), _look.ShakeTime, Ease.InOutSine);
            Tween.PunchLocalRotation(t, new Vector3(0, 0, _look.ShakeAngle), _look.ShakeTime, _look.ShakeTimes / _look.ShakeTime);
        }

        Vector3 SizeOf(int layer)
        {
            var (l, sprite) = (Data.layers[layer], _layers[layer].sprite);
            return new Vector3(l.w / sprite.rect.width, l.h / sprite.rect.height, 1);
        }

        // A part has opened: its drawer comes out, its lid goes up, its curtain runs aside.
        public void Unfold(string part)
        {
            if (_settings.ReduceMotion || Array.Find(_look.Unfolds, u => u.Part == part) is not { } unfold)
            {
                Pop(l => l.part == part);
                return;
            }
            bool Moves(LayerData l) => l.part == part || (unfold.Carries && l.inside == part);
            var (from, to) = (new Vector2(float.MaxValue, float.MaxValue), Vector2.zero);
            for (int i = 0; i < _layers.Length; i++)
                if (_layers[i].enabled && Data.layers[i] is var l && l.part == part) (from, to) = (Vector2.Min(from, new(l.x, l.y)), Vector2.Max(to, new(l.x + l.w, l.y + l.h)));
            var pivot = new System.Numerics.Vector2(Mathf.Lerp(from.x, to.x, unfold.Pivot.x), Mathf.Lerp(to.y, from.y, unfold.Pivot.y)).ToWorld();
            for (int i = 0; i < _layers.Length; i++)
            {
                if (!_layers[i].enabled || !Moves(Data.layers[i])) continue;
                var (t, size, away) = (_layers[i].transform, SizeOf(i), Data.layers[i].Middle.ToWorld() - pivot);
                Tween.StopAll(t);
                Move(0);
                Tween.Custom(t, 0f, 1f, _look.UnfoldTime, (_, at) => Move(at), Ease.Linear);

                void Move(float at)
                {
                    Vector3 open = Vector2.LerpUnclamped(unfold.From, Vector2.one, _look.Unfolding.Evaluate(at));
                    open.z = 1;
                    (t.localScale, t.localPosition) = (Vector3.Scale(size, open), pivot + Vector3.Scale(away, open));
                }
            }
        }

        // A hammer hits what is broken.
        public void Knock(string repair)
        {
            if (_settings.ReduceMotion) return;
            for (int i = 0; i < _layers.Length; i++)
            {
                if (!_layers[i].enabled || Data.layers[i].repair != repair) continue;
                var t = _layers[i].transform;
                Tween.StopAll(t);
                t.localRotation = Quaternion.identity;
                Tween.PunchLocalRotation(t, new Vector3(0, 0, _look.KnockAngle), _look.KnockEvery, 2 / _look.KnockEvery);
            }
        }

        // Something that was repaired, or the cat.
        public void Pop(Predicate<LayerData> which)
        {
            for (int i = 0; i < _layers.Length; i++)
            {
                if (!_layers[i].enabled || !which(Data.layers[i])) continue;
                var (t, size) = (_layers[i].transform, SizeOf(i));
                Tween.StopAll(t);
                t.localScale = size * _look.PopSize;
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
                    case HiddenLookAsset.Move.Breathe: m.Pivot.localScale = new Vector3(1, 1 + 0.01f * m.Motion.Angle * wave, 1); break;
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
