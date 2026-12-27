using System;
using System.Collections.Generic;
using UnityEngine;

namespace Gamebox.UI
{
    // How a light, a ring or a puff grows and goes out.
    [Serializable]
    public class FlashLook
    {
        [Tooltip("Seconds")] [Min(0.01f)] public float Time = 0.3f;
        [Tooltip("Cells across, at the start and at the end")] public float From = 1, To = 2;
        [Range(0, 1), Tooltip("How strong at most")] public float Alpha = 1;
        [Tooltip("From the first size (0) to the second (1), over its time")] public AnimationCurve Grow = Curves.Through((0, 0), (0.25f, 0.62f), (0.6f, 0.92f), (1, 1));
        [Tooltip("How strong it is over its time")] public AnimationCurve Fade = Curves.Through((0, 1), (0.25f, 0.85f), (0.6f, 0.3f), (1, 0));
    }

    // Lights on a board that fade out, growing from the first to the second size.
    public class Flashes
    {
        struct Flash { public Sprite Sprite; public Vector2 At; public Color Color; public float From, To, Life, Age, Turn; public bool Light; public FlashLook Look; }

        readonly List<Flash> _all = new();

        public void Add(Sprite sprite, Vector2 at, Color color, float from, float to, float life, bool light = true) =>
            _all.Add(new Flash { Sprite = sprite, At = at, Color = color, From = from, To = to, Life = life, Light = light });

        // scale = times its sizes, turn = angle in radians
        public void Add(Sprite sprite, Vector2 at, Color color, FlashLook look, float scale = 1, bool light = true, float turn = 0) =>
            _all.Add(new Flash { Sprite = sprite, At = at, Color = color.Faded(look.Alpha), From = look.From * scale, To = look.To * scale, Life = look.Time, Light = light, Look = look, Turn = turn });

        public void Clear() => _all.Clear();

        public void Step(float dt)
        {
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                var f = _all[i];
                f.Age += dt;
                _all[i] = f;
                if (f.Age >= f.Life) _all.RemoveAt(i);
            }
        }

        public void Draw(Painter painter)
        {
            Draw(painter, false); // smoke, and all lights over it: they do not take turns, so each is one draw call
            Draw(painter, true);
        }

        void Draw(Painter painter, bool light)
        {
            foreach (var f in _all)
            {
                if (f.Light != light) continue;
                float t = f.Age / f.Life;
                float grown = f.Look != null ? f.Look.Grow.Evaluate(t) : Mathf.Sqrt(t), left = f.Look != null ? f.Look.Fade.Evaluate(t) : 1 - t * t;
                painter.Draw(f.Sprite, f.At, Vector2.one * Mathf.LerpUnclamped(f.From, f.To, grown), f.Color.Faded(left), f.Turn, f.Light);
            }
        }
    }
}
