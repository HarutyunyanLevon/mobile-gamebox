using System;
using UnityEngine;

namespace Gamebox.Tiles
{
    // What the player reads around a level.
    [CreateAssetMenu(menuName = "Gamebox/Tiles/Words")]
    public class TilesWordsAsset : ScriptableObject
    {
        [Header("Route. {0} = the level")]
        public string Play;
        public string GoOn, Letter, CollectStars, HouseLocked;

        [Header("Another level waits. {0} = its number")]
        public string WaitingTitle;
        [TextArea] public string WaitingText;
        public string WaitingYes, WaitingNo;

        [Header("Give up")]
        public string GiveUpTitle;
        [TextArea] public string GiveUpText, GiveUpLetterText;
        public string GiveUpYes, GiveUpNo;

        [Header("The shelf is full. {0} = stamps")]
        public string ShelfLeft;
        [TextArea] public string ShelfText, ShelfTextLast; // Last = going on is not possible any more
        public string ShelfFree, ShelfOwned; // Owned: {0} = take outs that the player has

        [Header("A won level")]
        public string Won;
        public string LetterWon, Score, Next, ToRoute, NewBooster; // NewBooster: {0} = its name

        [Header("Letter of the day")]
        [TextArea] public string LetterNew;
        [TextArea] public string LetterWaiting, LetterDelivered, LetterNoLives;
        public string LetterLocked, LetterPays, LetterGift, LetterGiftNow, LetterOpen, LetterGoOn, LetterClose; // Locked: {0} = the level; Pays: coins; Gift: letters until it comes

        [Header("Album")]
        public string[] Pages = Array.Empty<string>();
        public string PageCount, PageFull; // PageCount: {0} of {1} stamps are full
    }
}
