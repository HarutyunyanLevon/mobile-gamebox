using System;
using Gamebox.Core;
using Gamebox.Economy;
using UnityEngine;

namespace Gamebox.Meta
{
    // A quest or an achievement: count signals up to a target, then claim the reward.
    [CreateAssetMenu(menuName = "Gamebox/Task")]
    public class TaskAsset : ScriptableObject
    {
        public string Id; // in saves: never change it
        public string Title;
        public SignalKind Signal;
        public string SignalId; // empty = any
        [Min(1)] public int Target = 1;
        public ItemAmount[] Reward = Array.Empty<ItemAmount>();
    }
}
