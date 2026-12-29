using System;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Tiles
{
    // How the pile and the tray look and move. Places are from the middle of the screen, y down. The camera shows at least 8.5 x 15.11.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Look")]
    public class TilesLookAsset : ScriptableObject
    {
        // Tiles side by side. More than Slots move closer together.
        [Serializable]
        public class Row
        {
            public Vector2 Middle;
            public float Step = 1.15f, Size = 1.1f; // from tile to tile, and of a tile
            public int Slots = 7;
        }

        public Sprite[] Faces; // whole tiles, by kind
        public Sprite Slot;

        [Header("Places")]
        public Rect PileArea = new(-4, -5.4f, 8, 8.4f); // the pile is as large as fits, but
        public float LargestTile = 1.4f; // no tile is larger
        public Row Out = new() { Middle = new Vector2(0, 3.7f) }, Tray = new() { Middle = new Vector2(0, 5.2f) };
        [Tooltip("Half tiles: a finger this far beside a free tile still takes it")] public float Slack = 0.35f;

        [Header("Flight")]
        [Min(0.01f), Tooltip("Seconds")] public float FlyTime = 0.3f;
        [Tooltip("From where it was (0) to its place (1), over the flight")] public AnimationCurve Fly = Curves.Through((0, 0), (0.3f, 0.4f), (0.7f, 0.9f), (1, 1));
        [Tooltip("Tiles upwards, over the flight")] public AnimationCurve Rise = Curves.Through((0, 0), (0.4f, 0.5f), (1, 0));
        [Tooltip("Times its size, over the flight")] public AnimationCurve Swell = Curves.Through((0, 1), (0.3f, 1.15f), (1, 1));
        [Tooltip("Slots per second, when its neighbours make room")] public float SlideSpeed = 12;

        [Header("Landing and clearing")]
        [Min(0.01f)] public float LandTime = 0.2f;
        public float LandDepth = 0.12f;
        [Min(0.01f)] public float PopTime = 0.22f;
        [Tooltip("Times its size, from the landing of the third one until they are gone")] public AnimationCurve Pop = Curves.Through((0, 1), (0.35f, 1.2f), (1, 0));

        [Header("Covered tiles")]
        public Color Covered = new Color32(130, 130, 145, 255);
        [Min(0.01f)] public float LightTime = 0.18f; // when it is freed
        [Min(0.01f)] public float ShakeTime = 0.3f; // when it is tapped
        public float ShakeWidth = 0.08f; // tiles
    }
}
