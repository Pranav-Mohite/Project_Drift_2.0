using System.Threading.Tasks;
using UnityEngine;

namespace Nullborne.Drift.World
{
    /// <summary>Turns a seed and preset into island data. Arrays are [z, x], as Unity's TerrainData expects.</summary>
    public static class IslandShape
    {
        public const int Sand = 0, Grass = 1, Rock = 2, Snow = 3, LayerCount = 4;
        const int Moss = 0, Gold = 1, Rust = 2, Earth = 3; // the same four slots in a meadow preset
        const float NoiseSize = 511; // noise units across the plot for the texture patches
        const float Foot = 12; // metres above the plain where the mountain starts to level out

        /// <summary>Heights from 0 (sea floor) to 1 (preset.TotalHeight).</summary>
        /// <param name="wild">Use the stronger erosion meant for land away from the road.</param>
        public static float[,] Heights(int seed, TerrainPreset p, int resolution, bool wild = false)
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
                    float inland = p.LandBase + Fbm(wx, wz, size, hills, p.octaves, p.roughness) * p.hillHeight + mountains * p.mountainHeight
                        + Mathf.Clamp01(1 - distance / 0.9f) * p.peakHeight;
                    heights[zi, xi] = inland * land / p.TotalHeight;
                }
            });
            float erosion = wild ? p.wildErosion : p.erosion;
            if (erosion > 0) Erode(heights, p, erosion, rng);
            if (p.meadow)
                Parallel.For(0, resolution, z =>
                {
                    for (int x = 0; x < resolution; x++)
                    {
                        float h = heights[z, x] * p.TotalHeight - p.seaDepth;
                        if (h < Foot) heights[z, x] = (p.seaDepth + (h > -Foot ? (h + Foot) * (h + Foot) / (4 * Foot) : 0)) / p.TotalHeight;
                    }
                });
            return heights;
        }

        /// <summary>Texture weights per layer, from height and slope, for one tile of the plot. Tiles share their outer rows, so no seam shows.</summary>
        public static float[,,] Textures(float[,] heights, TerrainPreset p, int resolution, int tiles = 1, int tileX = 0, int tileZ = 0)
        {
            int last = heights.GetLength(0) - 1;
            float cell = p.plotSize / last, rockRise = Mathf.Tan(p.rockSlope * Mathf.Deg2Rad);
            var weights = new float[resolution, resolution, LayerCount];
            for (int zi = 0; zi < resolution; zi++)
            for (int xi = 0; xi < resolution; xi++)
            {
                float u = (tileX + xi / (resolution - 1f)) / tiles, v = (tileZ + zi / (resolution - 1f)) / tiles; // 0 to 1 across the plot
                int z = Mathf.Clamp(Mathf.RoundToInt(v * last), 1, last - 1), x = Mathf.Clamp(Mathf.RoundToInt(u * last), 1, last - 1);
                float nx = u * NoiseSize, nz = v * NoiseSize;
                float dx = heights[z, x + 1] - heights[z, x - 1], dz = heights[z + 1, x] - heights[z - 1, x];
                float rise = Mathf.Sqrt(dx * dx + dz * dz) * p.TotalHeight / (2 * cell);
                float height = heights[z, x] * p.TotalHeight - p.seaDepth;
                if (p.meadow)
                {
                    // Patches of colour, with ragged edges from the smaller noise.
                    float ragged = Mathf.PerlinNoise(nx * 0.43f, nz * 0.43f) * 0.22f;
                    int colour = rise > rockRise ? Earth
                        : Mathf.PerlinNoise(nx * 0.11f + 40, nz * 0.11f) + ragged > 0.7f ? Rust
                        : Mathf.PerlinNoise(nx * 0.08f, nz * 0.08f + 90) + ragged > 0.6f ? Gold
                        : Moss;
                    weights[zi, xi, colour] = 1;
                    continue;
                }
                float jitter = Mathf.PerlinNoise(nx * 0.13f, nz * 0.13f) - 0.5f; // breaks up straight height lines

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

        /// <summary>Lets rain run down the land and cut branching valleys into it. The ridges between them keep their height.</summary>
        static void Erode(float[,] heights, TerrainPreset p, float erosion, System.Random rng)
        {
            // Worked out on a coarse grid, then the change is added smoothly to the fine one.
            int fine = heights.GetLength(0), stride = Mathf.Max(1, (fine - 1) / 128), n = (fine - 1) / stride + 1;
            float sea = p.seaDepth;
            var before = new float[n * n];
            for (int i = 0; i < before.Length; i++) before[i] = heights[i / n * stride, i % n * stride] * p.TotalHeight;
            var land = (float[])before.Clone();
            var chance = new float[n * n * 9]; // uneven ground, so water doesn't run in straight lines along the grid
            for (int i = 0; i < chance.Length; i++) chance[i] = 0.4f + (float)rng.NextDouble();
            var settled = new float[n * n];
            var keys = new float[n * n];
            var order = new int[n * n];
            var lowest = new int[n * n]; // the neighbour the water runs to
            var water = new float[n * n];
            for (int round = 0; round < 30; round++)
            {
                Parallel.For(1, n - 1, z =>
                {
                    for (int i = z * n + 1; i < z * n + n - 1; i++)
                    {
                        float steepest = 0;
                        lowest[i] = i;
                        for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int to = i + dz * n + dx;
                            float drop = (land[i] - land[to]) * (dx != 0 && dz != 0 ? 0.7071f : 1) * chance[i * 9 + dz * 3 + dx + 4];
                            if (drop > steepest) { steepest = drop; lowest[i] = to; }
                        }
                    }
                });
                for (int i = 0; i < order.Length; i++) { order[i] = i; keys[i] = land[i]; water[i] = 1; }
                System.Array.Sort(keys, order);
                for (int k = order.Length - 1; k >= 0; k--) // from the top down, collect water
                {
                    int i = order[k];
                    if (land[i] > sea && lowest[i] != i) water[lowest[i]] += water[i];
                }
                foreach (int i in order) // from the sea up, cut towards the land below
                {
                    if (land[i] <= sea || lowest[i] == i) continue;
                    float cut = erosion * Mathf.Sqrt(Mathf.Max(0, water[i] - 1 - p.valleyWidth * 12)); // slopes shed water, streams cut
                    land[i] = (land[i] + 0.1f * (before[i] - land[i]) + cut * land[lowest[i]]) / (1 + cut);
                }
                System.Array.Copy(land, settled, land.Length); // loose ground slides a little
                for (int z = 1; z < n - 1; z++)
                for (int i = z * n + 1; i < z * n + n - 1; i++)
                    if (land[i] > sea) settled[i] += p.valleyWidth * ((land[i - 1] + land[i + 1] + land[i - n] + land[i + n]) / 4 - land[i]);
                (land, settled) = (settled, land);
            }

            var change = new float[n * n];
            for (int i = 0; i < change.Length; i++) change[i] = land[i] - before[i];
            Parallel.For(0, fine, z =>
            {
                var row = new float[n];
                for (int d = -1; d <= 2; d++)
                {
                    int from = Mathf.Clamp(z / stride + d, 0, n - 1) * n;
                    float weight = Spline((float)(z % stride) / stride - d);
                    for (int i = 0; i < n; i++) row[i] += change[from + i] * weight;
                }
                for (int x = 0; x < fine; x++)
                {
                    float sum = 0;
                    for (int d = -1; d <= 2; d++) sum += row[Mathf.Clamp(x / stride + d, 0, n - 1)] * Spline((float)(x % stride) / stride - d);
                    heights[z, x] = Mathf.Clamp01(heights[z, x] + sum / p.TotalHeight);
                }
            });
        }

        /// <summary>Cubic B-spline weight: a smooth blend without visible grid creases.</summary>
        static float Spline(float t)
        {
            t = Mathf.Abs(t);
            return t < 1 ? 2 / 3f - t * t + t * t * t / 2 : t < 2 ? (2 - t) * (2 - t) * (2 - t) / 6 : 0;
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
