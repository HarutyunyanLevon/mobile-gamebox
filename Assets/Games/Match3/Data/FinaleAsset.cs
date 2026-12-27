using Gamebox.Match3.Rules;
using UnityEngine;

namespace Gamebox.Match3
{
    // What the left over moves or time turn into once the goals are reached.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Finale")]
    public class FinaleAsset : ScriptableObject
    {
        public FinaleRules Rules = new();
    }
}
