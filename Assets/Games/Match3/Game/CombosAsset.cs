using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // Two bonuses swapped with each other. What they do then looks as in Bonuses, only larger.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Combos")]
    public class CombosAsset : ScriptableObject
    {
        [Tooltip("Sizes, delays and strengths. The levels are tuned to them")] public ComboRules Rules = new();

        [Header("The two melt together, over MergeTime")]
        [Tooltip("The way of the other one to the dragged one")] public AnimationCurve Way = Curves.Through((0, 0), (0.25f, -0.06f), (0.75f, 0.62f), (1, 1));
        [Tooltip("They circle each other: turned, in degrees")] public AnimationCurve Circle = Curves.Through((0, 0), (0.3f, 35), (1, 400));
        [Tooltip("Both: size and light")] public Gesture Melt = new(0.28f, size: [(0, 1.1f), (0.4f, 1.32f), (0.75f, 1.2f), (1, 0.85f)], light: [(0, 0.1f), (0.5f, 0.35f), (1, 1)]);
        [Tooltip("The ball of light they become, in cells")] public AnimationCurve MeltGlow = Curves.Through((0, 1.5f), (0.6f, 3.2f), (0.85f, 2.6f), (1, 5));
        [Tooltip("Its white middle, as part of that")] public float MeltCore = 0.6f;
        [Tooltip("How far the dragged one circles, as part of the way of the other one")] public float DraggedWay = 0.35f;
        [Tooltip("The pieces around are sucked in. Its time is MergeTime")] public PushLook Suck = new()
        {
            Size = -0.32f, Reach = 5, Later = 0, ByDistance = Curves.Through((0, 1), (0.5f, 0.8f), (1, 0)), OverTime = Curves.Through((0, 0), (0.4f, 0.3f), (0.85f, 1), (1, 1)),
        };

        [Header("Dark all around")]
        [Tooltip("Seconds, from the start of the combo")] [Min(0.01f)] public float DarkTime = 0.55f;
        public AnimationCurve Dark = Curves.Through((0, 0), (0.25f, 0.62f), (0.5f, 0.66f), (1, 0));

        [Header("Then it bursts")]
        public FlashLook Burst = new() { Time = 0.28f, From = 2.2f, To = 6.5f, Alpha = 0.6f };
        [Tooltip("Its white middle")] public FlashLook Core = new() { Time = 0.16f, From = 1.6f, To = 3, Alpha = 0.9f };
        public FlashLook Ring = new() { Time = 0.45f, From = 0.6f, To = 9 };
        [Tooltip("Not of a bomb with a bomb: that has the push of its blast")] public PushLook Push = new() { Size = 0.42f, Reach = 6, Time = 0.6f, Later = 0.025f };

        [Header("Two colour balls clear the board")]
        [Tooltip("How many rings in the colours of the candies. Each covers the screen, so more cost much time on a cheap phone")] public int BoardRingCount = 2;
        [Tooltip("Each is smaller than the one before by this part")] public float BoardRings = 0.13f;
        [Tooltip("Seconds of the lightning to the rim of the board")] public float BoardBolts = 0.4f;

        [Header("What a butterfly carries")]
        [Tooltip("Size, and how far below the butterfly")] public float CargoSize = 0.8f;
        public float CargoDrop = 0.42f;
        [Range(0, 1), Tooltip("Its own light")] public float CargoLight = 0.5f;
        [Tooltip("Swings under it, in degrees")] public Gesture CargoSwing = new(0.5f, turn: [(0, 0), (0.25f, 14), (0.75f, -14), (1, 0)]);
        [Tooltip("The trail behind them")] public float CargoTrailLength = 3, CargoTrailWidth = 1.1f;
    }
}
