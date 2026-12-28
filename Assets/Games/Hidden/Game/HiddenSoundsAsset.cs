using System;
using Gamebox.Hidden.Rules;
using UnityEngine;

namespace Gamebox.Hidden
{
    // When each plays: Tools/HiddenObject/SOUNDS.md.
    [CreateAssetMenu(menuName = "Gamebox/Hidden/Sounds")]
    public class HiddenSoundsAsset : ScriptableObject
    {
        [Serializable]
        public class PartSound { public string Name; public AudioClip Clip; } // a part that opens

        public AudioClip[] Finds, Misses; // Finds: by combo
        public PartSound[] Parts;
        public AudioClip Fly, Stamp, Thanks, Close, Whistle, ComboDown, Sniff, Bark, Purr, Oddity, Cuckoo, Restore, Finish, Star, Rank;
        public AudioClip Knock; // of the hammer, and of the clock in the last seconds of a rush hour
        public AudioClip Day, Evening; // loops
        public string CuckooRepair = "clock"; // the repair after which Cuckoo calls

        int _lastMiss;

        public AudioClip Of(HiddenEvent e) => e switch
        {
            Found f => Finds[Mathf.Clamp(f.Combo, 1, Finds.Length) - 1],
            Missed => Miss(),
            CloseMiss => Close,
            Calmed or RushFinished => Whistle,
            Opened o => Array.Find(Parts, p => p.Name == o.Part)?.Clip,
            Hinted => Sniff,
            DogWagged => Bark,
            LessonStarted { Lesson: Lesson.Dog } => Bark,
            CatFound => Purr,
            OddityFound => Oddity,
            Repaired => Restore,
            _ => null,
        };

        // Never the same one twice in a row.
        AudioClip Miss() => Misses[_lastMiss = (_lastMiss + UnityEngine.Random.Range(1, Misses.Length)) % Misses.Length];
    }
}
