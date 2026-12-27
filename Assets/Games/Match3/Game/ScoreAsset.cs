using Gamebox.Match3.Rules;
using UnityEngine;

namespace Gamebox.Match3
{
    // Points, and the numbers that rise from the board. Lengths are in cells, times in seconds.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Score")]
    public class ScoreAsset : ScriptableObject
    {
        public ScoreRules Rules = new();

        [Header("Floating numbers")]
        public int MaxPoints = 16; // at the same time
        public float PointsLife = 0.9f, PointsMergeTime = 0.15f, PointsRise = 0.55f, PointsBounce = 0.6f, PointsWhiteness = 0.6f;
        public Vector2 PointsGap = new(1.5f, 0.65f); // between two numbers
        public float BounceDamping = 11, BounceSpeed = 22;

        // A scale that starts at 1 + amount and swings to rest at 1.
        public float Bounce(float age, float amount) => 1 + amount * Mathf.Exp(-age * BounceDamping) * Mathf.Cos(age * BounceSpeed);
    }
}
