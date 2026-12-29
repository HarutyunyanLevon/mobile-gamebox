using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // What is seen between the last stamp and the window. Times are in seconds.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Config/Ending")]
    public class EndingAsset : ScriptableObject
    {
        [Header("Won: the bag closes at 0")]
        public float PostmarkAt = 0.2f;
        [Min(0.01f)] public float PostmarkTime = 0.22f;
        public AnimationCurve PostmarkSize = Curves.Through((0, 2.6f), (0.6f, 0.94f), (1, 1));
        public Vector2 PostmarkPlace = new(0, -1.6f);
        [Tooltip("Times the size of the picture")] public float PostmarkScale = 1.35f;
        public Color PostmarkColor = new Color32(255, 240, 214, 255);
        public ShardLook Confetti = new() { Count = 48, Speed = 9, Up = 9, Gravity = 12, Spin = 500, MinSize = 0.6f, MaxSize = 1.1f, Life = 1.9f };
        public FlashLook Glow = new() { Time = 0.7f, From = 5, To = 12, Alpha = 0.5f };
        public Color GlowColor = new Color32(255, 214, 130, 255);
        public float StarsAt = 0.65f;
        public float StarGap = 0.24f;
        [Min(0.01f)] public float StarTime = 0.35f;
        public AnimationCurve StarSize = Curves.Through((0, 0.2f), (0.45f, 1.3f), (1, 1));
        [Tooltip("Units: the middle star, and from one to the next")] public Vector2 StarPlace = new(0, 1.6f);
        public float StarStep = 2.1f;
        [Tooltip("Times the size of the picture")] public float StarScale = 1.7f;
        public FlashLook StarFlash = new() { Time = 0.4f, From = 1, To = 3.6f, Alpha = 0.7f };
        [Tooltip("After the last star, until the window")] public float WonRest = 0.45f;
        [Tooltip("From here on a tap goes to the window at once")] public float SkipAfter = 0.45f;

        [Header("Lost: the shelf tips")]
        [Tooltip("Nothing at all after the last one has landed")] public float Silence = 0.4f;
        [Min(0.01f), Tooltip("The thud of the sound Loss is at 0.6")] public float TipTime = 0.6f;
        [Tooltip("Degrees")] public float TipAngle = 7;
        public AnimationCurve Tip = Curves.Through((0, 0), (0.6f, 1.08f), (1, 1));
        [Tooltip("How far all have slid (1 = into the corner)")] public AnimationCurve Slide = Curves.Through((0, 0), (0.25f, 0.05f), (1, 1));
        [Tooltip("From stamp to stamp in the corner, part of a slot")] public float Heap = 0.34f;
        [Tooltip("From the tip to the window")] public float LostTime = 0.9f;
        [Min(0.01f), Tooltip("Back again when the player goes on")] public float BackTime = 0.25f;
    }
}
