using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // Single bonuses: what makes them, how strong they are, and how each one waits, forms, charges and fires.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Bonuses")]
    public class BonusesAsset : ScriptableObject
    {
        [Tooltip("Sizes, speeds and delays. The levels are tuned to them")] public BonusRules Rules = new();

        [Header("Forms and waits")]
        [Tooltip("Made by a match: it comes when the candies have been pulled together")] public Gesture Forms = new(0.42f,
            size: [(0, 0), (0.22f, 0.15f), (0.45f, 1.38f), (0.68f, 0.9f), (0.85f, 1.05f), (1, 1)], turn: [(0, -40), (0.45f, 10), (0.7f, -4), (1, 0)], light: [(0, 1), (0.4f, 1), (0.8f, 0.15f), (1, 0)]);
        [Tooltip("A candy turns into it: a colour ball with another bonus, the finale, or a long cascade")] public Gesture Turns = new(0.36f,
            size: [(0, 1.45f), (0.3f, 0.88f), (0.6f, 1.1f), (1, 1)], turn: [(0, -25), (0.3f, 10), (0.6f, -4), (1, 0)], light: [(0, 1), (0.35f, 0.35f), (1, 0)]);
        [Tooltip("The light as it comes")] public FlashLook FormFlash = new() { Time = 0.32f, From = 1.2f, To = 3.2f };
        public FlashLook FormRing = new() { Time = 0.34f, From = 0.5f, To = 2.4f, Alpha = 0.8f };
        [Tooltip("Again and again while it waits")] public Gesture Waits = new(1.8f, size: [(0, 1), (0.5f, 1.045f), (1, 1)], turn: [(0, 0), (0.25f, 1.5f), (0.75f, -1.5f), (1, 0)]);
        [Tooltip("Seconds later than its neighbour, so that they do not move as one")] public float WaitsLater = 0.13f;
        [Range(0, 1), Tooltip("Its own light while it waits, such as the spark of a bomb")] public float WaitLight = 0.4f;
        [Range(0, 1), Tooltip("The light that sweeps over it")] public float Shine = 1;
        [Tooltip("Turns of a waiting colour ball per second")] public float BallTurns = 0.16f;

        [Header("Rocket")]
        [Tooltip("Before it flies, over RocketDelay: the way of each half, in cells. Below 0 = the wrong way")] public AnimationCurve RocketPullBack = Curves.Through((0, 0), (0.7f, -0.13f), (1, -0.1f));
        [Tooltip("Longer on the way, over the first second of its flight")] public AnimationCurve RocketStretch = Curves.Through((0, -0.12f), (0.08f, 0.3f), (0.3f, 0.18f), (1, 0.1f));
        [Tooltip("Size of a half")] public float RocketSize = 1.12f;
        [Tooltip("Burning trail, in cells")] [Min(0.01f)] public float TrailLength = 3.4f;
        public float TrailWidth = 1.25f;
        [Tooltip("The white hot part inside of it: width in cells, and its part of the length")] public float TrailCore = 0.55f, TrailCoreLength = 0.6f;
        [Tooltip("The light around its head, in cells")] public float HeadGlow = 1.7f;
        [Range(0, 1)] public float HeadGlowAlpha = 0.6f;
        [Tooltip("Flies on this far past the edge of the board and fades")] [Min(0.01f)] public float RocketOut = 2.5f;
        public FlashLook LaunchFlash = new() { Time = 0.22f, From = 1.6f, To = 3f };
        [Tooltip("Pieces beside its way are pushed to the side as it passes")] public PushLook RocketPush = new() { Size = 0.17f, Reach = 2.2f, Time = 0.4f, Later = 0 };

        [Header("Bomb")]
        [Tooltip("Over BombDelay, until it blows up")] public Gesture BombCharge = new(0.3f,
            size: [(0, 1), (0.2f, 0.86f), (0.55f, 1.2f), (0.75f, 1.16f), (1, 1.62f)], turn: [(0, 0), (0.2f, -9), (0.4f, 11), (0.6f, -12), (0.8f, 12), (1, 0)], light: [(0, 0), (0.5f, 0.3f), (1, 1)]);
        [Tooltip("The glow around it then, in cells")] public float BombGlow = 3.4f;
        [Tooltip("Pieces around are sucked in while it charges (Size below 0). Its time is BombDelay")] public PushLook Suck = new()
        {
            Size = -0.24f, Reach = 3.6f, Later = 0, ByDistance = Curves.Through((0, 1), (0.5f, 0.85f), (1, 0)), OverTime = Curves.Through((0, 0), (0.4f, 0.25f), (0.85f, 1), (1, 1)),
        };
        [Tooltip("And pushed away by the blast. Its reach is for a blast of 5x5, a larger one reaches further")] public PushLook BlastPush = new() { Size = 0.5f, Reach = 5.5f, Time = 0.6f, Later = 0.022f };

        [Header("Blast, sizes as part of its width")]
        public FlashLook BlastCore = new() { Time = 0.17f, From = 0.7f, To = 0.95f };
        public FlashLook BlastGlow = new() { Time = 0.42f, From = 0.7f, To = 1.6f, Alpha = 0.75f };
        public FlashLook BlastRing = new() { Time = 0.36f, From = 0.2f, To = 1.35f };
        public FlashLook BlastSmoke = new() { Time = 0.55f, From = 0.22f, To = 0.5f, Alpha = 0.38f, Fade = Curves.Through((0, 0.6f), (0.2f, 1), (1, 0)) };
        [Tooltip("Puffs of smoke, and how far from the middle they are, as part of the width")] public int Smokes = 6;
        public float SmokeAt = 0.3f;
        [Tooltip("Many blasts together must not hide the board: how much light each one takes from the next")] public float CrowdDims = 1;
        [Tooltip("So many blasts are forgotten each second")] public float CrowdRest = 4;
        [Range(0, 1), Tooltip("A blast keeps at least this much of its light")] public float CrowdLeast = 0.3f;

        [Header("Butterfly")]
        [Tooltip("As it takes off")] public Gesture TakeOff = new(0.4f, size: [(0, 0.8f), (0.2f, 0.75f), (0.6f, 1.5f), (1, 1.25f)], light: [(0, 0.8f), (0.4f, 0.3f), (1, 0)]);
        [Tooltip("Seconds of one beat of the wings, and how wide they are")] [Min(0.01f)] public float FlapTime = 0.2f;
        public AnimationCurve Flap = Curves.Through((0, 1), (0.45f, 0.35f), (1, 1));
        [Tooltip("Swings to the side of its way: seconds, and cells")] [Min(0.01f)] public float SwayTime = 0.62f;
        public AnimationCurve Sway = Curves.Through((0, 0), (0.25f, 0.22f), (0.75f, -0.22f), (1, 0));
        [Tooltip("Leans into its way, in degrees")] public float FlyLean = 24;
        [Range(0, 1)] public float FlyGlowAlpha = 0.7f;
        public float FlyGlow = 1.8f, FlyTrailLength = 1.9f, FlyTrailWidth = 0.6f;
        [Tooltip("Where it lands")] public FlashLook LandFlash = new() { Time = 0.26f, From = 1.2f, To = 3f };
        public PushLook LandPush = new() { Size = 0.14f, Reach = 1.8f, Time = 0.36f };

        [Header("Colour ball")]
        [Range(0.01f, 1), Tooltip("In the curves of its work: until here it spins up (ColorCharge in the rules)")] public float BallCharged = 0.4f;
        [Range(0, 1), Tooltip("Until here it sends its lightning (ColorTime); the rest is ColorHold, and then it bursts")] public float BallDone = 0.85f;
        [Tooltip("Its size and light over all its work")] public Gesture BallWork = new(1,
            size: [(0, 1), (0.1f, 0.88f), (0.4f, 1.4f), (0.85f, 1.5f), (1, 1.75f)], light: [(0, 0), (0.4f, 0.25f), (0.85f, 0.3f), (1, 1)]);
        [Tooltip("Turns per second over that time")] public AnimationCurve BallSpin = Curves.Through((0, 0.2f), (0.4f, 2.6f), (1, 3.4f));
        [Tooltip("White hot over that time. Much of it hides the sprinkles")] public AnimationCurve BallHeat = Curves.Through((0, 0), (0.34f, 0), (0.42f, 0.45f), (0.5f, 0.1f), (0.88f, 0.15f), (1, 0.9f));
        [Tooltip("How dark the rest of the board is over that time")] public AnimationCurve BallDark = Curves.Through((0, 0), (0.25f, 0.4f), (0.85f, 0.4f), (1, 0.15f));
        [Tooltip("The glow around it, in cells")] public float BallGlow = 4;
        [Tooltip("The white hot light in its middle, times its size")] public float BallCore = 1.6f;
        [Tooltip("Width of its lightning, in cells")] public float BoltWidth = 1.15f;
        [Tooltip("How strong a bolt is over its life")] public AnimationCurve BoltFade = Curves.Through((0, 1), (0.12f, 1), (0.3f, 0.6f), (0.85f, 0.65f), (1, 0));
        [Range(0, 1), Tooltip("0 = the colour of the candies, 1 = white")] public float BoltWhiteness = 0.25f;
        [Min(0.01f), Tooltip("Seconds of a bolt whose ball is gone already")] public float BoltAlone = 0.25f;
        [Tooltip("The light where a bolt hits")] public FlashLook BoltHit = new() { Time = 0.26f, From = 1.2f, To = 2.3f };
        [Tooltip("A candy that is hit trembles until it goes: in cells, and swings per second")] public float Tremble = 0.075f;
        public float TrembleSpeed = 24;
        [Tooltip("It also grows and gets lighter, over the first moments")] public Gesture Struck = new(0.3f, size: [(0, 1), (0.25f, 1.24f), (1, 1.13f)], light: [(0, 1), (0.3f, 0.45f), (1, 0.4f)]);
        public PushLook BallPush = new() { Size = 0.26f, Reach = 7, Time = 0.6f, Later = 0.03f };
        public FlashLook BallFlash = new() { Time = 0.4f, From = 3, To = 8 };
        public FlashLook BallRing = new() { Time = 0.42f, From = 0.8f, To = 8, Alpha = 0.8f };

        [Header("Paint")]
        public FlashLook Splash = new() { Time = 0.38f, From = 1.2f, To = 4.4f, Alpha = 0.85f };
        [Tooltip("A candy gets its new colour")] public Gesture Painted = new(0.36f, size: [(0, 0.72f), (0.4f, 1.2f), (0.7f, 0.95f), (1, 1)], light: [(0, 0.8f), (0.4f, 0.2f), (1, 0)]);

        // Without speed nothing arrives, and the level never ends.
        void OnValidate() => (Rules.RocketSpeed, Rules.FlySpeed) = (Mathf.Max(0.1f, Rules.RocketSpeed), Mathf.Max(0.1f, Rules.FlySpeed));
    }
}
