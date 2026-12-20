using System.Collections.Generic;
using UnityEngine;

namespace Nullborne.Drift.Roads
{
    /// <summary>Plans a downhill pass from the summit to the foot of the mountain. Same seed and ground, same road.</summary>
    public static class RouteGenerator
    {
        const float Cell = 12, Step = 4, PointSpacing = 48, PointTurn = 18, Margin = 8; // a curve point every 48 m, or every 18 degrees

        public struct Result
        {
            public RoadPath path;
            public float length, drop;
            public int hairpins;
            /// <summary>False if no attempt met the length and spacing rules; the path is then the closest one.</summary>
            public bool valid;
        }

        /// <summary>One step of the walk, with all it needs to carry on from there.</summary>
        struct Node
        {
            public Vector3 position;
            public float heading, slope, travelled, turned, radius, leg, steepEnough;
            public int side, left, turn, hairpins; // left: hairpins still to come in this group. turn: -1 or 1 inside a hairpin
        }

        /// <param name="heights">[z, x], 0 to 1, as Unity's TerrainData uses.</param>
        /// <param name="plotSize">Plot width in metres, centred on the origin.</param>
        public static Result Generate(int seed, float[,] heights, float plotSize, float totalHeight, float seaDepth, RoadSettings s)
        {
            var ground = new Ground { heights = heights, size = plotSize, height = totalHeight, sea = seaDepth };
            Vector3 summit = ground.Summit();
            var rng = new System.Random(seed);
            var best = new Result();
            float bestScore = float.MinValue;
            int steps = 200000, found = 0; // caps the planning time
            while (steps > 0 && found < 3)
            {
                var nodes = Walk(rng, ground, summit, s, ref steps, out bool arrived);
                float length = nodes.Count * Step;
                int hairpins = nodes[nodes.Count - 1].hairpins;
                bool room = AddTurnarounds(nodes, s);
                bool valid = arrived && room && length >= s.minLength && length <= s.maxLength && hairpins >= 2;
                if (valid) found++;
                // Prefer a complete road, then plenty of hairpins.
                float score = (valid ? 100000 : 0) + Mathf.Min(length, s.maxLength) + hairpins * 300;
                if (nodes.Count < 20 || score <= bestScore) continue;
                bestScore = score;
                best = new Result { path = ToPath(nodes), length = length, drop = nodes[0].position.y - nodes[nodes.Count - 1].position.y, hairpins = hairpins, valid = valid };
            }
            return best;
        }

        /// <summary>Adds a straight, level stretch at both ends for the turning circles. False if another part of the road is in the way.</summary>
        static bool AddTurnarounds(List<Node> nodes, RoadSettings s)
        {
            int count = Mathf.CeilToInt(2 * s.turnaroundRadius / Step);
            float clear = s.turnaroundRadius + s.maxWidth / 2 + Margin;
            Node first = nodes[0], last = nodes[nodes.Count - 1];
            Vector3 Ahead(Node n, float distance) => n.position + Quaternion.Euler(0, n.heading, 0) * Vector3.forward * distance;
            Vector3 top = Ahead(first, -s.turnaroundRadius), bottom = Ahead(last, s.turnaroundRadius);
            bool free = true;
            for (int i = 0; i < nodes.Count; i++)
            {
                Vector2 p = new Vector2(nodes[i].position.x, nodes[i].position.z);
                if (i * Step > clear && Vector2.Distance(p, new Vector2(top.x, top.z)) < clear) free = false;
                if ((nodes.Count - 1 - i) * Step > clear && Vector2.Distance(p, new Vector2(bottom.x, bottom.z)) < clear) free = false;
            }
            var before = new List<Node>();
            for (int i = count; i > 0; i--) { var n = first; n.position = Ahead(first, -i * Step); before.Add(n); }
            for (int i = 1; i <= count; i++) { var n = last; n.position = Ahead(last, i * Step); nodes.Add(n); }
            nodes.InsertRange(0, before);
            return free;
        }

        /// <summary>Walks downhill to the plain. When it gets stuck it goes back a little and tries another way.</summary>
        static List<Node> Walk(System.Random rng, Ground ground, Vector3 summit, RoadSettings s, ref int steps, out bool arrived)
        {
            float Between(float a, float b) => a + (b - a) * (float)rng.NextDouble();
            var nodes = new List<Node>();
            arrived = false;
            float gap = s.maxWidth + Margin, noise = Between(0, 250);
            int apart = Mathf.CeilToInt(gap * 2.6f / Step); // road length a hairpin needs before its sides may count
            var visited = new int[Mathf.CeilToInt(ground.size / Cell) + 1, Mathf.CeilToInt(ground.size / Cell) + 1]; // first node in each cell, plus one

            float around = Between(0, 360);
            var at = new Node { side = rng.Next(2) * 2 - 1, slope = s.slope, leg = s.minLeg, steepEnough = Between(0.24f, 0.36f) };
            at.position = summit + Quaternion.Euler(0, around, 0) * Vector3.forward * 50;
            at.position.y = ground.Height(at.position.x, at.position.z);
            at.heading = around + at.side * 70;

            int retries = 250, stuck = 0, furthest = 0, back = 0;
            float room = float.MaxValue;
            while (steps-- > 0 && nodes.Count * Step < s.maxLength + 400)
            {
                Vector3 p = at.position;
                float land = ground.Height(p.x, p.z);
                if (nodes.Count % 2 == 0) room = Room(nodes, visited, ground.size, p, apart, gap * 1.9f); // every 8 m is enough
                if (room < gap || Mathf.Abs(p.y - land) > s.maxCut || at.turned > 230) // ran into itself, left the ground or spun round
                {
                    if (retries-- == 0 || nodes.Count < 2) break;
                    bool progress = nodes.Count > furthest + 25;
                    stuck = progress ? 0 : stuck + 1;
                    if (stuck > 25) break; // a dead end: start a new road instead
                    back = progress ? 40 : Mathf.Min(back + 25, 150);
                    furthest = Mathf.Max(furthest, nodes.Count);
                    int keep = Mathf.Max(Mathf.Min(5, nodes.Count - 1), nodes.Count - back - rng.Next(40));
                    for (int i = nodes.Count - 1; i >= keep; i--)
                    {
                        ref int used = ref visited[CellAt(nodes[i].position.x, ground.size), CellAt(nodes[i].position.z, ground.size)];
                        if (used == i + 1) used = 0;
                    }
                    at = nodes[keep];
                    nodes.RemoveRange(keep, nodes.Count - keep);
                    room = float.MaxValue;
                    noise = Between(0, 250);
                    at.leg = rng.NextDouble() < 0.6 ? at.travelled + Between(40, 200) : Between(0, s.minLeg); // turn back later or sooner than last time
                    continue;
                }
                nodes.Add(at);
                ref int cell = ref visited[CellAt(p.x, ground.size), CellAt(p.z, ground.size)];
                if (cell == 0) cell = nodes.Count;
                float distance = nodes.Count * Step;
                if (land < 1.5f && distance > 300) { arrived = true; break; } // reached the plain

                Vector2 down = ground.Downhill(p.x, p.z, 45);
                float steepness = Mathf.Max(down.magnitude, 0.01f);
                float downHeading = Mathf.Atan2(down.x, down.y) * Mathf.Rad2Deg;
                float wish = at.left > 0 ? s.groupSlope : s.slope;

                // Follow the hillside at an angle that gives the slope we want. The bends come from its ridges and valleys.
                // Above the ground it turns along the hill or up it, below the ground it turns down, so the road finds the hillside again.
                float dip = Mathf.Asin(Mathf.Clamp((wish - (p.y - land) * 0.008f) / steepness, -0.4f, 0.9f)) * Mathf.Rad2Deg;
                float wanted = downHeading + at.side * (90 - dip);
                if (at.turn == 0)
                {
                    wanted += (Mathf.PerlinNoise(distance / 140, noise) - 0.5f) * 4 * s.wander;
                    // Earlier road is always uphill, so turning downhill keeps clear of it.
                    wanted = Mathf.LerpAngle(wanted, downHeading, Mathf.InverseLerp(gap * (at.left > 0 ? 1.2f : 1.7f), gap, room) * 0.7f);
                }

                float error = Mathf.DeltaAngle(at.heading, wanted);
                if (at.turn != 0)
                {
                    float turn = Step / at.radius * Mathf.Rad2Deg;
                    at.heading += at.turn * turn;
                    at.turned += turn;
                    if (Mathf.Abs(Mathf.DeltaAngle(at.heading, wanted)) < 15)
                    {
                        at.turn = 0;
                        at.turned = at.travelled = 0;
                        at.leg = at.left > 0 ? Between(s.minGroupLeg, s.maxGroupLeg) : s.minLeg;
                        at.steepEnough = Between(0.24f, 0.36f);
                    }
                }
                else
                {
                    float most = Step / s.minCornerRadius * Mathf.Rad2Deg;
                    at.heading += Mathf.Clamp(error * 0.15f, -most, most);
                    at.travelled += Step;
                    if (at.travelled > at.leg && Mathf.Abs(error) < 35 && (at.left > 0 || steepness > at.steepEnough || at.travelled > s.maxLeg))
                    {
                        at.left = at.left > 0 ? at.left - 1 : rng.Next(s.minGroup, s.maxGroup + 1) - 1;
                        at.turn = Mathf.DeltaAngle(at.heading, downHeading) > 0 ? 1 : -1; // always turn back on the downhill side
                        at.radius = Between(s.minHairpinRadius, s.maxHairpinRadius);
                        at.side = -at.side;
                        at.hairpins++;
                    }
                }

                // Go down steadily, drifting back towards the ground when the road leaves it.
                float target = Mathf.Clamp((at.left > 0 ? s.groupSlope : s.slope) + (p.y - land) * 0.012f, 0.005f, s.steepestSlope);
                at.slope = Mathf.Lerp(at.slope, target, 0.12f);
                float angle = at.heading * Mathf.Deg2Rad;
                at.position = p + new Vector3(Mathf.Sin(angle), -at.slope, Mathf.Cos(angle)) * Step;
            }
            return nodes;
        }

        static int CellAt(float along, float size) => Mathf.Clamp((int)((along + size / 2) / Cell), 0, Mathf.CeilToInt(size / Cell));

        /// <summary>Distance to the earlier road, up to the given reach.</summary>
        static float Room(List<Node> nodes, int[,] visited, float size, Vector3 p, int apart, float reach)
        {
            float nearest = reach * reach;
            int cx = CellAt(p.x, size), cz = CellAt(p.z, size), cells = Mathf.CeilToInt(reach / Cell), last = visited.GetLength(0) - 1;
            for (int x = Mathf.Max(0, cx - cells); x <= Mathf.Min(last, cx + cells); x++)
            for (int z = Mathf.Max(0, cz - cells); z <= Mathf.Min(last, cz + cells); z++)
            {
                int node = visited[x, z] - 1;
                if (node < 0 || node > nodes.Count - apart) continue;
                float dx = nodes[node].position.x - p.x, dz = nodes[node].position.z - p.z;
                nearest = Mathf.Min(nearest, dx * dx + dz * dz);
            }
            return Mathf.Sqrt(nearest);
        }

        static RoadPath ToPath(List<Node> nodes)
        {
            var path = new RoadPath();
            int previous = 0;
            for (int i = 0; i < nodes.Count; i++)
            {
                float gap = (i - previous) * Step;
                if (i > 0 && i < nodes.Count - 1 && gap < PointSpacing && Mathf.Abs(nodes[i].heading - nodes[previous].heading) < PointTurn) continue;
                if (i > 0)
                {
                    var last = path.points[path.points.Count - 1];
                    last.handleForward = gap / 3;
                    path.points[path.points.Count - 1] = last;
                }
                previous = i;
                Vector3 before = nodes[Mathf.Max(0, i - 1)].position, after = nodes[Mathf.Min(nodes.Count - 1, i + 1)].position;
                path.points.Add(new RoadPoint { position = nodes[i].position, direction = (after - before).normalized, handleBack = gap / 3 });
            }
            return path;
        }

        struct Ground
        {
            public float[,] heights;
            public float size, height, sea;

            public float Height(float x, float z)
            {
                int last = heights.GetLength(0) - 1;
                float u = Mathf.Clamp((x / size + 0.5f) * last, 0, last - 0.001f), v = Mathf.Clamp((z / size + 0.5f) * last, 0, last - 0.001f);
                int i = (int)u, j = (int)v;
                float fu = u - i, fv = v - j;
                return Mathf.Lerp(Mathf.Lerp(heights[j, i], heights[j, i + 1], fu), Mathf.Lerp(heights[j + 1, i], heights[j + 1, i + 1], fu), fv) * height - sea;
            }

            /// <summary>Downhill direction, with the slope as its length. Reach smooths out small bumps.</summary>
            public Vector2 Downhill(float x, float z, float reach) =>
                new Vector2(Height(x - reach, z) - Height(x + reach, z), Height(x, z - reach) - Height(x, z + reach)) / (2 * reach);

            public Vector3 Summit()
            {
                var best = Vector3.down;
                for (float z = -size / 2; z < size / 2; z += 10)
                for (float x = -size / 2; x < size / 2; x += 10)
                {
                    float h = Height(x, z);
                    if (h > best.y) best = new Vector3(x, h, z);
                }
                return best;
            }
        }
    }
}
