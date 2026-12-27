using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // When and how a possible move shows itself.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Hints")]
    public class HintsAsset : ScriptableObject
    {
        [Tooltip("Seconds without a move until a possible one shows, 0 = never")] public float HintAfter = 5;

        [Header("Two candies lean to each other")]
        [Tooltip("Seconds from one time to the next, with the rest")] [Min(0.01f)] public float LeanTime = 1.6f;
        [Tooltip("How far, in cells")] public AnimationCurve Lean = Curves.Through((0, 0), (0.1f, 0.17f), (0.2f, 0), (0.3f, 0.17f), (0.42f, 0), (1, 0));

        [Header("A bonus that can be tapped")]
        public Gesture Tap = new(1.3f, size: [(0, 1), (0.12f, 1.17f), (0.26f, 0.97f), (0.4f, 1.12f), (0.55f, 1), (1, 1)],
            turn: [(0, 0f), (0.12f, 7), (0.26f, -7), (0.4f, 4), (0.55f, 0), (1, 0)], light: [(0, 0), (0.15f, 0.5f), (0.55f, 0), (1, 0)]);
    }
}
