using Gamebox.Tiles.Rules;
using UnityEngine;

namespace Gamebox.Tiles
{
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Level")]
    public class TileLevelAsset : ScriptableObject
    {
        public TileLevel Level = new();
    }
}
