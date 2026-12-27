using UnityEngine;

namespace Gamebox.UI
{
    // The first shape of a curve, given in code as points. After that it is edited in the asset.
    public static class Curves
    {
        // Smooth, through all points and never past them: it is flat at each highest and lowest one.
        public static AnimationCurve Through(params (float T, float V)[] points)
        {
            var keys = new Keyframe[points.Length];
            for (int i = 0; i < keys.Length; i++)
            {
                float before = i > 0 ? Slope(i - 1) : Slope(i), after = i < keys.Length - 1 ? Slope(i) : before;
                float slope = before * after <= 0 ? 0 : 2 * before * after / (before + after);
                keys[i] = new Keyframe(points[i].T, points[i].V, slope, slope);
            }
            return new AnimationCurve(keys);

            float Slope(int i) => i + 1 < points.Length ? (points[i + 1].V - points[i].V) / (points[i + 1].T - points[i].T) : 0;
        }

        public static AnimationCurve Flat(float value) => new(new Keyframe(0, value), new Keyframe(1, value));

        // Again and again, once in each time.
        public static float Loop(this AnimationCurve curve, float age, float time) => curve.Evaluate(Mathf.Repeat(age / time, 1));
    }
}
