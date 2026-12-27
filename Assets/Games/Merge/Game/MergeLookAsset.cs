using System;
using System.Collections.Generic;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Merge
{
    // How the board looks. Lengths are in cells, times in seconds.
    [CreateAssetMenu(menuName = "Gamebox/Merge/Look")]
    public class MergeLookAsset : ScriptableObject
    {
        [Serializable]
        public class KindLook
        {
            public string Kind; // a chain or a generator
            public Sprite[] Sprites; // one per level, or one for all
            public Color[] Shards; // what flies off when two merge
        }

        public KindLook[] Kinds;

        [Header("Shared sprites")]
        public Sprite Board;
        public Sprite Selection, Glow, Ring, Bubble, Clock;
        public Sprite[] Weeds; // by how many merges are left
        public float BoardMargin = 0.45f, SelectionMargin = 0.3f, RingRadius = 0.8f; // in the sprites: around the cells, around a cell, inside the ring's

        [Header("Pieces")]
        public float PieceSize = 0.98f;
        public float HeldSize = 1.18f, HeldLift = 0.25f; // under the finger
        public float FlyTime = 0.32f, FlyHeight = 0.9f, SlideTime = 0.16f, PopTime = 0.28f, PopOvershoot = 2.2f;
        public float WobbleTime = 0.28f, WobbleDepth = 0.14f;
        public Color Resting = new Color32(140, 130, 170, 255);
        public float ClockSize = 0.42f, BubbleSize = 1.06f, BubbleBob = 0.04f, BubbleSpeed = 2.4f;
        public float BreathSize = 1.25f, BreathAlpha = 0.35f, BreathSpeed = 2.6f; // a generator that can be tapped
        public float WantedAlpha = 0.55f; // behind what an order asks for
        public float MatchAlpha = 0.75f, MatchSpeed = 7; // where the held one can merge
        public float LevelDot = 0.2f;
        public float HintLean = 0.16f, HintLeanTime = 0.7f, HintPause = 0.9f;

        [Header("Effects")]
        public Color Gold = new Color32(255, 226, 120, 255);
        public Color Leaf = new Color32(120, 200, 90, 255), Ready = new Color32(120, 255, 150, 255), Match = new Color32(255, 240, 160, 255), Air = new Color32(200, 235, 255, 255);
        public float FlashSize = 2.1f, FlashTime = 0.25f, RingTime = 0.35f;
        public int BurstCount = 10, BurstPerLevel = 3, WeedCount = 12;
        public float BurstSpeed = 4.6f;
        public GrainLook Grain = new() { MinSize = 0.1f, MaxSize = 0.24f, MinLife = 0.3f, MaxLife = 0.6f, Spin = 500 };

        Dictionary<string, KindLook> _byKind;

        void OnValidate() => _byKind = null;

        public KindLook Of(string kind)
        {
            if (_byKind == null)
            {
                _byKind = new Dictionary<string, KindLook>();
                foreach (var look in Kinds) _byKind[look.Kind] = look;
            }
            return _byKind.TryGetValue(kind, out var found) ? found : throw new InvalidOperationException($"{name} has no look for '{kind}'");
        }

        public Sprite SpriteOf(string kind, int level)
        {
            var sprites = Of(kind).Sprites;
            return sprites[Mathf.Min(level, sprites.Length) - 1];
        }
    }
}
