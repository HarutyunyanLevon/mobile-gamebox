using System;
using Gamebox.Match3.Rules;
using UnityEngine;

namespace Gamebox.Match3
{
    // How loud each one is comes from its strength, see Screen.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Sounds")]
    public class SoundsAsset : ScriptableObject
    {
        [Header("Playing")]
        public AudioClip Select;
        public AudioClip Swap, Refuse, Land, Tick, LastTick, Shuffle, Win, GameOver;
        [Tooltip("One for each step of a cascade")] public AudioClip[] Pops;

        [Header("Bonuses")]
        public AudioClip Merge;
        public AudioClip Sparkle, Rocket, BombCharge, BoomBig, BoomHuge, Flutter, Carry, BallCharge, ZapHit, Transform, ComboStart, Splash;

        [Header("Finale")]
        public AudioClip FinaleStart;
        public AudioClip FinaleEnd;
        [Tooltip("One for each bonus, rising")] public AudioClip[] FinaleBonus;

        [Header("Other pieces")]
        public AudioClip Crack;
        public AudioClip Break, Splat, Collect, Ooze, Recolor, Bite, Party;

        [Header("Seconds before the same one may sound again")]
        public float LandGap = 0.12f;
        public float ZapGap = 0.025f, RocketGap = 0.08f, HugeGap = 0.3f;
        [Tooltip("A blast this strong takes BoomHuge")] public int HugeFrom = 5;

        public AudioClip Of(SimEvent e) => e switch
        {
            Collected => Collect,
            Killed { Type: { Id: "cake" } } => Party,
            Killed { Type: { Layer: Layer.Bottom } } or Killed { Type: { Act: Act.Spread } } => Splat,
            Killed { Type: { CanMatch: false, IsBonus: false } } => Break,
            Killed { Type: { Combines: true } } => null, // it fires
            Killed k => Pops[Mathf.Clamp(k.Chain, 1, Pops.Length) - 1],
            Damaged { Type: { Id: "cake" } } => Bite,
            Damaged => Crack,
            Spread => Ooze,
            Recolored => Recolor,
            Landed => Land,
            Created => Merge,
            Dropped => Sparkle,
            Fired { Effect: Effect.Bomb } => BombCharge,
            Fired { Effect: Effect.Fly } => Flutter,
            Fired { Effect: Effect.Color } => BallCharge,
            Launched => Rocket,
            Exploded x => x.Strength >= HugeFrom ? BoomHuge : BoomBig,
            ComboStarted => ComboStart,
            Zapped => ZapHit,
            Transformed => Transform,
            Painted => Splash,
            SwappedBack => Refuse,
            ReshuffleStarted => Shuffle,
            FinaleStarted => FinaleStart,
            Rules.FinaleBonus f => FinaleBonus[Mathf.Clamp(f.Index, 0, FinaleBonus.Length - 1)],
            FinaleEnded => FinaleEnd,
            _ => null,
        };

        // 0 = the usual.
        public float GapOf(SimEvent e) => e switch { Landed => LandGap, Zapped => ZapGap, Launched => RocketGap, Exploded x when x.Strength >= HugeFrom => HugeGap, _ => 0 };

        // A sound that leads up to something ends with it: faster, and so higher, if there is less time.
        public float PitchOf(SimEvent e, GameConfig rules) => e switch
        {
            Fired { Effect: Effect.Bomb } => Fit(BombCharge, rules.Bonuses.BombDelay),
            Fired { Effect: Effect.Color } => Fit(BallCharge, rules.Bonuses.ColorCharge),
            ComboStarted => Fit(ComboStart, rules.Combos.MergeTime),
            _ => 1,
        };

        static float Fit(AudioClip clip, float time) => clip != null && time > 0 ? clip.length / time : 1;
    }
}
