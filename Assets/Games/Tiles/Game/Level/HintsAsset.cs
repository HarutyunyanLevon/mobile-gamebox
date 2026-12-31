using UnityEngine;

namespace Gamebox.Tiles
{
    // What helps a player who waits, and the line for everything that is new. Times are in seconds.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Config/Hints")]
    public class HintsAsset : ScriptableObject
    {
        [Header("A stamp that fits hops")]
        [Tooltip("Without a tap, 0 = never")] public float HintAfter = 5;
        [Min(0.1f), Tooltip("From hop to hop")] public float HintEvery = 1.4f;
        [Tooltip("Not when the shelf holds so many: there the player should think")] public int QuietFrom = 5;

        [Header("Lessons, each once")]
        [Tooltip("A line stays at least so long")] public float LeastTime = 2;
        [Tooltip("Units from the middle of the screen, y down")] public Vector2 TextAt = new(0, 3.7f);
        [Tooltip("Units: a hand that points at one thing comes from here")] public Vector2 HandFrom = new(0, 0.6f);
        public string First;
        public string Covered;
        public string Seal;
        public string String;
        public string Envelope;
        public string Ink;
        public string Gold;
        public string Express;
        public string Shelf;
        [Tooltip("The shelf holds so many")] public int ShelfFrom = 5;

        [Header("Over the shelf, after a tap on a booster that does nothing")]
        public string Locked;
        [Tooltip("Undo, take out, shuffle, magnet")] public string[] Refused;
    }
}
