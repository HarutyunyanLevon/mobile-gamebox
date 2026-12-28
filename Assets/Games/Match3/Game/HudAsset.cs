using System;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // What moves above the board: score, the clock or moves, the combo and the goals.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Hud")]
    public class HudAsset : ScriptableObject
    {
        [Header("Score and bar")]
        [Tooltip("Parts of the way per second that the shown score runs after the real one")] public float CountSpeed = 10;
        [Tooltip("But at least this many points per second")] public float SlowestCount = 60;
        [Tooltip("Parts of the way per second that the bar runs after the time or moves left")] public float BarSpeed = 12;

        [Header("The last seconds or moves")]
        [Tooltip("From how many seconds on")] public float HurrySeconds = 10;
        [Tooltip("With the higher tick")] public float LastSeconds = 3;
        [Tooltip("From how many moves on")] public int HurryMoves = 5;
        public Color HurryText = new Color32(255, 92, 100, 255);
        [Tooltip("Seconds of a beat, and the size of the number in it")] [Min(0.01f)] public float BeatTime = 0.5f;
        public AnimationCurve Beat = Curves.Through((0, 1.28f), (0.3f, 1.08f), (0.6f, 0.98f), (1, 1));

        [Header("Combo")]
        [Tooltip("Its colour, from x2 to the highest")] public Gradient Combo = new();
        [Tooltip("Its size, from x2 (0) to the highest (1)")] public AnimationCurve ComboSize = Curves.Through((0, 0.65f), (1, 1));
        [Tooltip("Seconds of its pop")] [Min(0.01f)] public float ComboPopTime = 0.4f;
        public AnimationCurve ComboPop = Curves.Through((0, 1.5f), (0.25f, 0.88f), (0.5f, 1.08f), (0.75f, 0.98f), (1, 1));
        [Tooltip("Seconds until it is gone, once the cascade is over")] [Min(0.01f)] public float ComboFadeTime = 0.4f;
        public AnimationCurve ComboFade = Curves.Through((0, 1), (0.4f, 0.8f), (1, 0));

        [Header("Goals")]
        [Tooltip("The number jumps when one is reached: how much larger, and seconds")] public float GoalPunch = 0.45f;
        [Min(0.01f)] public float GoalTime = 0.35f;
        [Tooltip("Size of the piece that flies to its goal, in units of the screen")] public float FlightSize = 110;
    }
}
