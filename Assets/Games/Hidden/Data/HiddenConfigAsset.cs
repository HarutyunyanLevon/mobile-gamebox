using Gamebox.Hidden.Rules;
using UnityEngine;

namespace Gamebox.Hidden
{
    [CreateAssetMenu(menuName = "Gamebox/Hidden/Config")]
    public class HiddenConfigAsset : ScriptableObject
    {
        public HiddenConfig Config = new();
    }
}
