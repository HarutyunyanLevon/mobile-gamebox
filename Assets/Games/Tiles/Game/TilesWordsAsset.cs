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
        [TextArea] public string WaitingText, WaitingLastLife; // LastLife = no life would be left for another level
        public string WaitingYes, WaitingNo;

        [Header("Pause. The button is ToRoute")]
        public string Pause; // what leaving costs

        [Header("Give up")]
        public string GiveUpTitle;
        [TextArea] public string GiveUpText, GiveUpLetterText;
        public string GiveUpYes, GiveUpNo;

        [Header("The shelf is full. {0} = stamps")]
        public string ShelfLeft;
        [TextArea] public string ShelfText, ShelfTextLast, ShelfTextLetter; // Last = going on is not possible any more; Letter = the same for the letter, which costs no life
        public string ShelfFree, ShelfOwned, ShelfShort; // Owned: {0} = take outs that the player has; Short: {0} = coins that are missing

        [Header("A won level")]
        public string Won;
        public string LetterWon, Score, CoinsWon, Next, ToRoute, NewBooster; // CoinsWon: {0} = how many; NewBooster: {0} = its name
        public string Reward; // the title over what it brought

        [Header("Letter of the day")]
        [TextArea] public string LetterNew;
        [TextArea] public string LetterWaiting, LetterDelivered, LetterNoLives;
        public string LetterLocked, LetterPays, LetterGift, LetterGiftNow, LetterOpen, LetterGoOn, LetterClose; // Locked: {0} = the level; Pays: coins; Gift: {0} = letters until it comes, this one too, {1} = what; GiftNow: {0} = what

        [Header("Album")]
        public string[] Pages = Array.Empty<string>();
        public string PageCount, PagePays, PageFull; // PageCount: {0} of {1} stamps are full; PagePays: {0} = coins, {1} = the booster
    }
}
