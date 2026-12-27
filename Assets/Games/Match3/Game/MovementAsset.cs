using Gamebox.Match3.Rules;
using UnityEngine;

namespace Gamebox.Match3
{
    // Swaps, falls and new pieces.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Movement")]
    public class MovementAsset : ScriptableObject
    {
        public MovementRules Rules = new();

        [Header("Look")]
        public float PulseSpeed = 10, PulseAmount = 0.1f; // the selected piece
        public float GrowOvershoot = 1.3f;
        public float FallStretch = 0.08f, LandSquash = 0.12f, SwapStretch = 0.05f, WobbleTime = 0.25f; // stretches are parts of its height
    }
}
