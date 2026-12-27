using UnityEngine;

namespace Gamebox.Match3
{
    // How a candy goes. How long it takes is DeathTime in Movement.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Destruction")]
    public class DestructionAsset : ScriptableObject
    {
        public float DeathPopScale = 1.2f, DeathPopPart = 0.3f; // it grows for this part of the time, then shrinks
        public float MatchFlashSize = 2.1f, MatchFlashTime = 0.22f, MatchFlashAlpha = 0.8f;
    }
}
