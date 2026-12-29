using System;
using Gamebox.Core;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // What a moment does to the whole screen, by how strong it is. The same strengths as in match-3.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Config/Screen")]
    public class ScreenAsset : ScriptableObject
    {
        public enum Buzz { None, Tick, Click, Heavy }

        [Serializable]
        public class Strength
        {
            [Tooltip("Units")] public float Shake;
            [Tooltip("Degrees")] public float Roll;
            [Tooltip("Seconds")] public float ShakeTime;
            [Tooltip("Seconds that all stands still, at most 0.09")] public float Freeze;
            [Tooltip("Size of the wave, 1 = as below, 0 = none")] public float Wave;
            public Buzz Buzz;
        }

        const float LongestFreeze = 0.09f;

        [Header("Strengths, 0 to 6")]
        public Strength[] Strengths =
        {
            new(),
            new() { Buzz = Buzz.Tick },
            new() { Buzz = Buzz.Click },
            new() { Shake = 0.06f, Roll = 0.2f, ShakeTime = 0.35f, Buzz = Buzz.Click },
            new() { Shake = 0.16f, Roll = 0.7f, ShakeTime = 0.42f, Freeze = 0.055f, Wave = 1, Buzz = Buzz.Heavy },
            new() { Shake = 0.24f, Roll = 1.2f, ShakeTime = 0.6f, Freeze = 0.075f, Wave = 1.3f, Buzz = Buzz.Heavy },
            new() { Shake = 0.3f, Roll = 1.6f, ShakeTime = 0.85f, Freeze = 0.09f, Wave = 1.4f, Buzz = Buzz.Heavy },
        };

        [Header("Which strength a moment has")]
        [Range(0, 6)] public int Land = 1;
        [Tooltip("x1, x2, x3, x4, x5 and more")] public int[] Clear = { 2, 2, 3, 4, 5 };
        [Range(0, 6)] public int GoldClear = 4;
        [Range(0, 6)] public int Courier = 2;
        [Range(0, 6)] public int Seal = 2;
        [Range(0, 6)] public int String = 1;
        [Range(0, 6)] public int Envelope = 1;
        [Range(0, 6)] public int LastSlot = 1;
        [Range(0, 6)] public int LastThree = 3;
        [Range(0, 6)] public int Won = 5;
        [Range(0, 6)] public int Lost = 3;

        [Header("Shake")]
        [Tooltip("Swings per second")] public float ShakeSpeed = 17;
        [Tooltip("How often it swings all the way: 2 = seldom, 5 = hard")] public float ShakeSharpness = 3;
        [Tooltip("How much is left over its time")] public AnimationCurve ShakeFade = Curves.Through((0, 1), (0.2f, 0.72f), (0.5f, 0.28f), (1, 0));

        [Header("Freeze and wave")]
        [Tooltip("Seconds without another one, unless it is stronger")] public float FreezeRest = 0.3f;
        public WaveLook Wave = new();

        [Header("With the setting Reduce motion: no shake, freeze and wave")]
        [Range(0, 1), Tooltip("Left of large lights and confetti")] public float ReducedLight = 0.3f;

        public Strength Of(int strength) => Strengths[Mathf.Clamp(strength, 0, Strengths.Length - 1)];
        public float FreezeOf(int strength) => Mathf.Min(Of(strength).Freeze, LongestFreeze);
        public int OfClear(int express) => Clear[Mathf.Clamp(express, 1, Clear.Length) - 1];
    }
}
