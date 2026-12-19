using System.Collections.Generic;
using UnityEngine;

namespace Nullborne.Drift.Roads
{
    /// <summary>Turns a road path into what you see and drive on: surface, lines, guardrails and their walls.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class RoadBuilder : MonoBehaviour
    {
        const float RailThickness = 0.5f, LineWidth = 0.4f, LineLift = 0.03f;

        [SerializeField] RoadSettings settings;
        [Tooltip("Slippery, so the car slides along the guardrails instead of stopping.")]
        [SerializeField] PhysicsMaterial railPhysics;

        public RoadSettings Settings => settings;

        Mesh look, surface, walls;
        MeshCollider surfaceCollider, wallCollider;

        void OnDestroy()
        {
            Destroy(look);
            Destroy(surface);
            Destroy(walls);
        }

        public void Build(List<RoadSample> road, float width)
        {
            if (!look)
            {
                look = new Mesh { name = "Road", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                surface = new Mesh { name = "Road surface" };
                walls = new Mesh { name = "Guardrail walls" };
                GetComponent<MeshFilter>().sharedMesh = look;
                surfaceCollider = gameObject.AddComponent<MeshCollider>();
                wallCollider = gameObject.AddComponent<MeshCollider>();
                wallCollider.sharedMaterial = railPhysics;
            }

            float half = width / 2, outer = half + RailThickness;
            var drive = new Strip();
            drive.Add(road, -outer, 0, outer, 0);

            var lines = new Strip();
            lines.Add(road, -half + 0.5f, LineLift, -half + 0.5f + LineWidth, LineLift);
            lines.Add(road, half - 0.5f - LineWidth, LineLift, half - 0.5f, LineLift);
            lines.Add(road, -LineWidth / 2, LineLift, LineWidth / 2, LineLift, true);

            var rails = new Strip();
            float top = settings.railHeight;
            foreach (int side in new[] { -1, 1 })
            {
                // Order the edges so each face looks outwards.
                void Face(float a, float ya, float b, float yb) { if (side > 0) rails.Add(road, a, ya, b, yb); else rails.Add(road, -b, yb, -a, ya); }
                Face(half, 0, half, top);
                Face(half, top, outer, top);
                Face(outer, top, outer, -1.5f);
            }

            look.Clear();
            look.subMeshCount = 3;
            var vertices = new List<Vector3>(drive.vertices);
            vertices.AddRange(lines.vertices);
            vertices.AddRange(rails.vertices);
            var uvs = new List<Vector2>(drive.uvs);
            uvs.AddRange(lines.uvs);
            uvs.AddRange(rails.uvs);
            look.SetVertices(vertices);
            look.SetUVs(0, uvs);
            look.SetTriangles(drive.triangles, 0);
            look.SetTriangles(lines.triangles, 1, true, drive.vertices.Count);
            look.SetTriangles(rails.triangles, 2, true, drive.vertices.Count + lines.vertices.Count);
            look.RecalculateNormals();

            surface.Clear();
            surface.SetVertices(drive.vertices);
            surface.SetTriangles(drive.triangles, 0);
            surfaceCollider.sharedMesh = surface;

            BuildWalls(road, half);
            wallCollider.sharedMesh = walls;
        }

        /// <summary>One closed loop: down the left side, across the end, back up the right side, across the start.</summary>
        void BuildWalls(List<RoadSample> road, float half)
        {
            var loop = new List<Vector3>();
            foreach (var s in road) loop.Add(s.position - s.Right * half);
            for (int i = road.Count - 1; i >= 0; i--) loop.Add(road[i].position + road[i].Right * half);

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var p in loop)
            {
                vertices.Add(p + Vector3.down);
                vertices.Add(p + Vector3.up * settings.wallHeight);
            }
            for (int i = 0; i < loop.Count; i++)
            {
                int a = i * 2, b = (i + 1) % loop.Count * 2;
                triangles.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1, a, b, a + 1, b, b + 1, a + 1 }); // both sides
            }
            walls.Clear();
            walls.SetVertices(vertices);
            walls.SetTriangles(triangles, 0);
        }

        class Strip
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<int> triangles = new List<int>();

            /// <summary>A ribbon along the road between two offsets (right is positive) and heights.</summary>
            public void Add(List<RoadSample> road, float left, float leftUp, float right, float rightUp, bool dashed = false)
            {
                int first = vertices.Count;
                foreach (var s in road)
                {
                    vertices.Add(s.position + s.Right * left + Vector3.up * leftUp);
                    vertices.Add(s.position + s.Right * right + Vector3.up * rightUp);
                    uvs.Add(new Vector2(left + leftUp, s.distance) / 4);
                    uvs.Add(new Vector2(right + rightUp, s.distance) / 4);
                }
                for (int i = 0; i + 1 < road.Count; i++)
                {
                    if (dashed && road[i].distance % 12 > 5) continue;
                    int a = first + i * 2;
                    triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }
        }
    }
}
