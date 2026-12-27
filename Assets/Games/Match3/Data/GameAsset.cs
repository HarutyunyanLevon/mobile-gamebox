using Gamebox.Match3.Rules;
using UnityEngine;

namespace Gamebox.Match3
{
    // The board and the base limits.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Game")]
    public class GameAsset : ScriptableObject
    {
        public GameRules Rules = new();
    }
}
