using System.Collections.Generic;
using Nullborne.Drift.Roads;
using Nullborne.Drift.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Nullborne.Drift.Music
{
    /// <summary>
    /// The song on BeatLights picks the mountain and plays during the run, from the top after every restart.
    /// Lights on both guardrails flash on its beat.
    /// </summary>
    [RequireComponent(typeof(BeatLights), typeof(DriftFlow))]
    [DefaultExecutionOrder(-100)] // before IslandGenerator builds the mountain and BeatLights looks for its lights
    public class SongLevel : MonoBehaviour
    {
        [SerializeField] IslandGenerator island;
        [Tooltip("How high the lights on the guardrails are, in metres.")]
        [SerializeField, Min(0.05f)] float lightHeight = 0.25f;

        Mesh lights;

        void Awake()
        {
            var song = GetComponent<BeatLights>().Song;
            GetComponent<AudioSource>().clip = song.clip; // Begin plays it before BeatLights is awake
            IslandGenerator.MenuSeed = song.seed;
            lights = new Mesh { name = "Rail lights", indexFormat = IndexFormat.UInt32 };
            var holder = new GameObject("Rail lights");
            holder.transform.SetParent(transform, false);
            holder.AddComponent<MeshFilter>().sharedMesh = lights;
            holder.AddComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            island.Restarted += Begin; // also called when the mountain is ready
        }

        void OnDestroy() => Destroy(lights);

        void Begin()
        {
            BuildLights();
            GetComponent<DriftFlow>().Flow = 0;
            GetComponent<AudioSource>().Play();
        }

        /// <summary>A 3 m bar on top of the rail, then a 3 m gap, down both sides of the road.</summary>
        void BuildLights()
        {
            const float Out = 0.2f; // the rail's thickness
            var road = island.Route;
            var settings = island.Road.Settings;
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (int side in new[] { -1, 1 })
            for (int i = 0; i + 1 < road.Count; i += 2)
            {
                int first = vertices.Count;
                foreach (int at in new[] { i, i + 1 })
                {
                    Vector3 Edge(float outwards, float up) => RoadEdge.Point(road, at, side, outwards, island.RoadWidth / 2, settings.turnaroundRadius) + Vector3.up * (settings.railHeight + up);
                    vertices.Add(Edge(0, 0));
                    vertices.Add(Edge(0, lightHeight));
                    vertices.Add(Edge(Out, lightHeight));
                }
                for (int face = 0; face < 2; face++) // the side facing the road, then the top
                {
                    int a = first + face, b = a + 1, c = a + 3, d = a + 4;
                    triangles.AddRange(side > 0 ? new[] { a, c, b, b, c, d } : new[] { a, b, c, b, d, c });
                }
            }
            lights.Clear();
            lights.SetVertices(vertices);
            lights.SetTriangles(triangles, 0);
        }
    }
}
