using System;
using System.Collections.Generic;
using Gamebox.Merge.Rules;
using UnityEngine;

namespace Gamebox.Merge
{
    // What is in the bag, over the info bar: a tap takes a piece out. The first locked place can be bought.
    public class BagBar : MonoBehaviour
    {
        [SerializeField] BagSlot _slot; // copied for each place

        readonly List<BagSlot> _slots = new();

        public void Setup(int slots, Action<int> take, Action grow)
        {
            for (int i = 0; i < slots; i++)
            {
                int index = i;
                var slot = Instantiate(_slot, _slot.transform.parent);
                slot.Setup(() => take(index), grow);
                _slots.Add(slot);
            }
        }

        public void Refresh(MergeGame game, MergeLookAsset look)
        {
            for (int i = 0; i < _slots.Count; i++)
                if (i < game.Bag.Count) _slots[i].ShowPiece(look.SpriteOf(game.Bag[i].Kind, game.Bag[i].Level));
                else if (i < game.BagSlots) _slots[i].ShowEmpty();
                else _slots[i].ShowLocked(i == game.BagSlots ? game.BagPrice : null);
        }
    }
}
