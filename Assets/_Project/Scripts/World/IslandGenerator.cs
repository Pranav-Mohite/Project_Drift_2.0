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

        TerrainData data;
        Vector3 start;
        string seedText;

        void Awake()
        {
            data = new TerrainData { heightmapResolution = HeightResolution, alphamapResolution = TextureResolution, terrainLayers = layers };
            Generate(seed);
            GetComponent<Terrain>().terrainData = data;
            GetComponent<TerrainCollider>().terrainData = data;
        }

        void OnDestroy() => Destroy(data);

        void Update()
        {
            if (car.position.y < -3) PlaceCar(); // drove into the sea
        }

        public void Generate(int newSeed)
        {
            seed = newSeed;
            seedText = seed.ToString();
            data.size = new Vector3(preset.plotSize, preset.TotalHeight, preset.plotSize);
            transform.position = new Vector3(-preset.plotSize / 2, -preset.seaDepth, -preset.plotSize / 2);

            var heights = IslandShape.Heights(seed, preset, HeightResolution);
            data.SetHeights(0, 0, heights);
            data.SetAlphamaps(0, 0, IslandShape.Textures(heights, preset, TextureResolution));

            start = IslandShape.FlatSpot(seed, heights, preset) + new Vector3(-preset.plotSize / 2, 1, -preset.plotSize / 2);
            PlaceCar();
        }

        void PlaceCar()
        {
            car.linearVelocity = car.angularVelocity = Vector3.zero;
            car.position = car.transform.position = cameraRig.position = start;
            car.rotation = car.transform.rotation = Quaternion.identity;
            foreach (var trail in car.GetComponentsInChildren<TrailRenderer>()) trail.Clear();
        }

        // shortcut: temporary IMGUI panel, replace it when the real map UI is built
        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(10, 10, 150, 100), GUI.skin.box);
            GUILayout.Label("Island seed");
            seedText = GUILayout.TextField(seedText, 9);
            int wanted = 0;
            if (GUILayout.Button("Generate")) int.TryParse(seedText, out wanted);
            if (GUILayout.Button("Reroll")) wanted = Random.Range(1, 1000000);
            GUILayout.EndArea();
            if (wanted == 0) return;
            GUI.FocusControl(null); // otherwise driving keys are typed into the seed box
            Generate(wanted);
        }
    }
}
