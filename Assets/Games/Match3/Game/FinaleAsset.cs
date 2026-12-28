using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // What the left over moves or time turn into once the goals are reached.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Finale")]
    public class FinaleAsset : ScriptableObject
    {
        [Tooltip("How many, and the beat of it")] public FinaleRules Rules = new();

        [Header("Each left over move shoots from the top into a candy")]
        [Tooltip("Where from, in cells above the middle of the top row")] public float CometFrom = 3;
        [Tooltip("Seconds its trail is seen, and its width in cells")] [Min(0.01f)] public float CometTime = 0.26f;
        public float CometWidth = 1.2f;
        [Tooltip("How strong it is over that time")] public AnimationCurve CometFade = Curves.Through((0, 1), (0.4f, 0.7f), (1, 0));
        public PushLook Push = new() { Size = 0.12f, Reach = 2, Time = 0.36f };

        [Header("The end")]
        [Tooltip("Seconds to see the last blast, before the window comes")] public float EndPause = 0.7f;

        void OnValidate() => Rules.SecondsPerBonus = Mathf.Max(0.1f, Rules.SecondsPerBonus);
    }
}
