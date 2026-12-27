using Gamebox.UI;
using UnityEngine;

namespace Gamebox.Match3
{
    // Grains of sugar. Speeds are in cells per second.
    [CreateAssetMenu(menuName = "Gamebox/Match3/Config/Particles")]
    public class ParticlesAsset : ScriptableObject
    {
        public int BurstCount = 12, BlastCount = 36, ChipCount = 9;
        public float BurstSpeed = 5.4f, BlastSpeed = 7.75f, SparkSpeed = 1.6f, SparkRate = 90, DustSpeed = 0.75f, DustRate = 70; // rates per second
        public float GrainMinSize = 0.11f, GrainMaxSize = 0.28f, GrainMinLife = 0.3f, GrainMaxLife = 0.6f, GrainSpin = 700; // degrees per second

        public GrainLook Grain => new() { MinSize = GrainMinSize, MaxSize = GrainMaxSize, MinLife = GrainMinLife, MaxLife = GrainMaxLife, Spin = GrainSpin };
    }
}
