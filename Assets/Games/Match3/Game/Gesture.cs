using System;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // A short movement of one piece, on top of where the rules have it: a pop, a wiggle, a breath. Its curves run from 0 to 1 over its time.
    [Serializable]
    public class Gesture
    {
        [Tooltip("Seconds")] [Min(0.01f)] public float Time = 0.3f;
        [Tooltip("Size: 1 = as usual")] public AnimationCurve Size = Curves.Flat(1);
        [Tooltip("Above 0 taller and narrower, below 0 flatter and wider")] public AnimationCurve Stretch = Curves.Flat(0);
        [Tooltip("Turned, in degrees")] public AnimationCurve Turn = Curves.Flat(0);
        [Tooltip("Moved to the side, in cells")] public AnimationCurve Side = Curves.Flat(0);
        [Tooltip("Light on it, 0 to 1")] public AnimationCurve Light = Curves.Flat(0);

        public Gesture() { }

        public Gesture(float time, (float, float)[] size = null, (float, float)[] stretch = null, (float, float)[] turn = null, (float, float)[] side = null, (float, float)[] light = null)
        {
            Time = time;
            if (size != null) Size = Curves.Through(size);
            if (stretch != null) Stretch = Curves.Through(stretch);
            if (turn != null) Turn = Curves.Through(turn);
            if (side != null) Side = Curves.Through(side);
            if (light != null) Light = Curves.Through(light);
        }

        // t = 0 to 1
        public Pose At(float t) => new()
        {
            Size = Juice.Stretched(Stretch.Evaluate(t)) * Size.Evaluate(t), Angle = Turn.Evaluate(t) * Mathf.Deg2Rad, Side = Side.Evaluate(t), Light = Light.Evaluate(t),
        };

        public Pose Loop(float age) => At(Mathf.Repeat(age / Time, 1));
    }

    // Size = times the usual width and height, Angle in radians, clockwise, Side in cells.
    public struct Pose
    {
        public static readonly Pose Rest = new() { Size = Vector2.one };

        public Vector2 Size;
        public float Angle, Side, Light;

        public static Pose operator *(Pose a, Pose b) => new() { Size = a.Size * b.Size, Angle = a.Angle + b.Angle, Side = a.Side + b.Side, Light = Mathf.Max(a.Light, b.Light) };
    }

    // How the pieces around a place are pushed away from it, or below 0 pulled to it, and come back.
    [Serializable]
    public class PushLook
    {
        [Tooltip("How far beside the middle, in cells; below 0 = pulled in")] public float Size = 0.3f;
        [Tooltip("Pieces up to this many cells away feel it")] [Min(0.01f)] public float Reach = 4;
        [Tooltip("Seconds until all is back in place")] [Min(0.01f)] public float Time = 0.5f;
        [Tooltip("Seconds later for each cell of distance: the push runs outwards")] public float Later = 0.02f;
        [Tooltip("How much of it by the distance: 0 = in the middle, 1 = at its reach")] public AnimationCurve ByDistance = Curves.Through((0, 1), (0.4f, 0.75f), (0.75f, 0.25f), (1, 0));
        [Tooltip("How much of it over its time; below 0 = swings through to the other side")] public AnimationCurve OverTime = Curves.Through((0, 0), (0.12f, 1), (0.4f, -0.3f), (0.65f, 0.12f), (0.85f, -0.03f), (1, 0));
    }
}
