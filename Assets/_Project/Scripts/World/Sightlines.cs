using System.Collections.Generic;
using System.Threading.Tasks;
using Nullborne.Drift.Roads;
using UnityEngine;

namespace Nullborne.Drift.World
{
    /// <summary>Works out which parts of the land can be seen from the road. The car never leaves it, so the rest needn't be drawn.</summary>
    public class Sightlines
    {
        public const int Squares = 128; // the plot is divided into this many squares each way
        const int StopEvery = 8, Directions = 360; // a stop every 8 road samples
        const float Reach = 800, EyeHeight = 6, Margin = 1.5f, Stride = 10; // metres. The camera is 4 m up, and the mist hides land further away

        /// <summary>For each stop along the road, the squares [z * Squares + x] where a tree can be seen.</summary>
        public int[][] trees;
        /// <summary>Squares [z * Squares + x] where the ground can be seen from anywhere on the road.</summary>
        public bool[] ground = new bool[Squares * Squares];

        Vector3[] stops;

        public Sightlines(float[,] heights, TerrainPreset p, List<RoadSample> road, float roadHalf, float treeHeight, float treeReach)
        {
            int last = heights.GetLength(0) - 1, count = (road.Count - 1) / StopEvery + 1;
            stops = new Vector3[count];
            var seenTrees = new bool[count][];
            var seenGround = new bool[count][];
            Parallel.For(0, count, s =>
            {
                var sample = road[s * StopEvery];
                stops[s] = sample.position;
                var treeHere = seenTrees[s] = new bool[Squares * Squares];
                var groundHere = seenGround[s] = new bool[Squares * Squares];
                for (int side = -1; side <= 1; side++)
                {
                    var eye = sample.position + sample.Right * (side * roadHalf) + Vector3.up * EyeHeight;
                    for (int d = 0; d < Directions; d++)
                    {
                        float angle = d * 2 * Mathf.PI / Directions, dx = Mathf.Sin(angle), dz = Mathf.Cos(angle), horizon = float.MinValue;
                        for (float far = Stride; far < Reach; far += Stride)
                        {
                            float u = (eye.x + dx * far) / p.plotSize + 0.5f, v = (eye.z + dz * far) / p.plotSize + 0.5f;
                            if (u < 0 || v < 0 || u >= 1 || v >= 1) break;
                            float land = heights[(int)(v * last), (int)(u * last)] * p.TotalHeight - p.seaDepth - eye.y;
                            int square = (int)(v * Squares) * Squares + (int)(u * Squares);
                            if ((land + Margin) / far >= horizon) groundHere[square] = true;
                            if (far < treeReach && (land + treeHeight) / far >= horizon) treeHere[square] = true;
                            horizon = Mathf.Max(horizon, (land - Margin) / far);
                        }
                    }
                }
            });

            for (int s = 0; s < count; s++)
            for (int i = 0; i < ground.Length; i++)
                if (seenGround[s][i]) ForEachAround(i, near => ground[near] = true);

            // The camera moves between stops, so each one also gets what its neighbours see.
            trees = new int[count][];
            Parallel.For(0, count, s =>
            {
                var seen = new bool[Squares * Squares];
                for (int t = Mathf.Max(0, s - 1); t <= Mathf.Min(count - 1, s + 1); t++)
                for (int i = 0; i < seen.Length; i++)
                    if (seenTrees[t][i]) ForEachAround(i, near => seen[near] = true);
                var list = new List<int>();
                for (int i = 0; i < seen.Length; i++) if (seen[i]) list.Add(i);
                trees[s] = list.ToArray();
            });
        }

        public void ShowAll()
        {
            var all = new int[Squares * Squares];
            for (int i = 0; i < all.Length; i++) { all[i] = i; ground[i] = true; }
            for (int s = 0; s < trees.Length; s++) trees[s] = all;
        }

        public int NearestStop(Vector3 at)
        {
            int best = 0;
            for (int i = 1; i < stops.Length; i++)
                if ((stops[i] - at).sqrMagnitude < (stops[best] - at).sqrMagnitude) best = i;
            return best;
        }

        static void ForEachAround(int square, System.Action<int> action)
        {
            int x = square % Squares, z = square / Squares;
            for (int dz = Mathf.Max(0, z - 1); dz <= Mathf.Min(Squares - 1, z + 1); dz++)
            for (int dx = Mathf.Max(0, x - 1); dx <= Mathf.Min(Squares - 1, x + 1); dx++)
                action(dz * Squares + dx);
        }
    }
}
