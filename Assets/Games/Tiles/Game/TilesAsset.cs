using UnityEngine;

namespace Gamebox.Tiles
{
    // Everything the tile game is set up with.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Game")]
    public class TilesAsset : ScriptableObject
    {
        public TilesConfigAsset Config;
        public TilesLookAsset Look;
        public TileLevelAsset[] Levels; // in order
        public TileLettersAsset Letters;
    }
}
