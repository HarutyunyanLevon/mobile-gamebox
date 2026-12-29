using Gamebox.Tiles.Rules;
using UnityEngine;

namespace Gamebox.Tiles
{
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Config")]
    public class TilesConfigAsset : ScriptableObject
    {
        public TilesConfig Config = new();
    }
}
