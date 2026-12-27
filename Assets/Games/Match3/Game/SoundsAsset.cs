using Gamebox.Match3.Rules;
using UnityEngine;

namespace Gamebox.Match3
{
    [CreateAssetMenu(menuName = "Gamebox/Match3/Sounds")]
    public class SoundsAsset : ScriptableObject
    {
        public AudioClip Select, Swap, Bonk, Land, Sparkle, Beam, Fuse, Boom, Tick, LastTick, Shuffle, Crack, Break, Splat, Collect, Ooze, Recolor, Flutter, Splash, Zap, Bite, Party, Win, GameOver;
        public AudioClip[] Pops; // one for each combo step
        public float LandGap = 0.12f; // seconds before the next landing sounds

        public AudioClip Of(SimEvent e) => e switch
        {
            Collected => Collect,
            Killed { Type: { Id: "cake" } } => Party,
            Killed { Type: { Layer: Layer.Bottom } } or Killed { Type: { Act: Act.Spread } } => Splat,
            Killed { Type: { CanMatch: false, IsBonus: false } } => Break,
            Killed k => Pops[Mathf.Clamp(k.Chain, 1, Pops.Length) - 1],
            Damaged { Type: { Id: "cake" } } => Bite,
            Damaged => Crack,
            Spread => Ooze,
            Recolored => Recolor,
            Landed => Land,
            Created or Dropped or ComboStarted or Transformed or FinaleBonus => Sparkle,
            FinaleStarted => Party,
            Fired { Effect: Effect.Bomb } => Fuse,
            Launched => Beam,
            Fired { Effect: Effect.Fly } => Flutter,
            Fired { Effect: Effect.Color } => Zap,
            Painted => Splash,
            Exploded => Boom,
            SwappedBack => Bonk,
            ReshuffleStarted => Shuffle,
            _ => null,
        };
    }
}
