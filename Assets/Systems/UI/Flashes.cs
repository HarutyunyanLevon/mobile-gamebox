using System.Collections.Generic;
using UnityEngine;

namespace Gamebox.UI
{
    // Lights on a board that fade out, growing from the first to the second size.
    public class Flashes
    {
        struct Flash { public Sprite Sprite; public Vector2 At; public Color Color; public float From, To, Life, Age; public bool Light; }

        readonly List<Flash> _all = new();

        public void Add(Sprite sprite, Vector2 at, Color color, float from, float to, float life, bool light = true) =>
            _all.Add(new Flash { Sprite = sprite, At = at, Color = color, From = from, To = to, Life = life, Light = light });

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
            foreach (var f in _all)
            {
                float t = f.Age / f.Life;
                painter.Draw(f.Sprite, f.At, Vector2.one * Mathf.Lerp(f.From, f.To, Mathf.Sqrt(t)), f.Color.Faded(1 - t * t), light: f.Light);
            }
        }
    }
}
