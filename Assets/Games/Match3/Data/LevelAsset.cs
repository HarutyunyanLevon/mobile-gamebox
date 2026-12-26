using Gamebox.Match3.Rules;
using UnityEngine;

namespace Gamebox.Match3
{
    [CreateAssetMenu(menuName = "Gamebox/Match3/Level")]
    public class LevelAsset : ScriptableObject
    {
        public LevelData Level = new();
    }
}
