using System.Collections.Generic;
using UnityEngine;

namespace Nullborne.Drift.Roads
{
    /// <summary>Shapes the ground to fit a road.</summary>
    public static class RoadGround
    {
        const float Shoulder = 3, Below = 0.8f; // flat strip beside the road; how far the ground sits under it
        const float WildFrom = 60, WildFull = 220; // metres from the road where rugged land starts and is complete

        /// <summary>Gentle land near the road, rugged land away from it.</summary>
        public static float[,] Blend(float[,] gentle, float[,] rugged, float plotSize, List<RoadSample> road)
        {
            const int Stride = 4; // distances are worked out on a coarser grid
            int size = gentle.GetLength(0), n = (size - 1) / Stride + 1;
            float cell = plotSize / (n - 1);
            int reach = Mathf.CeilToInt(WildFull / cell);
            var distance = new float[n + 1, n + 1];
            for (int z = 0; z <= n; z++) for (int x = 0; x <= n; x++) distance[z, x] = WildFull;
            for (int i = 0; i < road.Count; i += 4)
            {
                float px = (road[i].position.x + plotSize / 2) / cell, pz = (road[i].position.z + plotSize / 2) / cell;
                for (int z = Mathf.Max(0, (int)pz - reach); z <= Mathf.Min(n, (int)pz + reach); z++)
                for (int x = Mathf.Max(0, (int)px - reach); x <= Mathf.Min(n, (int)px + reach); x++)
                    distance[z, x] = Mathf.Min(distance[z, x], Mathf.Sqrt((x - px) * (x - px) + (z - pz) * (z - pz)) * cell);
            }

            var land = new float[size, size];
            for (int z = 0; z < size; z++)
            for (int x = 0; x < size; x++)
            {
                int cx = x / Stride, cz = z / Stride;
                float fx = (float)(x % Stride) / Stride, fz = (float)(z % Stride) / Stride;
                float away = Mathf.Lerp(Mathf.Lerp(distance[cz, cx], distance[cz, cx + 1], fx), Mathf.Lerp(distance[cz + 1, cx], distance[cz + 1, cx + 1], fx), fz);
                land[z, x] = Mathf.Lerp(gentle[z, x], rugged[z, x], Mathf.SmoothStep(0, 1, (away - WildFrom) / (WildFull - WildFrom)));
            }
            return land;
        }

        /// <summary>Returns reshaped heights. The input is left alone, so the road can be rebuilt from it.</summary>
        public static float[,] Shape(float[,] heights, float plotSize, float totalHeight, float seaDepth, List<RoadSample> road, float width, float blend, float turnaround)
        {
            int size = heights.GetLength(0), last = size - 1;
            float cell = plotSize / last;
            var weight = new float[size, size];
            var sum = new float[size, size];
            var nearest = new float[size, size];
            var nearestHeight = new float[size, size];
            for (int z = 0; z < size; z++) for (int x = 0; x < size; x++) nearest[z, x] = float.MaxValue;

            for (int i = 0; i < road.Count; i++)
            {
                var s = road[i];
                float flat = RoadEdge.HalfWidth(road, i, width / 2, turnaround) + Shoulder, reach = flat + blend;
                int cells = Mathf.CeilToInt(reach / cell);
                int cx = Mathf.RoundToInt((s.position.x + plotSize / 2) / cell), cz = Mathf.RoundToInt((s.position.z + plotSize / 2) / cell);
                float run = Mathf.Max(0.01f, new Vector2(s.forward.x, s.forward.z).magnitude);
                for (int z = Mathf.Max(0, cz - cells); z <= Mathf.Min(last, cz + cells); z++)
                for (int x = Mathf.Max(0, cx - cells); x <= Mathf.Min(last, cx + cells); x++)
                {
                    float dx = x * cell - plotSize / 2 - s.position.x, dz = z * cell - plotSize / 2 - s.position.z;
                    float distance = Mathf.Sqrt(dx * dx + dz * dz);
                    if (distance > reach) continue;
                    float along = Mathf.Clamp((dx * s.forward.x + dz * s.forward.z) / run, -cell, cell);
                    float h = s.position.y - Below + along * s.forward.y / run;
                    float w = 1 / (1 + Mathf.Max(0, distance - flat));
                    w *= w * w * w; // near parts of the road win, so two levels of a hairpin meet in a smooth bank
                    weight[z, x] += w;
                    sum[z, x] += w * h;
                    if (distance - flat < nearest[z, x]) { nearest[z, x] = distance - flat; nearestHeight[z, x] = h; }
                }
            }

            var shaped = (float[,])heights.Clone();
            for (int z = 0; z < size; z++)
            for (int x = 0; x < size; x++)
            {
                float outside = nearest[z, x]; // metres from the flat strip
                if (outside > blend) continue;
                float road01 = (outside <= 0 ? nearestHeight[z, x] : Mathf.Lerp(nearestHeight[z, x], sum[z, x] / weight[z, x], outside / 4)) + seaDepth;
                shaped[z, x] = Mathf.Clamp01(Mathf.Lerp(road01 / totalHeight, heights[z, x], Mathf.SmoothStep(0, 1, outside / blend)));
            }
            return shaped;
        }
    }
}
