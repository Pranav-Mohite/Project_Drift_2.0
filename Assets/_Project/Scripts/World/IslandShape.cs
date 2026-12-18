using System.Threading.Tasks;
using UnityEngine;

namespace Nullborne.Drift.World
{
    /// <summary>Turns a seed and preset into island data. Arrays are [z, x], as Unity's TerrainData expects.</summary>
    public static class IslandShape
    {
        public const int Sand = 0, Grass = 1, Rock = 2, Snow = 3, LayerCount = 4;

        /// <summary>Heights from 0 (sea floor) to 1 (preset.TotalHeight).</summary>
        public static float[,] Heights(int seed, TerrainPreset p, int resolution)
        {
            var rng = new System.Random(seed);
            // Mathf.PerlinNoise repeats every 256 units, so larger offsets add nothing.
            Vector2 Offset() => new Vector2((float)rng.NextDouble(), (float)rng.NextDouble()) * 256;
            Vector2 warpX = Offset(), warpZ = Offset(), coast = Offset(), hills = Offset(), ridges = Offset(), range = Offset();

            var heights = new float[resolution, resolution];
            float step = p.plotSize / (resolution - 1), half = p.plotSize / 2, size = p.featureSize;
            Parallel.For(0, resolution, zi =>
            {
                for (int xi = 0; xi < resolution; xi++)
                {
                    float x = xi * step, z = zi * step;
                    float wx = x + (Noise(x, z, size, warpX) - 0.5f) * 2 * p.warp;
                    float wz = z + (Noise(x, z, size, warpZ) - 0.5f) * 2 * p.warp;

                    float u = (x - half) / half, v = (z - half) / half;
                    float distance = Mathf.Sqrt(u * u + v * v) + (Fbm(wx, wz, p.plotSize / 3, coast, 3, 0.5f) - 0.5f) * 2 * p.coastRoughness;
                    float edge = Smooth(1, 0.85f, Mathf.Max(Mathf.Abs(u), Mathf.Abs(v))); // keeps every border under water
                    float land = Smooth(1, 0.5f, distance) * edge;
                    if (land <= 0) continue;

                    float ridge = 1 - Mathf.Abs(Fbm(wx, wz, size, ridges, p.octaves, p.roughness) * 2 - 1);
                    float mountains = ridge * ridge * Smooth(0.35f, 0.65f, Noise(wx, wz, size * 1.5f, range)) * Smooth(0.35f, 1, land); // the gaps become passes
                    float inland = p.LandBase + Fbm(wx, wz, size, hills, p.octaves, p.roughness) * p.hillHeight + mountains * p.mountainHeight;
                    heights[zi, xi] = inland * land / p.TotalHeight;
                }
            });
            return heights;
        }

        /// <summary>Texture weights per layer, from height and slope.</summary>
        public static float[,,] Textures(float[,] heights, TerrainPreset p, int resolution)
        {
            int last = heights.GetLength(0) - 1;
            float cell = p.plotSize / last, rockRise = Mathf.Tan(p.rockSlope * Mathf.Deg2Rad);
            var weights = new float[resolution, resolution, LayerCount];
            for (int zi = 0; zi < resolution; zi++)
            for (int xi = 0; xi < resolution; xi++)
            {
                int z = Mathf.Clamp(zi * last / (resolution - 1), 1, last - 1), x = Mathf.Clamp(xi * last / (resolution - 1), 1, last - 1);
                float dx = heights[z, x + 1] - heights[z, x - 1], dz = heights[z + 1, x] - heights[z - 1, x];
                float rise = Mathf.Sqrt(dx * dx + dz * dz) * p.TotalHeight / (2 * cell);
                float height = heights[z, x] * p.TotalHeight - p.seaDepth;
                float jitter = Mathf.PerlinNoise(xi * 0.13f, zi * 0.13f) - 0.5f; // breaks up straight height lines

                int layer = height < p.beachHeight + jitter * 4 ? Sand
                    : rise > rockRise ? Rock
                    : height > p.snowHeight + jitter * 25 ? Snow
                    : Grass;
                weights[zi, xi, layer] = 1;
            }
            return weights;
        }

        /// <summary>Flattest dry spot found for this seed, in metres from the plot corner, with y measured from the sea.</summary>
        public static Vector3 FlatSpot(int seed, float[,] heights, TerrainPreset p)
        {
            var rng = new System.Random(seed);
            int last = heights.GetLength(0) - 1, reach = Mathf.Max(1, Mathf.RoundToInt(8 / p.plotSize * last));
            float bestBump = float.MaxValue;
            var best = new Vector3(p.plotSize / 2, heights[last / 2, last / 2] * p.TotalHeight - p.seaDepth, p.plotSize / 2);
            for (int i = 0; i < 400; i++)
            {
                int x = rng.Next(reach, last - reach), z = rng.Next(reach, last - reach);
                float min = 1, max = 0;
                for (int dz = -reach; dz <= reach; dz += reach)
                for (int dx = -reach; dx <= reach; dx += reach)
                {
                    float h = heights[z + dz, x + dx];
                    min = Mathf.Min(min, h);
                    max = Mathf.Max(max, h);
                }
                if (min * p.TotalHeight - p.seaDepth < p.beachHeight || max - min >= bestBump) continue;
                bestBump = max - min;
                best = new Vector3(x, 0, z) * (p.plotSize / last) + Vector3.up * (max * p.TotalHeight - p.seaDepth);
            }
            return best;
        }

        static float Noise(float x, float z, float size, Vector2 offset) => Mathf.PerlinNoise(x / size + offset.x, z / size + offset.y);

        static float Fbm(float x, float z, float size, Vector2 offset, int octaves, float roughness)
        {
            float sum = 0, total = 0, amplitude = 1;
            for (int i = 0; i < octaves; i++, amplitude *= roughness, size *= 0.5f)
            {
                sum += Noise(x, z, size, offset) * amplitude;
                total += amplitude;
            }
            return sum / total;
        }

        static float Smooth(float from, float to, float value) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, value));
    }
}
