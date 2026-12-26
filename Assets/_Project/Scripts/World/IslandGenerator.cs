using System.Collections.Generic;
using Nullborne.Drift.Roads;
using UnityEngine;

namespace Nullborne.Drift.World
{
    /// <summary>Builds the island from a seed and puts the car on it. The sea is at y = 0.</summary>
    [RequireComponent(typeof(Terrain), typeof(TerrainCollider))] // the settings the tiles copy
    public class IslandGenerator : MonoBehaviour
    {
        const int HeightResolution = 1025, TextureResolution = 512, DetailResolution = 1024; // Unity needs 2^n + 1 and 2^n
        const float GrassReach = 140, ForestReach = 300; // metres from the road
        const float TreeView = 650; // metres; the mist hides the rest
        const float Undergrowth = 22; // small trees only grow this close to the road, where they can be seen

        [SerializeField] int seed = 1;
        [SerializeField] TerrainPreset preset;
        [Tooltip("In order: sand, grass, rock, snow. For a meadow preset: moss, gold, rust, earth.")]
        [SerializeField] TerrainLayer[] layers;
        [SerializeField] Rigidbody car;
        [SerializeField] Transform cameraRig;
        [Tooltip("Optional. Adds a downhill pass and starts the car at the top of it.")]
        [SerializeField] RoadBuilder road;
        [Tooltip("Optional. Turned to face up the road, so driving down heads into the sun. Its height in the sky is kept.")]
        [SerializeField] Light sun;
        [Tooltip("Optional grass tufts along the road, one for each of the first texture layers.")]
        [SerializeField] GameObject[] grass;
        [Tooltip("Tufts in each 3 x 3 m square.")]
        [SerializeField, Range(0, 16)] int grassDensity = 6;

        [Header("Forest")]
        [Tooltip("Optional trees along the road. Add one twice to see it twice as often.")]
        [SerializeField] GameObject[] trees;
        [Tooltip("How much bigger than the prefab they are planted.")]
        [SerializeField, Min(0.1f)] float treeScale = 4.4f;
        [Tooltip("Extra height on top of Tree Scale. 1 = the prefab's own shape, higher = taller and slimmer.")]
        [SerializeField, Range(0.5f, 3)] float treeHeight = 1.4f;
        [Tooltip("Metres between trees beside the road. Smaller = denser.")]
        [SerializeField, Range(3, 30)] float treeSpacing = 6;
        [Tooltip("The forest is dense up to this far from the road, in metres, then thins out.")]
        [SerializeField, Min(0)] float denseForest = 55;
        [Tooltip("Skip trees and ground that can't be seen from the road. Turn off to look around freely.")]
        [SerializeField] bool hideUnseen = true;

        Terrain[] tiles; // [z * across + x]
        int across = 1;
        float[,] land; // the ground as it is now, road included
        Sightlines sight;
        float[,] wild; // the ground before the road was cut into it
        List<RoadSample> route;
        string roadInfo = "";
        float roadWidth, builtWidth, roadLength, builtLength; // length: 0 = normal, 1 = winds around the whole mountain
        Vector3 start;
        string seedText;
        byte[,] grassy; // 1 where grass may grow, 2 on the road

        /// <summary>The seed picked in the menu. 0 = the scene was opened directly: use its own seed and show the test panel.</summary>
        public static long MenuSeed;

        /// <summary>The road width picked in the menu, in metres. 0 = the one in the road settings.</summary>
        public static float MenuWidth;

        /// <summary>The car was put back at the start, on this road or a new one.</summary>
        public event System.Action Restarted;

        public long Seed => MenuSeed != 0 ? MenuSeed : seed;
        public List<RoadSample> Route => route;
        public RoadBuilder Road => road;
        public float RoadWidth => roadWidth;
        /// <summary>False when the test panel changed the road's length, so its times can't be compared. The width is saved with the time.</summary>
        public bool StandardRoad => roadLength == 0;

        public void Restart() => PlaceCar(false);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ForgetMenu()
        {
            MenuSeed = 0;
            MenuWidth = 0;
        }

        void Awake()
        {
            if (MenuSeed != 0) seed = (int)(MenuSeed % int.MaxValue); // the generators take an int; seeds below 2,147,483,647 stay as they are
            if (road) roadWidth = MenuWidth > 0 ? MenuWidth : road.Settings.width;
            if (road) across = 16; // so hidden parts can be left out
            BuildTiles();
            if (road && trees.Length > 0) Forest = new Forest(trees);
            Generate(seed);
        }

        void BuildTiles()
        {
            var template = GetComponent<Terrain>();
            template.enabled = GetComponent<TerrainCollider>().enabled = false;
            var tufts = System.Array.ConvertAll(grass, tuft => new DetailPrototype
            {
                prototype = tuft, usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit,
                minWidth = 0.7f, maxWidth = 1.3f, minHeight = 0.6f, maxHeight = 1.3f, noiseSpread = 0.3f
            });
            tiles = new Terrain[across * across];
            for (int i = 0; i < tiles.Length; i++)
            {
                var data = new TerrainData
                {
                    heightmapResolution = (HeightResolution - 1) / across + 1, alphamapResolution = TextureResolution / across,
                    baseMapResolution = 1024 / across, terrainLayers = layers
                };
                data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
                data.SetDetailResolution(DetailResolution / across, 8); // small patches, so fewer tufts are drawn out of view
                data.detailPrototypes = tufts;
                var tile = new GameObject($"Ground {i % across}, {i / across}") { layer = gameObject.layer };
                tile.transform.SetParent(transform, false);
                var terrain = tiles[i] = tile.AddComponent<Terrain>();
                terrain.terrainData = data;
                terrain.materialTemplate = template.materialTemplate;
                terrain.heightmapPixelError = template.heightmapPixelError;
                terrain.basemapDistance = template.basemapDistance;
                terrain.detailObjectDistance = template.detailObjectDistance;
                terrain.shadowCastingMode = template.shadowCastingMode;
                terrain.drawInstanced = true; // the material needs GPU instancing on, or builds strip its shader and the ground turns white
                terrain.allowAutoConnect = false;
                tile.AddComponent<TerrainCollider>().terrainData = data;
            }
        }

        void OnDestroy()
        {
            foreach (var tile in tiles) if (tile) Destroy(tile.terrainData);
            Forest?.Destroy();
        }

        void LateUpdate()
        {
            if (Forest != null && Camera.main) Forest.Draw(Camera.main);
        }

        void Update()
        {
            if (car.position.y < -3) PlaceCar(true); // drove into the sea
        }

        public void Generate(int newSeed)
        {
            seed = newSeed;
            seedText = seed.ToString();
            transform.position = new Vector3(-preset.plotSize / 2, -preset.seaDepth, -preset.plotSize / 2);

            wild = IslandShape.Heights(seed, preset, HeightResolution);
            if (road)
            {
                builtLength = roadLength;
                var settings = road.Settings.ForLength(roadLength);
                var plan = RouteGenerator.Generate(seed, wild, preset.plotSize, preset.TotalHeight, preset.seaDepth, settings);
                Destroy(settings);
                route = plan.path.Samples(3);
                if (preset.wildErosion > 0) wild = RoadGround.Blend(wild, IslandShape.Heights(seed, preset, HeightResolution, true), preset.plotSize, route);
                if (sun)
                {
                    var down = route[^1].position - route[0].position;
                    sun.transform.rotation = Quaternion.Euler(sun.transform.eulerAngles.x, Mathf.Atan2(-down.x, -down.z) * Mathf.Rad2Deg, 0);
                }
                roadInfo = $"{plan.length / 1000:F1} km, {plan.drop:F0} m down, {plan.hairpins} hairpins";
                BuildRoad();
            }
            else
            {
                SetGround(wild);
                start = IslandShape.FlatSpot(seed, wild, preset) + new Vector3(-preset.plotSize / 2, 1, -preset.plotSize / 2);
            }
            PlaceCar(false);
        }

        public Forest Forest { get; private set; }

        void SetGround(float[,] heights)
        {
            land = heights;
            int step = (HeightResolution - 1) / across;
            float size = preset.plotSize / across;
            for (int z = 0; z < across; z++)
            for (int x = 0; x < across; x++)
            {
                var tile = tiles[z * across + x];
                bool seen = sight == null || TileSeen(x, z);
                tile.gameObject.SetActive(seen);
                if (!seen) continue;
                var part = new float[step + 1, step + 1];
                for (int j = 0; j <= step; j++)
                for (int i = 0; i <= step; i++) part[j, i] = heights[z * step + j, x * step + i];
                tile.terrainData.size = new Vector3(size, preset.TotalHeight, size);
                tile.terrainData.SetHeights(0, 0, part);
                tile.transform.localPosition = new Vector3(x * size, 0, z * size);
            }
            Terrain Neighbour(int x, int z) => x < 0 || z < 0 || x >= across || z >= across || !tiles[z * across + x].gameObject.activeSelf ? null : tiles[z * across + x];
            for (int z = 0; z < across; z++)
            for (int x = 0; x < across; x++)
            {
                var tile = tiles[z * across + x];
                if (!tile.gameObject.activeSelf) continue;
                tile.SetNeighbors(Neighbour(x - 1, z), Neighbour(x, z + 1), Neighbour(x + 1, z), Neighbour(x, z - 1));
                var colours = IslandShape.Textures(heights, preset, TextureResolution / across, across, x, z);
                tile.terrainData.SetAlphamaps(0, 0, colours);
                if (road && grass.Length > 0) PlantGrass(tile.terrainData, colours, x, z);
            }
        }

        bool TileSeen(int tileX, int tileZ)
        {
            int size = Sightlines.Squares / across;
            for (int z = tileZ * size; z < (tileZ + 1) * size; z++)
            for (int x = tileX * size; x < (tileX + 1) * size; x++)
                if (sight.ground[z * Sightlines.Squares + x]) return true;
            return false;
        }

        /// <summary>Marks where grass may grow: beside the road only, as nobody sees the rest up close.</summary>
        void MarkGrass()
        {
            const byte Near = 1, Road = 2;
            float cell = preset.plotSize / DetailResolution;
            grassy = new byte[DetailResolution, DetailResolution];
            void Mark(Vector3 at, float reach, byte value)
            {
                float px = (at.x + preset.plotSize / 2) / cell - 0.5f, pz = (at.z + preset.plotSize / 2) / cell - 0.5f, r = reach / cell;
                for (int z = Mathf.Max(0, Mathf.CeilToInt(pz - r)); z <= Mathf.Min(DetailResolution - 1, pz + r); z++)
                for (int x = Mathf.Max(0, Mathf.CeilToInt(px - r)); x <= Mathf.Min(DetailResolution - 1, px + r); x++)
                    if ((x - px) * (x - px) + (z - pz) * (z - pz) < r * r) grassy[z, x] = value;
            }
            for (int i = 0; i < route.Count; i += 8) Mark(route[i].position, GrassReach, Near);
            for (int i = 0; i < route.Count; i++) Mark(route[i].position, RoadEdge.HalfWidth(route, i, roadWidth / 2, road.Settings.turnaroundRadius) + cell, Road);
        }

        /// <summary>Tufts in the colour of the ground, for one tile.</summary>
        void PlantGrass(TerrainData data, float[,,] colours, int tileX, int tileZ)
        {
            int size = DetailResolution / across, texels = colours.GetLength(0);
            for (int layer = 0; layer < grass.Length; layer++)
            {
                var amount = new int[size, size];
                var rng = new System.Random(layer + tileZ * 1000 + tileX * 100);
                for (int z = 0; z < size; z++)
                for (int x = 0; x < size; x++)
                {
                    if (grassy[tileZ * size + z, tileX * size + x] != 1) continue;
                    int cz = z * texels / size, cx = x * texels / size;
                    if (colours[cz, cx, layer] > 0) amount[z, x] = grassDensity;
                    else if (colours[cz, cx, grass.Length] == 0 && rng.Next(4) == 0) amount[z, x] = grassDensity / 3; // some of the other colours, but none on bare earth
                }
                data.SetDetailLayer(0, 0, layer, amount);
            }
        }

        /// <summary>Height in metres above the plain, and how steep it is in degrees.</summary>
        (float height, float slope) Ground(Vector2 at)
        {
            int last = HeightResolution - 1;
            float u = Mathf.Clamp((at.x / preset.plotSize + 0.5f) * last, 0, last - 0.001f), v = Mathf.Clamp((at.y / preset.plotSize + 0.5f) * last, 0, last - 0.001f);
            int i = (int)u, j = (int)v;
            float a = land[j, i], b = land[j, i + 1], c = land[j + 1, i], d = land[j + 1, i + 1], cell = preset.plotSize / last;
            float height = Mathf.Lerp(Mathf.Lerp(a, b, u - i), Mathf.Lerp(c, d, u - i), v - j) * preset.TotalHeight - preset.seaDepth;
            float rise = new Vector2(b + d - a - c, c + d - a - b).magnitude / 2 * preset.TotalHeight / cell;
            return (height, Mathf.Atan(rise) * Mathf.Rad2Deg);
        }

        /// <summary>Dense forest beside the road, thinner further away. Branches stay clear of the guardrails.</summary>
        void PlantTrees()
        {
            if (Forest == null) return;
            Forest.Clear(sight, preset.plotSize);
            var rng = new System.Random(seed);
            float Between(float a, float b) => a + (b - a) * (float)rng.NextDouble();
            int n = Mathf.FloorToInt(preset.plotSize / treeSpacing);
            float half = preset.plotSize / 2;

            // One possible tree in each square, then its distance to the nearest edge of the road.
            var spots = new Vector2[n, n];
            var fromRoad = new float[n, n];
            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                spots[z, x] = new Vector2(x + Between(0.1f, 0.9f), z + Between(0.1f, 0.9f)) * treeSpacing - Vector2.one * half;
                fromRoad[z, x] = float.MaxValue;
            }
            for (int i = 0; i < route.Count; i++)
            {
                var at = new Vector2(route[i].position.x, route[i].position.z);
                float edge = RoadEdge.HalfWidth(route, i, roadWidth / 2, road.Settings.turnaroundRadius);
                float reach = i % 8 == 0 ? ForestReach : denseForest + edge; // far away a rough distance is enough
                for (int z = Mathf.Max(0, (int)((at.y + half - reach) / treeSpacing)); z <= Mathf.Min(n - 1, (int)((at.y + half + reach) / treeSpacing)); z++)
                for (int x = Mathf.Max(0, (int)((at.x + half - reach) / treeSpacing)); x <= Mathf.Min(n - 1, (int)((at.x + half + reach) / treeSpacing)); x++)
                    fromRoad[z, x] = Mathf.Min(fromRoad[z, x], Vector2.Distance(spots[z, x], at) - edge);
            }

            var sizes = System.Array.ConvertAll(trees, tree => tree.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size);
            float tallest = 0;
            foreach (var size in sizes) tallest = Mathf.Max(tallest, size.y);
            var small = new List<int>();
            var big = new List<int>();
            for (int k = 0; k < sizes.Length; k++) (sizes[k].y < tallest / 2 ? small : big).Add(k);
            if (small.Count == 0) small = big;

            var visible = new bool[Sightlines.Squares * Sightlines.Squares];
            foreach (var stop in sight.trees) foreach (int square in stop) visible[square] = true;

            for (int z = 0; z < n; z++)
            for (int x = 0; x < n; x++)
            {
                float distance = fromRoad[z, x];
                if (distance > ForestReach) continue;
                float scale = treeScale * Between(0.75f, 1.25f), turn = Between(0, 360), chance = Between(0, 1);
                int kind = big[rng.Next(big.Count)], shrub = small[rng.Next(small.Count)];
                bool Fits(int k) => distance > Mathf.Max(sizes[k].x, sizes[k].z) / 2 * scale + 1.5f;
                if (!Fits(kind) || (distance < Undergrowth && chance < 0.3f)) kind = shrub; // fills the gaps beside the road
                if (!Fits(kind) || chance > Mathf.Lerp(1, 0.2f, (distance - denseForest) / 80)) continue;
                var spot = spots[z, x];
                if (!visible[Forest.SquareAt(new Vector3(spot.x, 0, spot.y), preset.plotSize)]) continue;
                var (height, slope) = Ground(spot);
                if (slope > preset.rockSlope) continue; // bare rock, as the ground texture shows
                Forest.Add(kind, new Vector3(spot.x, height - 0.4f, spot.y), turn, new Vector3(scale, scale * treeHeight, scale));
            }
            Forest.Finish();
        }

        void BuildRoad()
        {
            builtWidth = roadWidth;
            var ground = RoadGround.Shape(wild, preset.plotSize, preset.TotalHeight, preset.seaDepth, route, roadWidth, road.Settings.groundBlend, road.Settings.turnaroundRadius);
            float tallest = 0;
            foreach (var tree in trees) tallest = Mathf.Max(tallest, tree.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size.y * treeScale * treeHeight * 1.25f);
            sight = new Sightlines(ground, preset, route, roadWidth / 2, tallest, TreeView);
            if (!hideUnseen) sight.ShowAll();
            MarkGrass();
            SetGround(ground);
            PlantTrees();
            road.Build(route, roadWidth);
        }

        /// <param name="stayNear">On a road: the nearest point instead of the start.</param>
        void PlaceCar(bool stayNear)
        {
            var facing = Quaternion.identity;
            if (road)
            {
                int at = Mathf.RoundToInt(road.Settings.turnaroundRadius / 3); // the middle of the turning circle: samples are 3 m apart
                if (stayNear)
                    for (int i = at; i < route.Count - 6; i++)
                        if ((route[i].position - car.position).sqrMagnitude < (route[at].position - car.position).sqrMagnitude) at = i;
                start = route[at].position + Vector3.up;
                facing = Quaternion.LookRotation(route[at].forward);
            }
            if (!stayNear) new AnyCar(car).ResetCheckPoints(start, facing * Vector3.forward);
            car.linearVelocity = car.angularVelocity = Vector3.zero;
            car.position = car.transform.position = cameraRig.position = start;
            car.rotation = car.transform.rotation = facing;
            cameraRig.rotation = Quaternion.Euler(0, facing.eulerAngles.y, 0);
            foreach (var trail in car.GetComponentsInChildren<TrailRenderer>()) trail.Clear();
            if (!stayNear) Restarted?.Invoke();
        }

        // shortcut: temporary IMGUI panel, replace it when the real map UI is built
        void OnGUI()
        {
            if (MenuSeed != 0) return; // a real run: the road must not change
            GUILayout.BeginArea(new Rect(10, 10, 210, road ? 255 : 100), GUI.skin.box);
            GUILayout.Label("Island seed");
            seedText = GUILayout.TextField(seedText, 9);
            int wanted = 0;
            if (GUILayout.Button("Generate")) int.TryParse(seedText, out wanted);
            if (GUILayout.Button("Reroll")) wanted = Random.Range(1, 999999999);
            if (road)
            {
                if (GUILayout.Button("Back to start")) PlaceCar(false);
                GUILayout.Label(roadInfo);
                GUILayout.Label("Road length: normal to whole mountain");
                roadLength = GUILayout.HorizontalSlider(roadLength, 0, 1);
                GUILayout.Label($"Road width: {roadWidth:F0} m");
                roadWidth = Mathf.Round(GUILayout.HorizontalSlider(roadWidth, road.Settings.minWidth, road.Settings.maxWidth));
            }
            GUILayout.EndArea();
            if (road && roadLength != builtLength && GUIUtility.hotControl == 0) wanted = seed; // same mountain, new road
            else if (road && roadWidth != builtWidth && GUIUtility.hotControl == 0) // rebuild once the slider is let go
            {
                BuildRoad();
                PlaceCar(true);
            }
            if (wanted == 0) return;
            GUI.FocusControl(null); // otherwise driving keys are typed into the seed box
            Generate(wanted);
        }
    }
}
