using System;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Hidden
{
    // How the scene looks and moves. Lengths are in dp on the screen unless they say something else, times in seconds.
    [CreateAssetMenu(menuName = "Gamebox/Hidden/Look")]
    public class HiddenLookAsset : ScriptableObject
    {
        public enum Move { Swing, Steam, HourHand, MinuteHand }

        // A layer that moves by itself. A swing leans to both sides by Angle.
        [Serializable]
        public class Motion
        {
            public string Layer; // how its file begins
            public Move Move;
            public float Angle = 4, Seconds = 2;
        }

        public Motion[] Motions = Array.Empty<Motion>();
        public Sprite Glow, Ring, Paw, Arrow, Darkness;

        [Header("A thing is found")]
        public float HopTime = 0.1f;
        public float HopSize = 1.35f, FlashTime = 0.25f, FlashAlpha = 0.85f, GlowSize = 1.8f; // sizes: of the thing
        public AnimationCurve Hop = AnimationCurve.EaseInOut(0, 0, 1, 1);
        public float FlySize = 1.2f, SmallestFly = 90; // of the thing; canvas units
        public float StampTime = 0.3f, StampSize = 1.6f, CardIn = 0.3f, CardDrop = 90; // canvas units
        public int BurstCount = 12;
        public float BurstSpeed = 110;
        public Color[] BurstColors = { new Color32(255, 226, 120, 255), Color.white };

        [Header("Not this one")]
        public float ShakeTime = 0.4f;
        public float ShakeAngle = 14;
        public int ShakeTimes = 3, DustCount = 7;
        public float DustSpeed = 45;
        public Color[] DustColors = { new Color32(235, 215, 190, 190), new Color32(200, 175, 160, 160) };
        public GrainLook Grain = new() { MinSize = 5, MaxSize = 11, MinLife = 0.3f, MaxLife = 0.6f, Spin = 300 };

        [Header("Hints")]
        public float PawSize = 24;
        public float PawGap = 34, PawSide = 9, PawEvery = 0.05f, PawStay = 1.6f, PawFade = 0.5f;
        public float CircleGrow = 0.35f, CircleTurn = 18, CirclePulse = 0.03f, CircleBeat = 1.4f; // degrees per second; part of its size
        public float RingRadius = 0.86f; // in the sprite: of half its width
        public float ArrowSize = 46, ArrowEdge = 34, ArrowBob = 5;
        public float HintHopTime = 0.5f, HintHopSize = 1.5f, PartHopSize = 1.15f;
        public int HintHops = 3;
        public Color HintColor = new Color32(255, 236, 150, 255);

        [Header("Evening")]
        public Color Night = new Color32(12, 8, 44, 225);
        public float NightFade = 1, DarknessHole = 0.2f; // of half the sprite's width
        public Color Lamp = new Color32(255, 196, 110, 90);
        public float LampFlicker = 0.06f, LampSpeed = 1.7f;

        [Header("Parts, repairs")]
        public float PopTime = 0.35f;
        public float PopSize = 1.08f;
        public float RepairLook = 0.5f, RepairStay = 1.6f, RepairZoom = 1.5f, RepairFlash = 0.7f, CuckooAfter = 1.7f;

        [Header("With less motion")]
        public float CalmHop = 1.1f; // instead of each hop's size

        [Header("Talk")]
        public float LineStay = 2.4f;
        public float LinePop = 0.25f, FinishPause = 1.1f; // after the last thing until the result
    }
}
