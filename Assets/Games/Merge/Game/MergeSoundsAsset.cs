using Gamebox.Merge.Rules;
using UnityEngine;

namespace Gamebox.Merge
{
    [CreateAssetMenu(menuName = "Gamebox/Merge/Sounds")]
    public class MergeSoundsAsset : ScriptableObject
    {
        public AudioClip Make, Take, Drop, Rustle, Bubble, Burst, Order, Serve, Sell, Rest, Ready, Refuse, Gift, Discover, Restore;
        public AudioClip[] Merges; // one for each new level, from the second

        public AudioClip Of(MergeEvent e) => e switch
        {
            Made => Make,
            Merged m => Merges[Mathf.Clamp(m.Piece.Level - 2, 0, Merges.Length - 1)],
            Moved or Swapped or PutInBag or TakenFromBag => Drop,
            WeedsHit => Rustle,
            Bubbled => Bubble,
            BubblePopped or BubbleGone => Burst,
            OrderCame => Order,
            Served => Serve,
            Sold or Unsold or EnergyBought or BagGrew => Sell,
            RestStarted => Rest,
            RestEnded => Ready,
            Refused => Refuse,
            GiftCame or GiftPlaced => Gift,
            Discovered => Discover,
            PartRestored => Restore,
            _ => null,
        };
    }
}
