using System;
using UnityEngine;

namespace Gamebox.Tiles
{
    // The sounds of a level. How loud they are is in the files.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Config/Sounds")]
    public class SoundsAsset : ScriptableObject
    {
        [Serializable]
        public class Cue
        {
            [Tooltip("One of them, never the same twice")] public AudioClip[] Clips = Array.Empty<AudioClip>();
            [Tooltip("Seconds before it may sound again, 0 = the usual")] public float Gap;
            [Tooltip("Higher or lower at random, 0.05 = 5%")] public float Spread;
            [NonSerialized] public int Last = -1;
        }

        [Header("Tap")]
        public Cue Pick = new() { Spread = 0.05f };
        public Cue Land = new();
        public Cue Pair = new();
        public Cue Refuse = new();
        public Cue Freed = new() { Gap = 0.03f, Spread = 0.06f };
        [Header("Clear")]
        public Cue Clear = new();
        [Tooltip("x2 to x6, with the thump")] public AudioClip[] Express = Array.Empty<AudioClip>();
        public Cue Gold = new();
        public Cue Wings = new() { Spread = 0.05f };
        public Cue CourierDrop = new() { Spread = 0.03f };
        [Header("Blockers")]
        public Cue Seal = new();
        public Cue String = new();
        public Cue Envelope = new();
        public Cue InkDry = new();
        public Cue InkWet = new();
        [Header("Boosters")]
        public Cue Undo = new();
        public Cue TakeOut = new();
        public Cue Shuffle = new();
        public Cue Magnet = new();
        [Header("End")]
        [Tooltip("The last three stamps land")] public AudioClip[] LastThree = Array.Empty<AudioClip>();
        public Cue Won = new();
        [Tooltip("One for each star")] public AudioClip[] Stars = Array.Empty<AudioClip>();
        public Cue Lost = new();

        // They are not loaded with the scene. Without this the first of each is late.
        public void Load()
        {
            foreach (var cue in new[] { Pick, Land, Pair, Refuse, Freed, Clear, Gold, Wings, CourierDrop, Seal, String, Envelope, InkDry, InkWet, Undo, TakeOut, Shuffle, Magnet, Won, Lost }) Load(cue.Clips);
            Load(Express);
            Load(LastThree);
            Load(Stars);
        }

        static void Load(AudioClip[] clips)
        {
            foreach (var clip in clips) clip.LoadAudioData();
        }
    }
}
