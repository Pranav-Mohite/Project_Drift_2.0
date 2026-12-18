using UnityEngine;

namespace Nullborne.Drift.World
{
    [CreateAssetMenu(menuName = "Drift/Terrain Preset")]
    public class TerrainPreset : ScriptableObject
    {
        [Header("Size (metres)")]
        [Min(200)] public float plotSize = 1200;
        [Min(1)] public float seaDepth = 30;
        [Min(0)] public float hillHeight = 45;
        [Min(0)] public float mountainHeight = 120;

        [Header("Shape")]
        [Tooltip("Distance between hills, in metres. Larger = gentler land.")]
        [Min(50)] public float featureSize = 520;
        [Range(1, 8)] public int octaves = 5;
        [Tooltip("How strong the small bumps are. Higher = rockier and steeper.")]
        [Range(0.2f, 0.6f)] public float roughness = 0.35f;
        [Tooltip("How far noise bends the hills and coast, in metres.")]
        [Min(0)] public float warp = 70;
        [Tooltip("0 = round island, higher = more bays and headlands.")]
        [Range(0, 0.5f)] public float coastRoughness = 0.3f;

        [Header("Textures")]
        [Tooltip("Sand up to this height above the sea, in metres.")]
        public float beachHeight = 5;
        [Tooltip("Snow above this height, in metres.")]
        public float snowHeight = 100;
        [Tooltip("Rock on slopes steeper than this, in degrees.")]
        [Range(0, 90)] public float rockSlope = 34;

        const float ShoreHeight = 2;
        public float TotalHeight => seaDepth + ShoreHeight + hillHeight + mountainHeight;
        public float LandBase => seaDepth + ShoreHeight;
    }
}
