using System.Linq;
using System.Text;
using Nullborne.Drift.Roads;
using Nullborne.Drift.World;
using UnityEditor;
using UnityEngine;

/// <summary>Self-check for mountain passes: run Tools > Drift > Check Roads after changing the mountain or road settings.</summary>
public static class RoadCheck
{
    [MenuItem("Tools/Drift/Check Roads")]
    public static void Run()
    {
        var settings = AssetDatabase.FindAssets("t:RoadSettings").Select(g => AssetDatabase.LoadAssetAtPath<RoadSettings>(AssetDatabase.GUIDToAssetPath(g))).First();
        var preset = AssetDatabase.FindAssets("t:TerrainPreset").Select(g => AssetDatabase.LoadAssetAtPath<TerrainPreset>(AssetDatabase.GUIDToAssetPath(g))).First(p => p.peakHeight > 0);
        foreach (float length in new[] { 0f, 0.5f, 1f })
        {
            var s = settings.ForLength(length);
            Debug.Log($"Road length {length:P0}: " + Check(preset, s, 6));
            Object.DestroyImmediate(s);
        }
    }

    public static string Check(TerrainPreset p, RoadSettings s, int seeds = 12, int resolution = 1025)
    {
        var report = new StringBuilder($"{p.name}\n");
        int failures = 0;
        for (int seed = 1; seed <= seeds; seed++)
        {
            var wild = IslandShape.Heights(seed, p, resolution);
            var plan = RouteGenerator.Generate(seed, wild, p.plotSize, p.TotalHeight, p.seaDepth, s);
            var road = plan.path.Samples(3);
            if (p.wildErosion > 0) wild = RoadGround.Blend(wild, IslandShape.Heights(seed, p, resolution, true), p.plotSize, road);
            var ground = RoadGround.Shape(wild, p.plotSize, p.TotalHeight, p.seaDepth, road, s.maxWidth, s.groundBlend, s.turnaroundRadius);

            float Height(float[,] h, Vector3 at)
            {
                int last = resolution - 1;
                float u = (at.x / p.plotSize + 0.5f) * last, v = (at.z / p.plotSize + 0.5f) * last;
                int i = Mathf.Clamp((int)u, 0, last - 1), j = Mathf.Clamp((int)v, 0, last - 1);
                return Mathf.Lerp(Mathf.Lerp(h[j, i], h[j, i + 1], u - i), Mathf.Lerp(h[j + 1, i], h[j + 1, i + 1], u - i), v - j) * p.TotalHeight - p.seaDepth;
            }

            float steepest = 0, tightest = float.MaxValue, poke = float.MinValue, cut = 0;
            for (int i = 1; i + 1 < road.Count; i++)
            {
                steepest = Mathf.Max(steepest, -road[i].forward.y);
                float turn = Vector3.Angle(road[i - 1].forward, road[i + 1].forward) * Mathf.Deg2Rad;
                if (turn > 0.001f) tightest = Mathf.Min(tightest, (road[i + 1].distance - road[i - 1].distance) / turn);
                cut = Mathf.Max(cut, Mathf.Abs(Height(wild, road[i].position) - road[i].position.y));
                foreach (int side in new[] { -1, 0, 1 })
                {
                    var at = RoadEdge.Point(road, i, side, 0, s.maxWidth / 2, s.turnaroundRadius);
                    poke = Mathf.Max(poke, Height(ground, at) - at.y);
                }
            }
            float end = road[road.Count - 1].position.y;
            int turns = RoadBuilder.FindTurns(road, 20).Count, sharp = RoadBuilder.FindTurns(road, 100).Count; // some hairpins turn a little under 135
            bool ok = plan.valid && (!p.meadow || end < 12) && steepest < s.steepestSlope + 0.02f && tightest > s.minHairpinRadius * 0.75f && poke < 0 && sharp >= plan.hairpins && turns < 60;
            if (!ok) failures++;
            report.AppendLine($"{(ok ? "ok  " : "FAIL")} seed {seed}: {plan.length:F0} m, {plan.drop:F0} m down to {end:F0} m, {plan.hairpins} hairpins, {turns} turns with signs, steepest {steepest:P0}, tightest radius {tightest:F0} m, deepest cut or fill {cut:F0} m, ground {poke:F1} m from the surface{(plan.valid ? "" : ", ROUTE RULES NOT MET")}");
        }
        report.Append($"failures {failures}");
        if (failures > 0) Debug.LogError(report);
        return report.ToString();
    }
}
