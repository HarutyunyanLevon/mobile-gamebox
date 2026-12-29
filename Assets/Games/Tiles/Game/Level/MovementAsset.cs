using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // How stamps fly, land, hop and turn. Times are in seconds, lengths in stamps.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Config/Movement")]
    public class MovementAsset : ScriptableObject
    {
        [Header("Flight")]
        [Min(0.01f)] public float FlyTime = 0.3f;
        [Min(0.01f), Tooltip("Of the very last stamp of a level")] public float LastFlyTime = 0.45f;
        [Min(0.01f), Tooltip("To the magnet. Its sound clacks at 0.49")] public float MagnetTime = 0.49f;
        [Tooltip("From where it was (0) to its place (1)")] public AnimationCurve Fly = Curves.Through((0, 0), (0.3f, 0.4f), (0.7f, 0.9f), (1, 1));
        [Tooltip("Stamps upwards")] public AnimationCurve Rise = Curves.Through((0, 0), (0.4f, 0.5f), (1, 0));
        [Tooltip("Times its size. The start is what the finger feels")] public AnimationCurve Swell = Curves.Through((0, 1.06f), (0.3f, 1.16f), (1, 1));
        [Tooltip("Degrees, into the turn")] public AnimationCurve Lean = Curves.Through((0, 0), (0.35f, 14), (0.8f, 3), (1, 0));
        [Tooltip("Slots per second, when the others make room")] public float SlideSpeed = 12;
        [Tooltip("Between stamps that leave the shelf together. The sound TakeOut slides every 0.13")] public float PutOutGap = 0.13f;

        [Header("Landing")]
        [Min(0.01f)] public float LandTime = 0.2f;
        public float LandDepth = 0.12f;
        [Min(0.01f), Tooltip("Its neighbours give way")] public float NudgeTime = 0.18f;
        public float NudgeWidth = 0.05f;

        [Header("Not free")]
        [Min(0.01f)] public float ShakeTime = 0.3f;
        public float ShakeWidth = 0.12f;

        [Header("Hop: freed, what holds another one, hints")]
        [Min(0.01f)] public float HopTime = 0.28f;
        public AnimationCurve Hop = Curves.Through((0, 0), (0.4f, 0.12f), (0.8f, 0), (0.9f, 0.02f), (1, 0));

        [Header("Freed")]
        [Min(0.01f), Tooltip("For one shade")] public float LightTime = 0.18f;
        [Tooltip("After the one on it left, and from one to the next")] public float FreedGap = 0.04f;

        [Header("The pile falls into place")]
        [Min(0.01f)] public float FallTime = 0.45f;
        [Tooltip("When it hits. The first of each layer sounds")] public float FallHit = 0.315f;
        [Tooltip("Units over its place. It waits there, so the start must be over the screen")] public AnimationCurve Fall = Curves.Through((0, 12.5f), (0.7f, 0), (0.82f, 0.12f), (1, 0));
        [Tooltip("Later for each layer")] public float FallLayerGap = 0.09f;
        [Tooltip("Later for each half stamp to the right")] public float FallSideGap = 0.01f;

        [Header("Shuffle: they turn over")]
        [Min(0.01f)] public float TurnTime = 0.34f;
        [Tooltip("Width. The face changes in the middle")] public AnimationCurve Turn = Curves.Through((0, 1), (0.5f, 0), (1, 1));
        [Tooltip("Later for each half stamp to the right")] public float TurnGap = 0.035f;
    }
}
