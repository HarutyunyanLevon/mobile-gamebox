using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // Points, and the numbers that rise from the board.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Score")]
    public class ScoreAsset : ScriptableObject
    {
        public ScoreRules Rules = new();

        [Header("Floating numbers")]
        [Tooltip("At the same time")] public int MaxPoints = 16;
        [Tooltip("Seconds")] [Min(0.01f)] public float PointsLife = 0.9f;
        [Tooltip("All that a bonus or combo hits goes into one number, until nothing came for this many seconds")] public float PointsMergeTime = 0.35f;
        [Range(0, 1), Tooltip("0 = the colour of the candies, 1 = white")] public float PointsWhiteness = 0.6f;
        [Tooltip("Between two numbers, in cells")] public Vector2 PointsGap = new(1.5f, 0.65f);
        [Tooltip("How far it has risen over its life, in cells")] public AnimationCurve PointsRise = Curves.Through((0, 0), (0.3f, 0.28f), (0.7f, 0.5f), (1, 0.55f));
        [Tooltip("How well it can be read over its life")] public AnimationCurve PointsFade = Curves.Through((0, 1), (0.6f, 0.85f), (1, 0));
        [Tooltip("Seconds of its pop")] [Min(0.01f)] public float PointsPopTime = 0.32f;
        [Tooltip("Its size while it pops up")] public AnimationCurve PointsPop = Curves.Through((0, 0.4f), (0.3f, 1.28f), (0.6f, 0.92f), (1, 1));
        [Tooltip("Larger numbers are larger: size by points")] public AnimationCurve PointsSize = Curves.Through((0, 0.92f), (100, 1.05f), (400, 1.45f), (1000, 1.8f));
    }
}
