using Gamebox.Match3.Rules;
using UnityEngine;

namespace Gamebox.Match3
{
    // Two bonuses swapped with each other. Lengths are in cells.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Combos")]
    public class CombosAsset : ScriptableObject
    {
        public ComboRules Rules = new();

        [Header("Look")]
        public float MergeScale = 1.5f, MergeGlowSize = 3; // of the two that melt together
        public float CargoSize = 0.6f, CargoDrop = 0.35f; // what a butterfly carries, and how far below it
    }
}
