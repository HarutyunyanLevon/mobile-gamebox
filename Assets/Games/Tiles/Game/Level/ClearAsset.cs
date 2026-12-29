using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // Three of a kind: together, string, rubber stamp, mail bag. Times are in seconds, lengths in stamps.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Config/Clear")]
    public class ClearAsset : ScriptableObject
    {
        [Header("From the landing of the third. The sound Clear has its thump at 0.17 and the bag at 0.37")]
        [Min(0.01f), Tooltip("They are one stack")] public float TogetherTime = 0.12f;
        [Tooltip("Way from their slots (0) to the middle (1)")] public AnimationCurve Together = Curves.Through((0, 0), (0.15f, -0.06f), (1, 1));
        [Tooltip("The stack lies so much higher, so that the shelf under it can be read")] public float Lift = 0.55f;
        [Tooltip("How far each lies beside the one under it")] public float Stack = 0.05f;
        public float TieAt = 0.1f;
        [Min(0.01f)] public float TieTime = 0.08f;
        [Tooltip("Size of the string")] public AnimationCurve Tie = Curves.Through((0, 1.5f), (0.7f, 0.94f), (1, 1));
        [Tooltip("The rubber stamp hits")] public float StampAt = 0.17f;
        public float BagAt = 0.39f;

        [Header("Rubber stamp")]
        [Min(0.01f), Tooltip("Before and after the hit")] public float RubberTime = 0.12f;
        [Tooltip("Height, the hit is in the middle")] public AnimationCurve RubberHeight = Curves.Through((0, 1.5f), (0.5f, 0), (0.62f, 0.02f), (1, 1.3f));
        public AnimationCurve RubberFade = Curves.Through((0, 0), (0.2f, 1), (0.8f, 1), (1, 0));
        public float RubberSize = 0.95f;
        public Color MarkColor = new Color32(122, 32, 64, 235);
        public float MarkSize = 0.8f;
        [Tooltip("The bundle is pressed flat")] public float PressDepth = 0.2f;
        [Min(0.01f)] public float PressTime = 0.18f;
        public FlashLook Dust = new() { Time = 0.32f, From = 0.8f, To = 2.1f, Alpha = 0.45f };
        public Color DustColor = new Color32(255, 232, 200, 255);

        [Header("Into the bag")]
        [Tooltip("Way to the bag")] public AnimationCurve Drop = Curves.Through((0, 0), (0.35f, 0.12f), (1, 1));
        [Tooltip("Upwards")] public AnimationCurve DropRise = Curves.Through((0, 0), (0.35f, 0.7f), (1, 0));
        public AnimationCurve DropSize = Curves.Through((0, 1), (0.35f, 1.08f), (1, 0.42f));
        [Tooltip("Degrees")] public float DropTurn = 24;
        [Tooltip("The mouth of the bag over its foot, part of its height")] public float BagMouth = 0.72f;
        public float BagDepth = 0.12f;
        [Min(0.01f)] public float BagTime = 0.28f;
    }
}
