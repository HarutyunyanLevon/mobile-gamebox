using Gamebox.Match3.Rules;
using UnityEngine;

namespace Gamebox.Match3
{
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config")]
    public class ConfigAsset : ScriptableObject
    {
        public GameConfig Config = new();
    }
}
