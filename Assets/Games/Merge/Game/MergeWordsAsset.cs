using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Merge
{
    // What the player reads in the flower shop. The names of items and shop parts are in the config.
    [CreateAssetMenu(menuName = "Gamebox/Merge/Words")]
    public class MergeWordsAsset : ScriptableObject
    {
        [Header("The first lessons")]
        public string TapHint;
        public string MergeHint, ServeHint, ShopHint;

        [Header("Under the board. {0} = an item, a time or how many")]
        public string Daily;
        public string DailyPays, UndoSale;
        public string GeneratorLevel; // {1} = its level
        public string MergeToGet, BestOfKind;
        public string Sell, PopBubble;
        public string BubbleLeft, RestLeft, TapsLeft;

        [Header("Why a tap did nothing")]
        public string NoRoom;
        public string Weeds, BagFull, NoCoins;

        [Header("Energy")]
        public Message MoreEnergy; // {0} = the next one, {1} = how many, {2} = coins, also on the button
        public string EnergyWait; // {0} = minutes
        public string EnergyBought; // the title, if a window shows it
    }
}
