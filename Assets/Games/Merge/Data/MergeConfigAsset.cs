using Gamebox.Merge.Rules;
using UnityEngine;

namespace Gamebox.Merge
{
    [CreateAssetMenu(menuName = "Gamebox/Merge/Config")]
    public class MergeConfigAsset : ScriptableObject
    {
        public MergeConfig Config = new();
    }
}
