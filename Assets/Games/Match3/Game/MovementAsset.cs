using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // The touched piece, swaps, falls, landings and new pieces.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Movement")]
    public class MovementAsset : ScriptableObject
    {
        [Tooltip("How long things take. The levels are tuned to these times")] public MovementRules Rules = new();

        [Header("Under the finger, and selected")]
        [Tooltip("Once, as the finger comes down")] public Gesture Press = new(0.22f, size: [(0, 0.86f), (0.3f, 0.9f), (0.7f, 1.05f), (1, 1)]);
        [Tooltip("Again and again while it is selected")] public Gesture Selected = new(0.75f,
            size: [(0, 1.03f), (0.25f, 1.1f), (0.5f, 1.03f), (0.75f, 1.1f), (1, 1.03f)], turn: [(0, 0f), (0.25f, 5), (0.75f, -5), (1, 0)]);
        [Range(0, 1), Tooltip("Width of the light around it")] public float SelectedOutline = 1;

        [Header("Swap")]
        [Tooltip("The way to the other cell over SwapTime; above 1 = a little too far")] public AnimationCurve Swap = Curves.Through((0, 0), (0.18f, 0.2f), (0.62f, 1.07f), (1, 1));
        [Tooltip("Stretched along the way")] public AnimationCurve SwapStretch = Curves.Through((0, 0), (0.35f, 0.16f), (0.75f, -0.07f), (1, 0));
        [Tooltip("After a swap without a match: it shakes its head")] public Gesture Refused = new(0.34f,
            stretch: [(0, -0.12f), (0.3f, 0.05f), (1, 0)], turn: [(0, 0f), (0.15f, 13), (0.38f, -11), (0.6f, 7), (0.8f, -3), (1, 0)],
            side: [(0, 0f), (0.15f, 0.06f), (0.38f, -0.05f), (0.6f, 0.03f), (1, 0)]);

        [Header("Fall and landing")]
        [Tooltip("Taller by its speed: 1 = the fastest fall")] public AnimationCurve FallStretch = Curves.Through((0, 0), (0.5f, 0.05f), (1, 0.14f));
        [Tooltip("Seconds of the landing")] [Min(0.01f)] public float LandTime = 0.34f;
        [Tooltip("Flatter below 0, taller above, over LandTime. Its lower edge stays in place")] public AnimationCurve Land = Curves.Through((0, 0), (0.16f, -0.24f), (0.42f, 0.13f), (0.66f, -0.05f), (0.85f, 0.015f), (1, 0));
        [Tooltip("How much of the landing by the speed: 1 = the fastest fall")] public AnimationCurve LandBySpeed = Curves.Through((0, 0), (0.45f, 0.25f), (0.8f, 0.7f), (1, 1));
        [Tooltip("The pieces below feel a landing: how much of it is left from one to the next")] [Range(0, 1)] public float RippleLeft = 0.55f;
        [Tooltip("How many below, and seconds from one to the next")] public int RippleCells = 3;
        public float RippleLater = 0.035f;

        [Header("New pieces and reshuffle")]
        [Tooltip("Size of a piece that grows in a closed gap, over GrowTime")] public AnimationCurve Grow = Curves.Through((0, 0), (0.6f, 1.14f), (0.82f, 0.97f), (1, 1));
        [Tooltip("The way to the new cell over ReshuffleSlideTime")] public AnimationCurve Reshuffle = Curves.Through((0, 0), (0.12f, -0.04f), (0.75f, 1.03f), (1, 1));
        [Tooltip("Size on that way")] public AnimationCurve ReshuffleSize = Curves.Through((0, 1), (0.4f, 0.78f), (0.85f, 1.06f), (1, 1));

        // Without speed the board never comes to rest, and the times are divided by.
        void OnValidate()
        {
            (Rules.FallAcceleration, Rules.FallMaxSpeed) = (Mathf.Max(0.1f, Rules.FallAcceleration), Mathf.Max(0.1f, Rules.FallMaxSpeed));
            (Rules.SwapTime, Rules.DeathTime) = (Mathf.Max(0.01f, Rules.SwapTime), Mathf.Max(0.01f, Rules.DeathTime));
            (Rules.GrowTime, Rules.ReshuffleSlideTime) = (Mathf.Max(0.01f, Rules.GrowTime), Mathf.Max(0.01f, Rules.ReshuffleSlideTime));
        }
    }
}
