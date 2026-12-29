using System;
using Gamebox.Tiles.Rules;
using UnityEngine;

namespace Gamebox.Tiles
{
    // The letters of the day, one after the other, a whole number of weeks.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Letters")]
    public class TileLettersAsset : ScriptableObject
    {
        public TileLetter[] Letters = Array.Empty<TileLetter>();
    }
}
