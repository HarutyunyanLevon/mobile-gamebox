using System;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // Pieces that fly apart and fall. Units and seconds.
    [Serializable]
    public class ShardLook
    {
        public int Count = 6;
        public float Speed = 4, Up = 3, Gravity = 16;
        [Tooltip("Degrees per second")] public float Spin = 360;
        [Tooltip("Times the size of the picture")] public float MinSize = 0.4f, MaxSize = 0.7f;
        [Min(0.01f)] public float Life = 0.7f;
    }

    // How seal, string, envelope and ink come off. Times are in seconds.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Config/Blockers")]
    public class BlockersAsset : ScriptableObject
    {
        [Header("Wax seal")]
        [Tooltip("Smaller shows more of the picture under it")] public float SealSize = 0.75f;
        [Tooltip("After the rubber stamp of the clear that breaks it")] public float SealAfter = 0.08f;
        public ShardLook Wax = new() { Count = 7, Speed = 3.6f, Up = 3.2f, MinSize = 0.45f, MaxSize = 0.8f };
        public Color WaxGlow = new Color32(255, 96, 84, 255);
        public FlashLook SealFlash = new() { Time = 0.25f, From = 0.8f, To = 2.4f, Alpha = 0.55f };
        [Min(0.01f), Tooltip("A drop of wax comes or goes")] public float WaxDropTime = 0.2f;

        [Header("String")]
        public ShardLook String = new() { Count = 2, Speed = 3, Up = 4, Gravity = 18, Spin = 420, MinSize = 0.6f, MaxSize = 0.65f, Life = 0.65f };

        [Header("Envelope")]
        [Min(0.01f)] public float OpenTime = 0.32f;
        [Tooltip("How much of the open envelope is left. Before the first quarter it is shut")] public AnimationCurve OpenFade = Curves.Through((0, 1), (0.55f, 1), (1, 0));
        [Tooltip("Stamps that it slides down")] public AnimationCurve OpenFall = Curves.Through((0, 0), (0.4f, 0.03f), (1, 0.55f));

        [Header("Ink")]
        [Min(0.01f), Tooltip("From wet to dry and back")] public float InkTime = 0.28f;
        [Tooltip("Size of the wet shine while it comes")] public AnimationCurve InkSwell = Curves.Through((0, 0.85f), (0.7f, 1.05f), (1, 1));
    }
}
