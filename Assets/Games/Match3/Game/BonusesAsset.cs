using Gamebox.Match3.Rules;
using UnityEngine;

namespace Gamebox.Match3
{
    // Single bonuses: what makes and drops them, how strong they are, and how they look. Lengths are in cells, times in seconds, angles in radians.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Bonuses")]
    public class BonusesAsset : ScriptableObject
    {
        public BonusRules Rules = new();

        [Header("Waiting")]
        public float HeatSpeed = 4, HeatAmount = 0.45f; // the light of a bomb, butterfly or ball
        public float GlintTime = 2.2f, GlintSweep = 0.4f, GlintAlpha = 0.6f; // a rocket's stripes: every GlintTime, for this part of it

        [Header("Rocket")]
        public float TrailLength = 3, BeamWidth = 1.25f, BeamCoreWidth = 0.42f, BeamHead = 1.5f, BeamCoreHead = 0.6f;
        public float BeamFlashSize = 2.4f, BeamFlashTime = 0.2f;

        [Header("Bomb")]
        public float SwellScale = 1.25f, SwellGlowSize = 2.5f; // before its blast
        public float BlastTime = 0.35f, BlastFlashTime = 0.25f, BlastCoreTime = 0.2f;
        public float BlastFlashSize = 1.37f, BlastCoreSize = 0.7f; // times the width of the blast

        [Header("Butterfly")]
        public float FlySize = 1.2f, FlapSpeed = 26, FlapNarrow = 0.35f, FlySway = 0.11f, FlySwaySpeed = 9, FlyLean = 0.4f, FlyGlowSize = 1.6f;

        [Header("Paint and colour ball")]
        public float SplashTime = 0.35f, SplashSize = 4.1f; // paint
        public float ZapTime = 0.22f; // a colour ball's beam to one candy
    }
}
