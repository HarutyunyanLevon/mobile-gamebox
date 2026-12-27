using System;
using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // The pictures and colours of the board. How they move and when is in Content/Config. Lengths are in cells.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Look")]
    public class LookAsset : ScriptableObject
    {
        [Serializable]
        public class PieceLook
        {
            public string Id;
            public Sprite[] Sprites; // one per PieceColor, or without a colour one per part of its hp that is left, least first
            public Sprite[] Lights; // the same for what lights up on it, may be empty
            public Color[] Shards; // what it breaks into; empty = its own colour
        }

        public PieceLook[] Pieces;
        public Sprite[] Cracks; // by stage, for damaged pieces with one sprite
        public Color[] Colors; // by PieceColor

        [Header("Shared sprites")]
        public Sprite Board;
        public Sprite Selection, Glow, Ring, Smoke, Shard;
        public Sprite RocketHalf; // points to the right
        public float RocketHalfAt = 42f / 204; // where a half starts, from the middle of the whole rocket, as part of the picture
        public float SpriteReach = 1.5f; // a piece's sprite is this many times its body: room for shadow and halo
        public float BoardMargin = 0.45f, SelectionMargin = 0.3f; // around the cells and around a cell, in the sprites
        public float RingRadius = 0.8f; // inside its sprite

        public float PieceSize = 0.85f; // a piece's body in its cell

        [Header("Effects")]
        public Material Dissolve;
        public Material Shine, Outline, Swirl, Jelly, Lightning, Trail, Vignette, Spotlight;

        [Header("Light")]
        public Color Ember = new Color32(255, 120, 30, 255);
        public Color Core = new Color32(255, 250, 200, 255), BlastGlow = new Color32(255, 160, 40, 255), Gold = new Color32(255, 226, 120, 255);
        public Color Flame = new Color32(255, 140, 50, 255), Magic = new Color32(150, 190, 255, 255); // the trail of a rocket and of a butterfly
        public Color Smokes = new Color32(196, 160, 214, 255), Charged = new Color32(190, 130, 255, 255); // smoke, and the glow of a colour ball

        public PieceLook Of(PieceType type)
        {
            foreach (var look in Pieces)
                if (look.Id == type.Id) return look;
            throw new InvalidOperationException($"{name} has no look for piece '{type.Id}'");
        }

        public Color ColorOf(PieceColor? color) => color is { } c ? Colors[(int)c] : Color.white;

        // hp = the part that is left.
        public Sprite SpriteOf(PieceType type, PieceColor? color, float hp = 1)
        {
            var sprites = Of(type).Sprites;
            return type.HasColor ? sprites[(int)(color ?? default)] : sprites[Mathf.Clamp(Mathf.CeilToInt(hp * sprites.Length), 1, sprites.Length) - 1];
        }

        // 0 = whole; the last stage once less than one part of the stages is left.
        public Sprite CracksOf(PieceType type, int hp)
        {
            if (hp >= type.Hp || type.Hp <= 1 || (!type.HasColor && Of(type).Sprites.Length > 1)) return null;
            int stage = Mathf.Clamp(((type.Hp - hp) * Cracks.Length + type.Hp - 1) / type.Hp, 1, Cracks.Length);
            return Cracks[stage - 1];
        }

        // What lights up on it; null = nothing.
        public Sprite LightOf(PieceType type, PieceColor? color)
        {
            var lights = Of(type).Lights;
            return lights.Length == 0 ? null : lights[(int)(color ?? default)];
        }
    }
}
