using Gamebox.Economy;
using UnityEngine;

namespace Gamebox.Tiles
{
    // Everything the tile game is set up with.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Game")]
    public class TilesAsset : ScriptableObject
    {
        public TilesConfigAsset Config;
        public TilesLookAsset Look;
        public TilesWordsAsset Words;
        public TileLevelAsset[] Levels; // in order
        public TileLettersAsset Letters;
        public ItemAsset Coins;
        public ItemAsset[] Boosters; // in the order of the enum

        [Header("Sounds around a level")]
        public AudioClip[] StarSounds, StepSounds;
        public AudioClip AlbumStamp, PageFull, HouseOpen;
    }
}
