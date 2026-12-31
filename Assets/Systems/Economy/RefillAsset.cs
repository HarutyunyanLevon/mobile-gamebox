using UnityEngine;

namespace Gamebox.Economy
{
    // The numbers of something that comes back one by one: lives, energy, sniffs.
    [CreateAssetMenu(menuName = "Gamebox/Refill")]
    public class RefillAsset : ScriptableObject
    {
        public string Id; // in saves: never change it
        public ItemAsset Item; // its title and icon, and how a reward names it
        [Min(1)] public int Most = 5; // that come back by themselves
        [Min(0)] public int Start = 5; // of a new player
        [Min(1), Tooltip("Until one comes back")] public float Seconds = 1200;
        [Tooltip("Off = real time, also while the app is closed. On = only while a game steps it")] public bool PlayTime;
        [Min(0), Tooltip("Coins for a pack, 0 = not for sale")] public int Price;
        [Min(1)] public int Pack = 1;
        public string Full; // instead of the time to the next one
    }
}
