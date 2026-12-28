using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // Jelly, slime, ice, boxes, chameleons, the cake and the collected cherry.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Blockers")]
    public class BlockersAsset : ScriptableObject
    {
        public BlockerRules Rules = new();

        [Header("Hit, but not broken")]
        public Gesture Damaged = new(0.3f, size: [(0, 0.9f), (0.25f, 1.08f), (0.6f, 0.98f), (1, 1)], turn: [(0, 0f), (0.15f, 6), (0.4f, -5), (0.65f, 3), (1, 0)],
            light: [(0, 0.8f), (0.35f, 0.2f), (1, 0)]);

        [Header("Jelly")]
        [Range(0, 1), Tooltip("How much it wobbles at rest")] public float JellyRest = 0.25f;
        [Range(0, 1), Tooltip("When something lands on it hard")] public float JellyLanding = 1;
        [Tooltip("Seconds until it is calm again")] [Min(0.01f)] public float JellyTime = 0.8f;
        [Tooltip("From the landing (1) back to rest (0)")] public AnimationCurve JellyCalm = Curves.Through((0, 1), (0.3f, 0.6f), (1, 0));

        [Header("Slime")]
        public Gesture SlimeBreath = new(1.5f, stretch: [(0, -0.05f), (0.5f, 0.05f), (1, -0.05f)]);
        [Tooltip("Seconds a new one needs to flow out of the one beside it")] [Min(0.01f)] public float OozeTime = 0.45f;
        [Tooltip("The way over that time")] public AnimationCurve OozeWay = Curves.Through((0, 0), (0.4f, 0.55f), (0.8f, 1.04f), (1, 1));
        [Tooltip("Stretched along the way")] public AnimationCurve OozeStretch = Curves.Through((0, 0), (0.4f, 0.5f), (0.8f, -0.12f), (1, 0));
        [Tooltip("What is left of the eaten candy")] public AnimationCurve OozeEaten = Curves.Through((0, 1), (0.5f, 0.55f), (1, 0));

        [Header("Chameleon")]
        [Tooltip("Its light from this many seconds before it changes")] [Min(0.01f)] public float WarnTime = 1;
        [Range(0, 1), Tooltip("The light in the last move before it changes")] public float WarnByMoves = 0.45f;
        [Tooltip("Seconds of one blink")] [Min(0.01f)] public float WarnBlinkTime = 0.42f;
        public AnimationCurve WarnBlink = Curves.Through((0, 0), (0.4f, 1), (1, 0));
        public Gesture Recolored = new(0.4f, size: [(0, 0.75f), (0.35f, 1.2f), (0.65f, 0.95f), (1, 1)], turn: [(0, -20f), (0.4f, 9), (0.7f, -3), (1, 0)], light: [(0, 1), (0.4f, 0.3f), (1, 0)]);

        [Header("Collected cherry: hops and falls off the screen")]
        [Tooltip("Seconds")] [Min(0.01f)] public float DropTime = 0.95f;
        [Tooltip("How far down over that time, in cells; below 0 = up")] public AnimationCurve DropWay = Curves.Through((0, 0), (0.2f, -0.55f), (0.42f, 0), (0.7f, 5), (1, 14));
        public AnimationCurve DropSize = Curves.Through((0, 1), (0.2f, 1.25f), (1, 1.15f));
        [Tooltip("Turned, in degrees")] public AnimationCurve DropTurn = Curves.Through((0, 0), (0.25f, -14), (1, 40));

        [Header("A large piece is gone")]
        [Tooltip("Of its width")] public FlashLook LargeRing = new() { Time = 0.45f, From = 0.6f, To = 2.6f };
        public int LargeGrains = 40;

        void OnValidate() => Rules.CrackTime = Mathf.Max(0.01f, Rules.CrackTime); // it is divided by
    }
}
