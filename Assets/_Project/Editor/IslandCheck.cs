using System.Diagnostics;
using System.Linq;
using Nullborne.Drift.World;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>Self-check for the island generator: run Tools > Drift > Check Islands after changing the preset or noise.</summary>
public static class IslandCheck
{
    [MenuItem("Tools/Drift/Check Islands")]
    public static void Run()
    {
        foreach (var path in AssetDatabase.FindAssets("t:TerrainPreset").Select(AssetDatabase.GUIDToAssetPath))
            Debug.Log(Check(AssetDatabase.LoadAssetAtPath<TerrainPreset>(path)));
    }

    public static string Check(TerrainPreset p, int seeds = 12, int resolution = 257)
    {
        float cell = p.plotSize / (resolution - 1), sea = p.seaDepth / p.TotalHeight;
        var report = new System.Text.StringBuilder($"{p.name}\n");
        int failures = 0;
        for (int seed = 1; seed <= seeds; seed++)
        {
            var h = IslandShape.Heights(seed, p, resolution);
            bool wetEdges = true;
            int land = 0, drivable = 0;
            float peak = 0;
            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                bool border = z == 0 || x == 0 || z == resolution - 1 || x == resolution - 1;
                if (border) { wetEdges &= h[z, x] < sea + (p.meadow ? 0.0001f : 0); continue; }
                if (h[z, x] < sea + 0.0001f) continue; // sea or plain
                land++;
                peak = Mathf.Max(peak, h[z, x]);
                float dx = h[z, x + 1] - h[z, x - 1], dz = h[z + 1, x] - h[z - 1, x];
                if (Mathf.Sqrt(dx * dx + dz * dz) * p.TotalHeight / (2 * cell) < 0.36f) drivable++; // under 20 degrees
            }
            float landShare = land / (float)(resolution * resolution), drivableShare = drivable / (float)Mathf.Max(1, land);
            var spot = IslandShape.FlatSpot(seed, h, p);
            bool repeatable = h.Cast<float>().SequenceEqual(IslandShape.Heights(seed, p, resolution).Cast<float>());
            bool ok = wetEdges && repeatable && landShare > 0.2f && landShare < 0.75f && drivableShare > 0.3f && spot.y >= p.beachHeight;
            if (!ok) failures++;
            report.AppendLine($"{(ok ? "ok  " : "FAIL")} seed {seed}: land {landShare:P0}, under 20 deg {drivableShare:P0}, peak {peak * p.TotalHeight - p.seaDepth:F0} m, start {spot.y:F0} m, wet edges {wetEdges}, repeatable {repeatable}");
        }
        var watch = Stopwatch.StartNew();
        IslandShape.Textures(IslandShape.Heights(1, p, 1025), p, 512);
        report.Append($"full size in {watch.ElapsedMilliseconds} ms, failures {failures}");
        if (failures > 0) Debug.LogError(report);
        return report.ToString();
    }
}
