using System;
using UnityEngine;

namespace Gamebox.Tiles
{
    // The pictures of a level and where they are, and the assets that say how all of it moves and sounds.
    // Places are in units from the middle of the screen, y down. The camera shows at least 8.5 x 15.11.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Config/Look")]
    public class TilesLookAsset : ScriptableObject
    {
        // Stamps side by side. More than Slots move closer together.
        [Serializable]
        public class Row
        {
            public Vector2 Middle;
            public float Step = 1.137f, Size = 0.944f; // from stamp to stamp, and of a stamp
            public int Slots = 7;
        }

        [Header("How things move and sound")]
        public MovementAsset Movement;
        public ClearAsset Clear;
        public GoldAsset Gold;
        public BlockersAsset Blockers;
        public ExpressAsset Express;
        public WarningAsset Warning;
        public ScreenAsset Screen;
        public EndingAsset Ending;
        public HintsAsset Hints;
        public SoundsAsset Sounds;

        [Header("Stamps, in the order of the album, the gold one last")]
        public Sprite[] Faces;

        [Header("On a stamp, in its frame")]
        public Sprite Seal;
        public Sprite Envelope;
        public Sprite EnvelopeOpen;
        public Sprite InkWet;
        public Sprite InkDry;
        public Sprite StringAcross;
        public Sprite StringDown;
        public Sprite Bundle;
        public Sprite GoldLight;

        [Header("Loose")]
        public Sprite WaxDrop;
        public Sprite[] Wax;
        public Sprite[] StringEnds;
        public Sprite[] Paper;
        public Sprite[] Pigeon; // wings up, middle, down
        public Sprite Rubber;
        public Sprite Mark;

        [Header("Room")]
        public Sprite Shelf;
        public Sprite Mat;
        public Sprite BagOpen;
        public Sprite BagClosed;
        public Sprite Postmark;
        public Sprite Star;

        [Header("Light")]
        public Sprite SlotLight;
        public Sprite Rays;
        public Sprite Ring;
        public Sprite Streak;
        public Sprite Glow;
        public Sprite Smoke;

        [Header("Places")]
        [Tooltip("Pixels of the pictures in one unit")] public float PxPerUnit = 127;
        [Tooltip("Pixels of a picture that the block of a stamp fills")] public float BlockPx = 226;
        [Tooltip("The pile is as large as fits. Its top moves down under the score plate")] public Rect PileArea = new(-4, -5.2f, 8, 8.1f);
        [Tooltip("But no stamp is larger")] public float LargestTile = 1.4f;
        public Row Out = new() { Middle = new Vector2(0, 3.67f), Step = 1.087f, Size = 0.89f };
        public Row Tray = new() { Middle = new Vector2(0, 5.18f) };
        public Vector2 ShelfAt = new(0, 5.2f);
        public Vector2 MatAt = new(0, 3.7f);
        [Tooltip("Of a drop of wax, in stamps from the middle")] public Vector2 WaxDropAt = new(-0.336f, 0.195f);
        [Tooltip("Half stamps: a finger this far beside a free one still takes it")] public float Slack = 0.35f;

        [Header("Covered stamps")]
        [Tooltip("Under none, one, two, three and more others")] public Color[] Shades = { Color.white, new(0.68f, 0.6f, 0.65f), new(0.57f, 0.49f, 0.55f), new(0.48f, 0.4f, 0.47f) };
    }
}
