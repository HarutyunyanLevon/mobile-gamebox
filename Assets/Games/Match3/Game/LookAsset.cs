using System;
using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // How the board looks. Lengths are in cells, times in seconds, angles in radians.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Look")]
    public class LookAsset : ScriptableObject
    {
        [Serializable]
        public class PieceLook
        {
            public string Id;
            public Sprite[] Sprites; // one per PieceColor, or one per part of its hp that is left, least first
            public Sprite[] Lights; // one per PieceColor: what lights up on it, may be empty
            public Color[] Shards; // what it breaks into; empty = its own colour
        }

        public PieceLook[] Pieces;
        public Sprite[] Cracks; // by stage, for damaged pieces with one sprite
        public Color[] Colors; // by PieceColor

        [Header("Shared sprites")]
        public Sprite Board;
        public Sprite Selection, Glow, Ring, Streak;
        public float SpriteReach = 1.5f; // a piece's sprite is this many times its body: room for shadow and halo
        public float BoardMargin = 0.45f, SelectionMargin = 0.3f; // around the cells and around a cell, in the sprites
        public float RingRadius = 0.8f; // inside its sprite

        [Header("Pieces")]
        public float PieceSize = 0.85f;
        public float PulseSpeed = 10, PulseAmount = 0.1f; // the selected one
        public float DeathPopScale = 1.2f, DeathPopPart = 0.3f;
        public float GrowOvershoot = 1.3f;
        public float FallStretch = 0.08f, LandSquash = 0.12f, SwapStretch = 0.05f, WobbleTime = 0.25f; // stretches are parts of its height
        public float JellyWobble = 0.035f, JellySpeed = 3, SlimeWobble = 0.05f, SlimeSpeed = 4.2f;
        public float OozeTime = 0.45f, OozeStretch = 0.5f; // a new slime flows out of the one beside it
        public float HeatSpeed = 4, HeatAmount = 0.45f; // a bomb's core
        public float GlintTime = 2.2f, GlintSweep = 0.4f, GlintAlpha = 0.6f; // a line's stripes: every GlintTime, for this part of it
        public float WarnTime = 1, WarnByMoves = 0.45f, WarnSpeed = 14; // a chameleon before it changes
        public float HintLean = 0.16f, HintLeanTime = 0.7f, HintPause = 0.9f; // the candies of a possible swap lean to each other twice, then rest

        [Header("Effects")]
        public Color Ember = new Color32(255, 120, 30, 255);
        public Color Core = new Color32(255, 250, 200, 255), BlastGlow = new Color32(255, 160, 40, 255), Gold = new Color32(255, 226, 120, 255);
        public float MatchFlashSize = 2.1f, MatchFlashTime = 0.22f, MatchFlashAlpha = 0.8f;
        public float TrailLength = 3, BeamWidth = 1.25f, BeamCoreWidth = 0.42f, BeamHead = 1.5f, BeamCoreHead = 0.6f;
        public float BeamFlashSize = 2.4f, BeamFlashTime = 0.2f;
        public float SwellScale = 1.25f, SwellGlowSize = 2.5f; // a fired bomb before its blast
        public float BlastTime = 0.35f, BlastFlashSize = 4.1f, BlastFlashTime = 0.25f, BlastCoreSize = 2.1f, BlastCoreTime = 0.2f;
        public float ShakeSize = 0.05f, ShakeTime = 0.2f, ShakeSpeed = 110, ShakeTurn = 9;
        public float SplashTime = 0.35f, SplashSize = 4.1f; // paint
        public float ZapTime = 0.22f; // a colour ball's beam to one candy
        public float FlySize = 1.2f, FlapSpeed = 26, FlapNarrow = 0.35f, FlySway = 0.11f, FlySwaySpeed = 9, FlyLean = 0.4f, FlyGlowSize = 1.6f; // a butterfly
        public float DropHop = 5.2f, DropFall = 26, DropScale = 1.2f, DropDepth = 14; // a collected piece hops and falls off the screen

        [Header("Sugar grains")]
        public int BurstCount = 12;
        public int BlastCount = 36, ChipCount = 9;
        public float BurstSpeed = 5.4f, BlastSpeed = 7.75f, SparkSpeed = 1.6f, SparkRate = 90, DustSpeed = 0.75f, DustRate = 70; // rates per second
        public float GrainMinSize = 0.11f, GrainMaxSize = 0.28f, GrainMinLife = 0.3f, GrainMaxLife = 0.6f, GrainSpin = 700; // degrees per second

        [Header("Points")]
        public int MaxPoints = 16;
        public float PointsLife = 0.9f, PointsMergeTime = 0.15f, PointsRise = 0.55f, PointsBounce = 0.6f, PointsWhiteness = 0.6f;
        public Vector2 PointsGap = new(1.5f, 0.65f); // between two numbers
        public float BounceDamping = 11, BounceSpeed = 22;

        public GrainLook Grain => new() { MinSize = GrainMinSize, MaxSize = GrainMaxSize, MinLife = GrainMinLife, MaxLife = GrainMaxLife, Spin = GrainSpin };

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

        // A scale that starts at 1 + amount and swings to rest at 1.
        public float Bounce(float age, float amount) => 1 + amount * Mathf.Exp(-age * BounceDamping) * Mathf.Cos(age * BounceSpeed);
    }
}
