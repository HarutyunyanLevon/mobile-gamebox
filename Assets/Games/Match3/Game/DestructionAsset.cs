using System;
using Gamebox.Match3.Rules;
using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // How a destroyed piece goes. Its cell is free after DeathTime in Movement, whatever is seen here.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Destruction")]
    public class DestructionAsset : ScriptableObject
    {
        [Serializable]
        public class Death
        {
            [Tooltip("Seconds")] [Min(0.01f)] public float Time = 0.24f;
            [Tooltip("Seconds later for each cell away from the hit: the destruction runs outwards")] public float Later;
            [Tooltip("Size over its time: 1 = as usual")] public AnimationCurve Size = Curves.Through((0, 1.06f), (0.25f, 1.17f), (1, 0.75f));
            [Tooltip("How much of it has burnt away over its time")] public AnimationCurve Gone = Curves.Through((0, 0.1f), (0.3f, 0.3f), (0.8f, 0.85f), (1, 1));
            [Tooltip("How far it flies away from the hit, in cells")] public float Fly;
            [Tooltip("Turned on the way, in degrees, to one side or the other")] public float Turn;
            [Tooltip("The way it flies, over its time")] public AnimationCurve Way = Curves.Through((0, 0), (0.3f, 0.6f), (1, 1));
            [Tooltip("Pieces of sugar, and grains")] public int Shards = 2, Grains = 6;
            [Tooltip("The light behind it")] public FlashLook Flash = new() { Time = 0.2f, From = 0.9f, To = 2f, Alpha = 0.55f };
        }

        [Header("By what destroys it")]
        public Death Match = new();
        [Tooltip("A bomb, or a colour ball with another")] public Death Blast = new()
        {
            Time = 0.36f, Later = 0.018f, Fly = 1.5f, Turn = 100, Shards = 3, Grains = 5,
            Size = Curves.Through((0, 1.1f), (0.2f, 1.18f), (1, 0.6f)), Gone = Curves.Through((0, 0.12f), (0.35f, 0.34f), (0.8f, 0.8f), (1, 1)),
        };
        public Death Rocket = new() { Time = 0.3f, Fly = 0.85f, Turn = 55, Shards = 3, Grains = 5 };
        [Tooltip("A colour ball")] public Death Zap = new() { Time = 0.32f, Shards = 4, Grains = 8, Size = Curves.Through((0, 1.25f), (0.2f, 1.4f), (1, 0.85f)), Flash = new() { Time = 0.28f, From = 1.2f, To = 2.8f, Alpha = 0.8f } };
        [Tooltip("What is no candy, such as ice or a box: it breaks at once")] public Death Broken = new()
        {
            Time = 0.16f, Shards = 6, Grains = 6, Size = Curves.Through((0, 1.08f), (1, 1.2f)), Gone = Curves.Through((0, 0.35f), (1, 1)),
        };

        [Header("Matched candies become a bonus: they are pulled into it")]
        [Tooltip("Seconds")] [Min(0.01f)] public float PullTime = 0.17f;
        [Tooltip("The way to the bonus; below 0 = first a little back")] public AnimationCurve PullWay = Curves.Through((0, 0), (0.25f, -0.05f), (0.6f, 0.4f), (1, 1));
        public AnimationCurve PullSize = Curves.Through((0, 1.08f), (0.3f, 1.12f), (1, 0.35f));

        [Header("A hit that does not destroy")]
        public int ChipShards = 3, ChipGrains = 6;

        public Death Of(PieceType type, Source by) => !type.HasColor && !type.IsBonus ? Broken : by switch
        {
            Source.Blast => Blast,
            Source.Rocket => Rocket,
            Source.Zap => Zap,
            _ => Match,
        };
    }
}
