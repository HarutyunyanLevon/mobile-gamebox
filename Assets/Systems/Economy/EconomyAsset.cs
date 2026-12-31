using System;
using UnityEngine;

namespace Gamebox.Economy
{
    [CreateAssetMenu(menuName = "Gamebox/Economy")]
    public class EconomyAsset : ScriptableObject
    {
        public ItemAsset Coins;
        public ItemAsset[] Items = Array.Empty<ItemAsset>(); // what the inventory shows, in this order
        public ItemAmount[] Start = Array.Empty<ItemAmount>(); // what a new player owns
        public RefillAsset Lives;
        public RefillAsset[] Refills = Array.Empty<RefillAsset>(); // the lives too

        [Header("A small reward")]
        [Min(1), Tooltip("Pictures at once")] public int MostFlying = 8;
        [Min(1), Tooltip("Units of the canvas")] public float FlyingSize = 90;

        [Header("The boosters window")]
        [Tooltip("{0} = the level that opens it")] public string Locked;
    }
}
