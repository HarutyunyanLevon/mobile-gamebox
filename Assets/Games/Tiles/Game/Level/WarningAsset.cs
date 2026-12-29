using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // The shelf gets full. Times are in seconds.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Config/Warning")]
    public class WarningAsset : ScriptableObject
    {
        [Tooltip("Places that are left: the free ones glow warm")] public int WarmAt = 2;
        [Tooltip("Places that are left: the last one beats")] public int BeatAt = 1;
        [Range(0, 1)] public float Warm = 0.75f;
        [Min(0.01f), Tooltip("It comes and goes")] public float FadeTime = 0.18f;
        [Min(0.01f), Tooltip("One beat, two strokes. The sound Heartbeat has them at 0.1 and 0.37 of each 1.1")] public float BeatTime = 1.1f;
        [Tooltip("Strength of the light")] public AnimationCurve Beat = Curves.Through((0, 0.6f), (0.1f, 1), (0.22f, 0.7f), (0.35f, 0.95f), (1, 0.6f));
        [Tooltip("The frame shakes with each beat: units")] public float ShakeWidth = 0.035f;
        [Min(0.01f)] public float ShakeTime = 0.3f;
        [Tooltip("The pile, multiplied")] public Color Dark = new(0.86f, 0.82f, 0.86f);
    }
}
