using System;
using UnityEngine;

namespace Gamebox.Economy
{
    [CreateAssetMenu(menuName = "Gamebox/Economy")]
    public class EconomyAsset : ScriptableObject
    {
        public ItemAsset Coins, Life;
        public ItemAsset[] Items = Array.Empty<ItemAsset>(); // what the inventory shows, in this order
        public ItemAmount[] Start = Array.Empty<ItemAmount>(); // what a new player owns
        [Min(1)] public int MaxLives = 5;
        [Min(1)] public float MinutesPerLife = 20;
    }
}
