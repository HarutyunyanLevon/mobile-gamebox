using System;
using UnityEngine;

namespace Gamebox.Economy
{
    // Anything the player can own: coins, lives, boosters.
    [CreateAssetMenu(menuName = "Gamebox/Item")]
    public class ItemAsset : ScriptableObject
    {
        public string Id; // in saves: never change it
        public string Title;
        [TextArea] public string Text;
        public Sprite Icon;
        [Min(0)] public int Price; // coins for one, 0 = not for sale

        public bool Is(ItemAsset other) => Id == other.Id; // two asset bundles can each hold a copy, so never compare with ==
    }

    [Serializable]
    public struct ItemAmount
    {
        public ItemAsset Item;
        [Min(1)] public int Count;
    }
}
