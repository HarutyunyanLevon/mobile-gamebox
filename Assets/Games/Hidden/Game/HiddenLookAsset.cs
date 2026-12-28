using System;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Hidden
{
    // How the scene looks and moves. Lengths are in dp on the screen unless they say something else, times in seconds.
    [CreateAssetMenu(menuName = "Gamebox/Hidden/Look")]
    public class HiddenLookAsset : ScriptableObject
    {
        public enum Move { Swing, Steam, HourHand, MinuteHand, Breathe } // saved as numbers: add at the end

        // A layer that moves by itself. A swing leans to both sides by Angle; one that breathes grows by so many percent, from its lower edge.
        [Serializable]
        public class Motion
        {
            public string Layer; // how its file begins
            public Move Move;
            public float Angle = 4, Seconds = 2;
        }

        // How a part opens: its open pictures grow around the pivot, 0 to 1 from the lower left corner, from a size to their own.
        [Serializable]
        public class Unfold
        {
            public string Part;
            public Vector2 Pivot = new(0.5f, 0.5f), From = Vector2.one;
            public bool Carries; // what is in it moves with it
        }

        public Motion[] Motions = Array.Empty<Motion>();
        public Sprite Glow, Ring, Paw, Arrow, Darkness;

        [Header("A thing is found")]
        public float HopTime = 0.18f;
        public float HopSize = 1.35f, FlashTime = 0.2f, FlashAlpha = 0.85f, GlowSize = 1.8f; // sizes: of the thing
        public AnimationCurve Hop = Curves.Through((0, 0), (0.2f, -0.25f), (0.7f, 1.2f), (1, 1)); // from its size (0) to HopSize (1): it ducks, jumps and hangs
        public float FlySize = 1.2f, SmallestFly = 90; // of the thing; canvas units
        public float StampTime = 0.12f, StampSize = 2.2f, StampPress = 0.9f, StampRest = 0.25f; // the check falls on the card, which gives way and comes back
        public float CardIn = 0.3f, CardDrop = 90; // canvas units
        public float LandPitch = 1.15f, LandPitchStep = 0.08f, LandVolume = 0.7f; // of the stamp, when the thing is with its owner; higher for each that he has
        public float CheerAfter = 0.3f, CheerEvery = 0.09f; // when all is found, the passengers jump one after another
        public int BurstCount = 12;
        public float BurstSpeed = 110;
        public Color[] BurstColors = { new Color32(255, 226, 120, 255), Color.white };

        [Header("Points and combo")]
        public float PointsTime = 0.95f;
        public float PointsRise = 130, PointsAbove = 70, PointsMostSize = 1.15f; // canvas units; size at the highest combo
        public AnimationCurve PointsPop = Curves.Through((0, 0.4f), (0.14f, 1.2f), (0.26f, 1), (1, 1)), PointsFade = Curves.Through((0, 1), (0.6f, 1), (1, 0));
        public float CountSpeed = 9, SlowestCount = 300; // how fast the points in the bar follow: part of the rest, and points, per second
        public Color[] ComboColors = { new Color32(255, 243, 214, 255), new Color32(255, 226, 120, 255), new Color32(255, 204, 92, 255), new Color32(255, 178, 84, 255), new Color32(255, 150, 104, 255) };
        public float ComboPop = 0.35f, ComboPopMore = 0.12f, ComboPopTime = 0.35f, ComboSag = 0.6f, ComboFill = 0.22f; // More = for each step; Fill = seconds of the whole bar

        [Header("Rush hour")]
        public int HurrySeconds = 10;
        public Color Hurry = new Color32(255, 178, 84, 255);
        public float HurryPop = 0.22f, HurryPopTime = 0.4f, HurryPitch = 1.1f, HurryPitchStep = 0.04f, HurryVolume = 0.7f, StartVolume = 0.7f;

        [Header("Not this one")]
        public float ShakeTime = 0.4f;
        public float ShakeAngle = 14;
        public int ShakeTimes = 3, DustCount = 12;
        public float DustSpeed = 60, ClosePop = 1.18f;
        public Color[] DustColors = { new Color32(250, 235, 215, 235), new Color32(225, 205, 185, 215) };
        public GrainLook Grain = new() { MinSize = 7, MaxSize = 20, MinLife = 0.35f, MaxLife = 0.7f, Spin = 300 };

        [Header("Hints")]
        public float PawSize = 24;
        public float PawGap = 34, PawSide = 9, PawEvery = 0.09f, PawStay = 1.6f, PawFade = 0.5f;
        public float CircleGrow = 0.35f, CircleTurn = 18, CirclePulse = 0.03f, CircleBeat = 1.4f; // degrees per second; part of its size
        public float RingRadius = 0.86f; // in the sprite: of half its width
        public float ArrowSize = 46, ArrowEdge = 34, ArrowBob = 5;
        public float HintHopTime = 0.5f, HintHopSize = 1.5f, PartHopSize = 1.15f;
        public int HintHops = 3;
        public Color HintColor = new Color32(255, 236, 150, 255);

        [Header("A held card")]
        public float LargeTime = 0.14f;
        public float LargeFrom = 0.86f;

        [Header("Evening")]
        public Color Night = new Color32(12, 8, 44, 225);
        public float NightFade = 1, DarknessHole = 0.2f; // of half the sprite's width
        public Color Lamp = new Color32(255, 196, 110, 90);
        public float LampFlicker = 0.06f, LampSpeed = 1.7f;
        public float LightLag = 0.09f, LightMostLag = 26, LightBreath = 0.012f; // the light is carried by hand: seconds, dp, part of its size

        [Header("Parts, repairs")]
        public float PopTime = 0.35f;
        public float PopSize = 1.08f;
        public Unfold[] Unfolds = Array.Empty<Unfold>();
        public float UnfoldTime = 0.32f;
        public AnimationCurve Unfolding = Curves.Through((0, 0), (0.5f, 1.05f), (0.75f, 0.985f), (1, 1));
        public float RepairLook = 0.4f, RepairStay = 2.1f, RepairZoom = 1.5f, RepairFlash = 0.5f, RepairGlow = 0.6f, CuckooAfter = 1.1f;
        public int Knocks = 3; // of the hammer, before it is whole again
        public float KnockEvery = 0.2f, KnockAngle = 1.6f, KnockPitch = 0.8f, KnockPitchStep = 0.08f;

        [Header("With less motion")]
        public float CalmHop = 1.1f; // instead of each hop's size

        [Header("The way in")]
        public float BarsTime = 0.4f; // the bars slide to their places

        [Header("Talk")]
        public float LineStay = 2.4f;
        public float LinePop = 0.25f, LineFrom = 0.9f, FinishPause = 1.5f, RushPause = 0.8f; // after the last thing until the result
    }
}
