using System;
using Gamebox.Core;
using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // What a hit does to the whole screen, by how strong it is.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Screen")]
    public class ScreenAsset : ScriptableObject
    {
        public enum Buzz { None, Tick, Click, Heavy }

        [Serializable]
        public class Strength
        {
            [Tooltip("How far the board shakes, in cells")] public float Shake;
            [Tooltip("How far it turns while it shakes, in degrees")] public float Roll;
            [Tooltip("Seconds until the shake is over")] public float ShakeTime;
            [Tooltip("Seconds the game stands still at the hit. At most 0.09")] public float Freeze;
            [Tooltip("Size of the wave that bends the picture, 1 = as below, 0 = none")] public float Wave;
            [Range(0, 1), Tooltip("Light over the whole board, 0 = none")] public float Flash;
            [Tooltip("Vibration of the phone")] public Buzz Buzz;
            [Range(0, 1), Tooltip("How loud its sound is")] public float Volume = 0.8f;
        }

        const float LongestFreeze = 0.09f;

        [Header("Strengths, 0 (a tap) to 6 (two colour balls)")]
        public Strength[] Strengths =
        {
            new(),
            new() { Buzz = Buzz.Tick },
            new() { Buzz = Buzz.Click, Volume = 0.85f },
            new() { Shake = 0.06f, Roll = 0.2f, ShakeTime = 0.35f, Buzz = Buzz.Click, Volume = 0.9f },
            new() { Shake = 0.16f, Roll = 0.7f, ShakeTime = 0.42f, Freeze = 0.055f, Wave = 1, Flash = 0.3f, Buzz = Buzz.Heavy, Volume = 0.95f },
            new() { Shake = 0.24f, Roll = 1.2f, ShakeTime = 0.6f, Freeze = 0.075f, Wave = 1.3f, Flash = 0.45f, Buzz = Buzz.Heavy, Volume = 1 },
            new() { Shake = 0.3f, Roll = 1.6f, ShakeTime = 0.85f, Freeze = 0.09f, Wave = 1.4f, Buzz = Buzz.Heavy, Volume = 1 },
        };

        [Header("Which strength a moment has. Bombs and combos have theirs in the rules of Bonuses and Combos")]
        [Range(0, 6)] public int Match = 1;
        [Range(0, 6)] public int BonusForms = 2, Rocket = 3, ButterflyHits = 2, Paint = 3, ColorBall = 4, LargePieceGoes = 3, FinaleBonus = 2;

        [Header("Shake")]
        [Tooltip("Several shakes together are never more than this, in cells and degrees")] public float MostShake = 0.32f;
        public float MostRoll = 1.8f;
        [Tooltip("Swings per second")] public float ShakeSpeed = 17;
        [Tooltip("How often it swings all the way: 2 = seldom, 5 = hard, from end to end")] public float ShakeSharpness = 3;
        [Tooltip("How much of a shake is left over its time")] public AnimationCurve ShakeFade = Curves.Through((0, 1), (0.2f, 0.72f), (0.5f, 0.28f), (1, 0));

        [Header("Freeze")]
        [Tooltip("Seconds after a freeze without another freeze, wave or flash, unless it is a stronger hit")] public float FreezeRest = 0.3f;

        [Header("Wave")]
        public WaveLook Wave = new();

        [Header("Flash, spreading from the hit")]
        public Color FlashColor = new Color32(255, 236, 196, 255);
        public FlashLook Flash = new() { Time = 0.2f, From = 15, To = 24, Fade = Curves.Through((0, 1), (0.2f, 0.6f), (0.55f, 0.15f), (1, 0)) };

        [Header("Dark all around, before a combo and while a colour ball works")]
        public Color DarkColor = new Color32(15, 5, 36, 255);
        [Tooltip("Cells across. The light spot in the middle is a small part of it")] public float DarkSize = 30;

        [Header("Red edge in the last seconds or moves")]
        public Color HurryColor = new Color32(255, 26, 56, 255);
        [Tooltip("Strength over the second after each tick or move")] public AnimationCurve HurryBeat = Curves.Through((0, 0.24f), (0.08f, 0.36f), (0.4f, 0.26f), (1, 0.24f));
        [Tooltip("Times that, where moves are the limit: they last longer than seconds")] public float HurryByMoves = 0.7f;
        [Tooltip("Seconds until it is all there, or gone")] [Min(0.01f)] public float HurryFade = 0.5f;

        [Header("With the setting Reduce motion: no shake, freeze, wave and flash")]
        [Range(0, 1), Tooltip("How much is left of pushes and pulls")] public float ReducedPush = 0.35f;
        [Range(0, 1), Tooltip("And of the light and the rings of blasts, combos and colour balls")] public float ReducedLight = 0.3f;

        public Strength Of(int strength) => Strengths[Mathf.Clamp(strength, 0, Strengths.Length - 1)];
        public float FreezeOf(int strength) => Mathf.Min(Of(strength).Freeze, LongestFreeze);

        public int StrengthOf(SimEvent e) => e switch
        {
            Exploded x => x.Strength,
            Matched => Match,
            Created or Dropped or Transformed => BonusForms,
            Launched => Rocket,
            Fired { Effect: Effect.Color } => ColorBall,
            Fired => BonusForms,
            ComboStarted => ColorBall,
            Painted => Paint,
            Rules.FinaleBonus or FinaleStarted or FinaleEnded => FinaleBonus,
            _ => 0,
        };
    }
}
