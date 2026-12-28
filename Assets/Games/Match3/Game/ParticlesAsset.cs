using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // Grains of sugar, sparks and shards. Sizes are in cells, speeds in cells per second. How many a destroyed piece gives is in Destruction.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Particles")]
    public class ParticlesAsset : ScriptableObject
    {
        [Header("Grains: tiny round ones")]
        public GrainLook Grain = new() { MinSize = 0.1f, MaxSize = 0.25f, MinLife = 0.25f, MaxLife = 0.55f, Spin = 700 };
        [Tooltip("Of a destroyed candy")] public float BurstSpeed = 5;
        [Tooltip("Of a bomb, for each cell of its width")] public float BlastPerCell = 8;
        public float BlastSpeed = 11;
        [Tooltip("When a bonus forms, lands or is found")] public int BonusCount = 14;
        public float BonusSpeed = 6;
        [Tooltip("When a combo or a colour ball bursts")] public int BigCount = 28;

        [Header("Behind what flies: how many per second")]
        [Tooltip("A rocket")] public float SparkRate = 90;
        public float SparkSpeed = 2.2f;
        [Tooltip("A butterfly")] public float DustRate = 55;
        public float DustSpeed = 0.9f;

        [Header("Shards: larger pieces that turn and fall")]
        public float ShardMinSize = 0.16f;
        public float ShardMaxSize = 0.34f, ShardMinLife = 0.35f, ShardMaxLife = 0.65f;
        public float ShardSpeed = 5.5f, ShardGravity = 22, ShardSpin = 720;
        [Tooltip("Their speed away from the hit, on top")] public float ShardAway = 5;
        [Tooltip("Size over their life")] public AnimationCurve ShardSize = Curves.Through((0, 1), (0.55f, 0.9f), (1, 0));
        [Tooltip("At the same time; more would only cost time")] public int MostShards = 110;
    }
}
