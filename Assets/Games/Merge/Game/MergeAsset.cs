using System;
using Gamebox.Economy;
using Gamebox.Meta;
using UnityEngine;

namespace Gamebox.Merge
{
    // Everything the flower shop is set up with.
    [CreateAssetMenu(menuName = "Gamebox/Merge/Game")]
    public class MergeAsset : ScriptableObject
    {
        [Serializable]
        public class Talk
        {
            public int After = 1; // orders of this customer
            public DialogAsset Dialog;
        }

        [Serializable]
        public class Customer
        {
            public string Name; // as in the config
            public Sprite Portrait;
            public Talk[] Talks = Array.Empty<Talk>();
        }

        public MergeConfigAsset Config;
        public MergeLookAsset Look;
        public MergeSoundsAsset Sounds;
        public ItemAsset Coins;
        public Sprite EnergyIcon;

        [Header("Story")]
        public DialogAsset Intro;
        public DialogAsset[] PartTalks = Array.Empty<DialogAsset>(); // after each shop part
        public Customer[] Customers = Array.Empty<Customer>();
        public float HintAfter = 5; // seconds without a touch until a possible merge shows, 0 = never
        public string TapHint = "Tap the seed bag", MergeHint = "Drag equal ones together", ServeHint = "The order is ready: tap it", ShopHint = "Repair the shop with your coins";

        public Customer CustomerOf(string name)
        {
            foreach (var customer in Customers)
                if (customer.Name == name) return customer;
            throw new InvalidOperationException($"{this.name} has no customer '{name}'");
        }
    }
}
