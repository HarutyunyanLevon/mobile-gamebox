using Gamebox.Match3.Rules;
using UnityEngine;

namespace Gamebox.Match3
{
    // Jelly, slime, chameleons and the collected cherry. Lengths are in cells, times in seconds.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Blockers")]
    public class BlockersAsset : ScriptableObject
    {
        public BlockerRules Rules = new();

        [Header("Look")]
        public float JellyWobble = 0.035f, JellySpeed = 3, SlimeWobble = 0.05f, SlimeSpeed = 4.2f;
        public float OozeTime = 0.45f, OozeStretch = 0.5f; // a new slime flows out of the one beside it
        public float WarnTime = 1, WarnByMoves = 0.45f, WarnSpeed = 14; // a chameleon before it changes
        public float DropHop = 5.2f, DropFall = 26, DropScale = 1.2f, DropDepth = 14; // a collected piece hops and falls off the screen
    }
}
