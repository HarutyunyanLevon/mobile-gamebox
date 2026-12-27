using UnityEngine;

namespace Gamebox.Match3
{
    // What a hard hit does to the whole screen. Lengths are in cells, times in seconds.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Screen")]
    public class ScreenAsset : ScriptableObject
    {
        public float ShakeSize = 0.05f, ShakeTime = 0.2f, ShakeSpeed = 110, ShakeTurn = 9;
    }
}
