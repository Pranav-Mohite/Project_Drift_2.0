using System.Collections.Generic;
using UnityEngine;

namespace Nullborne.Drift.Roads
{
    /// <summary>Turns a road path into what you see and drive on: surface, lines, guardrails and their walls.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class RoadBuilder : MonoBehaviour
    {
        const int Stretch = 24; // samples in one piece, so pieces out of view can be skipped
        const float RailThickness = 0.5f, LineWidth = 0.4f, LineLift = 0.03f;

        [SerializeField] RoadSettings settings;
        [Tooltip("Slippery, so the car slides along the guardrails instead of stopping.")]
        [SerializeField] PhysicsMaterial railPhysics;

        public RoadSettings Settings => settings;

        readonly List<MeshFilter> pieces = new List<MeshFilter>();
        Mesh surface, walls;
        MeshCollider surfaceCollider, wallCollider;

        void OnDestroy()
        {
            foreach (var piece in pieces) if (piece) Destroy(piece.sharedMesh);
            Destroy(surface);
            Destroy(walls);
        }

        public void Build(List<RoadSample> road, float width)
        {
            if (!surface)
            {
                surface = new Mesh { name = "Road surface" };
                walls = new Mesh { name = "Guardrail walls" };
                GetComponent<MeshRenderer>().enabled = false; // the pieces copy its materials
                surfaceCollider = gameObject.AddComponent<MeshCollider>();
                wallCollider = gameObject.AddComponent<MeshCollider>();
                wallCollider.sharedMaterial = railPhysics;
            }

            float half = width / 2, radius = settings.turnaroundRadius;
            Strip NewStrip(int from, int to) => new Strip { road = road, half = half, radius = radius, from = from, to = to };
            int count = (road.Count - 2) / Stretch + 1;
            for (int i = 0; i < Mathf.Max(count, pieces.Count); i++)
            {
                if (i == pieces.Count) pieces.Add(NewPiece());
                pieces[i].gameObject.SetActive(i < count);
                if (i < count) BuildPiece(pieces[i].sharedMesh, () => NewStrip(i * Stretch, Mathf.Min(road.Count - 1, (i + 1) * Stretch)));
            }

            var drive = NewStrip(0, road.Count - 1);
            drive.Add(-1, RailThickness, 0, 1, RailThickness, 0);
            surface.Clear();
            surface.SetVertices(drive.vertices);
            surface.SetTriangles(drive.triangles, 0);
            surfaceCollider.sharedMesh = surface;

            BuildWalls(road, half);
            wallCollider.sharedMesh = walls;
        }

        MeshFilter NewPiece()
        {
            var piece = new GameObject("Road piece") { layer = gameObject.layer };
            piece.transform.SetParent(transform, false);
            piece.AddComponent<MeshRenderer>().sharedMaterials = GetComponent<MeshRenderer>().sharedMaterials;
            var filter = piece.AddComponent<MeshFilter>();
            filter.sharedMesh = new Mesh { name = "Road piece" };
            return filter;
        }

        void BuildPiece(Mesh look, System.Func<Strip> newStrip)
        {
            var drive = newStrip();
            drive.Add(-1, RailThickness, 0, 1, RailThickness, 0);

            var lines = newStrip();
            lines.Add(-1, -0.5f, LineLift, -1, -0.5f - LineWidth, LineLift);
            lines.Add(1, -0.5f - LineWidth, LineLift, 1, -0.5f, LineLift);
            lines.Add(0, -LineWidth / 2, LineLift, 0, LineWidth / 2, LineLift, true);

            var rails = newStrip();
            float top = settings.railHeight;
            foreach (int side in new[] { -1, 1 })
            {
                // Order the edges so each face looks outwards.
                void Face(float a, float ya, float b, float yb) { if (side > 0) rails.Add(side, a, ya, side, b, yb); else rails.Add(side, b, yb, side, a, ya); }
                Face(0, 0, 0, top);
                Face(0, top, RailThickness, top);
                Face(RailThickness, top, RailThickness, -1.5f);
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
            look.RecalculateBounds();
        }

        /// <summary>One closed loop: down the left side, around the end, back up the right side.</summary>
        void BuildWalls(List<RoadSample> road, float half)
        {
            var loop = new List<Vector3>();
            for (int i = 0; i < road.Count; i++) loop.Add(RoadEdge.Point(road, i, -1, 0, half, settings.turnaroundRadius));
            for (int i = road.Count - 2; i > 0; i--) loop.Add(RoadEdge.Point(road, i, 1, 0, half, settings.turnaroundRadius)); // the sides meet at both ends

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
            public List<RoadSample> road;
            public float half, radius;
            public int from, to; // samples
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<Vector2> uvs = new List<Vector2>();
            public readonly List<int> triangles = new List<int>();

            /// <summary>A ribbon along the road between two edges. Sides and offsets are those of RoadEdge.Point.</summary>
            public void Add(int leftSide, float left, float leftUp, int rightSide, float right, float rightUp, bool dashed = false)
            {
                int first = vertices.Count;
                for (int i = from; i <= to; i++)
                {
                    AddPoint(i, leftSide, left, leftUp);
                    AddPoint(i, rightSide, right, rightUp);
                }
                float length = road[road.Count - 1].distance;
                for (int i = from; i < to; i++)
                {
                    if (dashed && (road[i].distance % 12 > 5 || road[i].distance < radius * 2 || road[i].distance > length - radius * 2)) continue;
                    int a = first + (i - from) * 2;
                    triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }

            void AddPoint(int i, int side, float offset, float up)
            {
                var point = RoadEdge.Point(road, i, side, offset, half, radius);
                var from = point - road[i].position;
                vertices.Add(point + Vector3.up * up);
                uvs.Add(new Vector2(Vector3.Dot(from, road[i].Right) + up, road[i].distance + Vector3.Dot(from, road[i].forward)) / 4);
            }
        }
    }
}
