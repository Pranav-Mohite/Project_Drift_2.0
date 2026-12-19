using System.Collections.Generic;
using Nullborne.Drift.Roads;
using UnityEngine;

namespace Nullborne.Drift.World
{
    /// <summary>Builds the island from a seed and puts the car on it. The sea is at y = 0.</summary>
    [RequireComponent(typeof(Terrain), typeof(TerrainCollider))]
    public class IslandGenerator : MonoBehaviour
    {
        const int HeightResolution = 1025, TextureResolution = 512; // Unity needs 2^n + 1 and 2^n

        [SerializeField] int seed = 1;
        [SerializeField] TerrainPreset preset;
        [Tooltip("In order: sand, grass, rock, snow.")]
        [SerializeField] TerrainLayer[] layers;
        [SerializeField] Rigidbody car;
        [SerializeField] Transform cameraRig;
        [Tooltip("Optional. Adds a downhill pass and starts the car at the top of it.")]
        [SerializeField] RoadBuilder road;

        TerrainData data;
        float[,] wild; // the ground before the road was cut into it
        List<RoadSample> route;
        string roadInfo = "";
        float roadWidth, builtWidth, roadLength, builtLength; // length: 0 = normal, 1 = winds around the whole mountain
        Vector3 start;
        string seedText;

        void Awake()
        {
            if (road) roadWidth = road.Settings.width;
            data = new TerrainData { heightmapResolution = HeightResolution, alphamapResolution = TextureResolution, terrainLayers = layers };
            Generate(seed);
            GetComponent<Terrain>().terrainData = data;
            GetComponent<TerrainCollider>().terrainData = data;
        }

        void OnDestroy() => Destroy(data);

        void Update()
        {
            if (car.position.y < -3) PlaceCar(true); // drove into the sea
        }

        public void Generate(int newSeed)
        {
            seed = newSeed;
            seedText = seed.ToString();
            data.size = new Vector3(preset.plotSize, preset.TotalHeight, preset.plotSize);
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

        void SetGround(float[,] heights)
        {
            data.SetHeights(0, 0, heights);
            data.SetAlphamaps(0, 0, IslandShape.Textures(heights, preset, TextureResolution));
        }

        void BuildRoad()
        {
            builtWidth = roadWidth;
            SetGround(RoadGround.Shape(wild, preset.plotSize, preset.TotalHeight, preset.seaDepth, route, roadWidth, road.Settings.groundBlend));
            road.Build(route, roadWidth);
        }

        /// <param name="stayNear">On a road: the nearest point instead of the start.</param>
        void PlaceCar(bool stayNear)
        {
            var facing = Quaternion.identity;
            if (road)
            {
                int at = 6; // a little way in from the wall behind the start
                if (stayNear)
                    for (int i = at; i < route.Count - 6; i++)
                        if ((route[i].position - car.position).sqrMagnitude < (route[at].position - car.position).sqrMagnitude) at = i;
                start = route[at].position + Vector3.up;
                facing = Quaternion.LookRotation(route[at].forward);
            }
            car.linearVelocity = car.angularVelocity = Vector3.zero;
            car.position = car.transform.position = cameraRig.position = start;
            car.rotation = car.transform.rotation = facing;
            cameraRig.rotation = Quaternion.Euler(0, facing.eulerAngles.y, 0);
            foreach (var trail in car.GetComponentsInChildren<TrailRenderer>()) trail.Clear();
        }

        // shortcut: temporary IMGUI panel, replace it when the real map UI is built
        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 210, road ? 255 : 100), GUI.skin.box);
            GUILayout.Label("Island seed");
            seedText = GUILayout.TextField(seedText, 9);
            int wanted = 0;
            if (GUILayout.Button("Generate")) int.TryParse(seedText, out wanted);
            if (GUILayout.Button("Reroll")) wanted = Random.Range(1, 1000000);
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
