using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // Clears close together. Times are in seconds.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Config/Express")]
    public class ExpressAsset : ScriptableObject
    {
        [Header("Label at the shelf, from x2")]
        [Min(0.01f)] public float LabelTime = 0.85f;
        public AnimationCurve LabelSize = Curves.Through((0, 0.8f), (0.1f, 1.2f), (0.24f, 1), (0.85f, 1), (1, 0.9f));
        public AnimationCurve LabelFade = Curves.Through((0, 0.7f), (0.04f, 1), (0.75f, 1), (1, 0));
        [Tooltip("Pixels upwards")] public AnimationCurve LabelRise = Curves.Through((0, 0), (0.3f, 12), (1, 46));
        [Tooltip("Larger with each step")] public float LabelGrows = 0.12f;
        [Tooltip("Size of a line of words there")] public float LineSize = 0.6f;
        [Tooltip("And how long it can be read")] public float LineTime = 1.6f;
        [Tooltip("x2, x3, x4, x5 and more")] public Color[] Colors = { new Color32(255, 240, 190, 255), new Color32(255, 214, 72, 255), new Color32(255, 158, 58, 255), new Color32(255, 112, 150, 255) };

        [Header("Score plate")]
        [Min(0.01f)] public float PopTime = 0.3f;
        public AnimationCurve Pop = Curves.Through((0, 1), (0.3f, 1.35f), (1, 1));
        [Tooltip("The part of the missing points that is counted in a second, and at least so many points")] public float CountSpeed = 8;
        public float SlowestCount = 200;

        [Header("Light along the shelf")]
        public int StreakFrom = 3;
        [Min(0.01f)] public float StreakTime = 0.4f;
        [Tooltip("Units")] public Vector2 StreakSize = new(4.2f, 1.7f);
        public AnimationCurve StreakFade = Curves.Through((0, 0), (0.3f, 0.8f), (0.7f, 0.8f), (1, 0));

        [Header("Confetti of paper")]
        public int ConfettiFrom = 4;
        public ShardLook Confetti = new() { Count = 26, Speed = 6, Up = 8, Gravity = 14, Spin = 500, MinSize = 0.5f, MaxSize = 0.9f, Life = 1.3f };
        public Color[] ConfettiColors = { new Color32(255, 246, 224, 255), new Color32(236, 92, 110, 255), new Color32(255, 206, 84, 255), new Color32(104, 178, 240, 255), new Color32(122, 204, 142, 255) };

        [Header("The bag jumps")]
        public int JumpFrom = 5;
        [Min(0.01f)] public float JumpTime = 0.45f;
        [Tooltip("Units")] public AnimationCurve Jump = Curves.Through((0, 0), (0.4f, 0.6f), (0.8f, 0), (0.9f, 0.08f), (1, 0));
    }
}
