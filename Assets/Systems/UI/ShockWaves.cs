using System;
using UnityEngine;

namespace Gamebox.UI
{
    // How a shock wave looks: seconds, and units of the world.
    [Serializable]
    public class WaveLook
    {
        public float Time = 0.55f, Radius = 4.5f, Width = 1.8f;
        [Tooltip("How far the picture is pushed")] public float Strength = 0.27f;
        [Tooltip("How far the colours part at the rim, as a part of the push")] public float Split = 0.18f;
        [Tooltip("Brighter at the front")] public float Light = 0.35f;
        [Tooltip("Radius over its time, both 0 to 1")] public AnimationCurve Grow = new(new Keyframe(0, 0, 0, 2.4f), new Keyframe(1, 1, 0.3f, 0));
        [Tooltip("Strength over its time, both 0 to 1")] public AnimationCurve Fade = new(new Keyframe(0, 1, 0, 0), new Keyframe(1, 0, -1.6f, 0));
    }

    // Rings that bend the picture, at most four at once. ShockWaveFeature draws them; while there are none it does nothing.
    public static class ShockWaves
    {
        public const int Most = 4;

        struct Wave { public Vector2 At; public WaveLook Look; public float Scale, Age; }

        static readonly Wave[] _waves = new Wave[Most];
        static int _count;

        public static bool Any => _count > 0;

        // scale = larger and stronger than its look, for a combo. A fifth wave replaces the one that is nearest to its end.
        public static void Add(Vector2 world, WaveLook look, float scale = 1)
        {
            int slot = _count;
            if (_count < Most) _count++;
            else
            {
                slot = 0;
                for (int i = 1; i < Most; i++) if (Part(_waves[i]) > Part(_waves[slot])) slot = i;
            }
            _waves[slot] = new Wave { At = world, Look = look, Scale = scale };
        }

        // With the game's own time: a freeze then holds the waves too.
        public static void Step(float dt)
        {
            for (int i = _count - 1; i >= 0; i--)
            {
                _waves[i].Age += dt;
                if (Part(_waves[i]) >= 1) _waves[i] = _waves[--_count];
            }
        }

        // Also when a scene ends: a wave belongs to no scene.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear() => _count = 0;

        static float Part(in Wave wave) => wave.Age / wave.Look.Time;

        // For the shader, seen from the middle of a camera's view.
        internal static void Fill(Vector2 middle, Vector4[] rings, Vector4[] forces)
        {
            for (int i = 0; i < Most; i++)
            {
                if (i >= _count) { (rings[i], forces[i]) = (Vector4.zero, Vector4.zero); continue; }
                var (wave, look) = (_waves[i], _waves[i].Look);
                float t = Part(wave), radius = look.Radius * wave.Scale * look.Grow.Evaluate(t), half = Mathf.Max(0.01f, look.Width * wave.Scale / 2);
                float fade = look.Fade.Evaluate(t) * Mathf.Min(1, radius / half); // or it crushes what is in its middle
                var at = wave.At - middle;
                rings[i] = new Vector4(at.x, at.y, radius, 1 / half);
                forces[i] = new Vector4(look.Strength * wave.Scale * fade, look.Split, look.Light * fade);
            }
        }
    }
}
