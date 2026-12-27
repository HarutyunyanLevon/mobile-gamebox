using UnityEngine;

namespace Gamebox.Match3
{
    // When and how a possible move shows itself. Times in seconds.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Hints")]
    public class HintsAsset : ScriptableObject
    {
        public float HintAfter = 5; // of game time without a move, 0 = never
        public float HintLean = 0.16f, HintLeanTime = 0.7f, HintPause = 0.9f; // the two candies lean to each other twice, then rest
        public float HintPulse = 0.1f, HintPulseSpeed = 10; // a bonus to tap
    }
}
