using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // The gold stamp, its clear and the pigeons it calls. Times are in seconds.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Config/Gold")]
    public class GoldAsset : ScriptableObject
    {
        [Header("It always sparkles")]
        [Min(0.01f)] public float SparkleTime = 1.6f;
        public AnimationCurve Sparkle = Curves.Through((0, 0.45f), (0.3f, 1), (0.6f, 0.6f), (1, 0.45f));

        [Header("Clear")]
        public Color Color = new Color32(255, 206, 84, 255);
        public FlashLook Glow = new() { Time = 0.3f, From = 1.2f, To = 3.4f, Alpha = 0.7f };
        public FlashLook Rays = new() { Time = 0.55f, From = 1.5f, To = 4.6f, Alpha = 0.45f };
        public FlashLook Ring = new() { Time = 0.5f, From = 1, To = 6.5f, Alpha = 0.55f };

        [Header("Pigeons")]
        [Tooltip("After the rubber stamp")] public float FirstAfter = 0.12f;
        public float Gap = 0.15f;
        [Min(0.01f)] public float ComeTime = 0.36f;
        [Min(0.01f)] public float CarryTime = 0.42f;
        [Min(0.01f)] public float LeaveTime = 0.45f;
        [Tooltip("Units from the stamp, out of the picture")] public Vector2 ComeFrom = new(-9, -2.5f);
        [Tooltip("Units from the place beside the pile")] public Vector2 LeaveTo = new(9, -3.5f);
        public AnimationCurve Come = Curves.Through((0, 0), (0.6f, 0.8f), (1, 1));
        public AnimationCurve Leave = Curves.Through((0, 0), (0.4f, 0.2f), (1, 1));
        [Tooltip("Times the size of the picture")] public float Size = 0.62f;
        [Tooltip("Units over the stamp it carries")] public float Above = 0.98f;
        [Min(0.01f), Tooltip("One beat of the wings")] public float FlapTime = 0.2f;
    }
}
