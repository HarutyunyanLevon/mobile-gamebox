using System;
using UnityEngine;

namespace Gamebox.UI
{
    // How a grain of a burst looks: sizes in cells, life in seconds, spin in degrees per second.
    [Serializable]
    public struct GrainLook
    {
        public float MinSize, MaxSize, MinLife, MaxLife, Spin;
    }

    // The small formulas that make a board feel soft.
    public static class Juice
    {
        // 0 to 1 for t = 0..1, going a little past 1 on the way.
        public static float PopIn(float t, float overshoot)
        {
            float rest = Mathf.Min(t, 1) - 1;
            return 1 + rest * rest * ((overshoot + 1) * rest + overshoot);
        }

        // Taller by stretch (negative = flatter), and narrower to keep the area.
        public static Vector2 Stretched(float stretch) => new(1 / (1 + stretch), 1 + stretch);

        // One squash and one weaker stretch back while t goes from 0 to 1, at most 1 deep, then rest.
        public static float Wobble(float t)
        {
            const float peak = 0.767f; // highest value of sin(tau t) (1 - t)
            return t < 1 ? -Mathf.Sin(2 * Mathf.PI * t) * (1 - t) / peak : 0;
        }

        // For a hint: 0 to 1 and back, twice within time, then 0 for the pause, and again.
        public static float Lean(float age, float time, float pause)
        {
            float t = age % (time + pause) / time, wave = Mathf.Sin(2 * Mathf.PI * t);
            return t < 1 ? wave * wave : 0;
        }

        public static Color Faded(this Color color, float alpha) => new(color.r, color.g, color.b, color.a * alpha);

        // Grains that fly apart from a place in the particle system's space. Each gets a random one of the colours.
        public static void Burst(this ParticleSystem grains, Vector3 at, int count, float speed, GrainLook look, params Color[] colors)
        {
            const float slowest = 0.25f, startTime = 0.05f;
            for (; count > 0; count--)
            {
                float angle = UnityEngine.Random.value * 2 * Mathf.PI;
                var velocity = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * (speed * UnityEngine.Random.Range(slowest, 1));
                grains.Emit(new ParticleSystem.EmitParams
                {
                    position = at + velocity * startTime,
                    velocity = velocity,
                    startColor = colors[UnityEngine.Random.Range(0, colors.Length)],
                    startSize = UnityEngine.Random.Range(look.MinSize, look.MaxSize),
                    startLifetime = UnityEngine.Random.Range(look.MinLife, look.MaxLife),
                    angularVelocity = UnityEngine.Random.Range(-look.Spin, look.Spin),
                }, 1);
            }
        }
    }
}
