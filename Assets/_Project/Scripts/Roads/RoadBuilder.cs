using System.Collections.Generic;
using UnityEngine;

namespace Nullborne.Drift.Roads
{
    /// <summary>Turns a road path into what you see and drive on: surface, lines, guardrails and their walls.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class RoadBuilder : MonoBehaviour
    {
        const int Stretch = 24; // samples in one piece, so pieces out of view can be skipped
        const float RailThickness = 0.2f, LineWidth = 0.4f, LineLift = 0.03f;

        [SerializeField] RoadSettings settings;
        [Tooltip("Slippery, so the car slides along the guardrails instead of stopping.")]
        [SerializeField] PhysicsMaterial railPhysics;
        [Tooltip("Chevron boards on the outside of every turn. Its picture points left; right turns mirror it.")]
        [SerializeField] Material turnSign;
        [SerializeField, Min(0.3f)] float turnSignWidth = 1.2f;
        [Tooltip("Metres between boards along a turn.")]
        [SerializeField, Min(3)] float turnSignSpacing = 30;
        [Tooltip("Degrees the road must turn in one bend to get boards.")]
        [SerializeField, Range(10, 135)] float turnSignAngle = 20;

        public RoadSettings Settings => settings;

        readonly List<MeshFilter> pieces = new List<MeshFilter>();
        bool[] hairpin; // per sample: its guardrails get the striped material (the renderer's 4th)
        Mesh surface, walls, signs;
        MeshCollider surfaceCollider, wallCollider;

        void OnDestroy()
        {
            foreach (var piece in pieces) if (piece) Destroy(piece.sharedMesh);
            Destroy(surface);
            Destroy(walls);
            Destroy(signs);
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
            hairpin = FindHairpins(road);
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
            if (turnSign) BuildSigns(road, half, radius);
        }

        /// <summary>Flat chevron boards just behind the outside rail of each turn, facing the car coming down.</summary>
        void BuildSigns(List<RoadSample> road, float half, float radius)
        {
            if (!signs)
            {
                signs = new Mesh { name = "Turn signs" };
                var holder = new GameObject("Turn signs") { layer = gameObject.layer };
                holder.transform.SetParent(transform, false);
                holder.AddComponent<MeshFilter>().sharedMesh = signs;
                holder.AddComponent<MeshRenderer>().sharedMaterial = turnSign;
                // shortcut: the saved _EMISSION keyword is lost when Play starts (cause not found), so the sign's glow is switched on here.
                if (turnSign.HasProperty("_EmissionColor")) turnSign.EnableKeyword("_EMISSION"); // the night sign has no glow of its own
            }
            var tex = turnSign.mainTexture;
            float width = turnSignWidth, height = width * tex.height / tex.width;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            foreach (var (start, end, left) in FindTurns(road, turnSignAngle))
            {
                int from = start + (end - start) / 8, to = end - (end - start) / 8; // not where the road is still nearly straight
                int outside = left ? 1 : -1;
                float length = road[to].distance - road[from].distance;
                float next = road[from].distance + length % turnSignSpacing / 2; // the row sits in the middle of the turn
                for (int i = from; i <= to; i++)
                {
                    if (road[i].distance < next) continue;
                    next = road[i].distance + turnSignSpacing;
                    var foot = RoadEdge.Point(road, i, outside, RailThickness + 0.4f, half, radius);
                    var toCar = road[Mathf.Max(0, i - 12)].position - foot; // face the car on its way into the bend
                    toCar.y = 0;
                    var across = Vector3.Cross(Vector3.up, -toCar).normalized * (width / 2); // the driver's right
                    int first = vertices.Count;
                    vertices.Add(foot - across);
                    vertices.Add(foot - across + Vector3.up * height);
                    vertices.Add(foot + across + Vector3.up * height);
                    vertices.Add(foot + across);
                    float l = left ? 0 : 1, r = 1 - l; // mirror the left-pointing picture for right turns
                    uvs.AddRange(new[] { new Vector2(l, 0), new Vector2(l, 1), new Vector2(r, 1), new Vector2(r, 0) });
                    triangles.AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
                }
            }
            signs.Clear();
            signs.SetVertices(vertices);
            signs.SetUVs(0, uvs);
            signs.SetTriangles(triangles, 0);
            signs.RecalculateNormals();
            signs.RecalculateBounds();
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

            Strip Rails(bool striped)
            {
                var rails = newStrip();
                float top = settings.railHeight;
                rails.railHeight = top;
                rails.keep = i => hairpin[i] == striped;
                foreach (int side in new[] { -1, 1 })
                {
                    // Order the edges so each face looks outwards.
                    void Face(float a, float ya, float b, float yb) { if (side > 0) rails.Add(side, a, ya, side, b, yb); else rails.Add(side, b, yb, side, a, ya); }
                    Face(0, 0, 0, top);
                    Face(0, top, RailThickness, top);
                    Face(RailThickness, top, RailThickness, -1.5f);
                }
                return rails;
            }
            var strips = new[] { drive, lines, Rails(false), Rails(true) };

            look.Clear();
            look.subMeshCount = strips.Length;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            foreach (var strip in strips) { vertices.AddRange(strip.vertices); uvs.AddRange(strip.uvs); }
            look.SetVertices(vertices);
            look.SetUVs(0, uvs);
            for (int s = 0, first = 0; s < strips.Length; first += strips[s].vertices.Count, s++)
                look.SetTriangles(strips[s].triangles, s, false, first);
            look.RecalculateNormals();
            look.RecalculateBounds();
        }

        /// <summary>Marks samples where the road turns over 135 degrees within 100 m. Hairpins turn about 180; normal corners, even tight ones, much less.</summary>
        static bool[] FindHairpins(List<RoadSample> road)
        {
            const float Reach = 50, Turn = 135;
            var marks = new bool[road.Count];
            int back = 0, ahead = 0;
            for (int i = 0; i < road.Count; i++)
            {
                while (road[i].distance - road[back].distance > Reach) back++;
                while (ahead < road.Count - 1 && road[ahead + 1].distance - road[i].distance <= Reach) ahead++;
                Vector3 a = road[back].forward, b = road[ahead].forward;
                a.y = b.y = 0;
                marks[i] = Vector3.Angle(a, b) > Turn;
            }
            return marks;
        }

        /// <summary>Every stretch that keeps bending one way for at least this many degrees in all.</summary>
        public static List<(int from, int to, bool left)> FindTurns(List<RoadSample> road, float degrees)
        {
            const int Reach = 4;     // samples each way (12 m), so small wobbles don't count
            const float Bend = 7;    // degrees within that reach: a radius under about 200 m
            float Heading(int a, int b)
            {
                Vector3 u = road[a].forward, v = road[b].forward;
                u.y = v.y = 0;
                return Vector3.SignedAngle(u, v, Vector3.up); // over 0: to the right
            }
            int Side(int i)
            {
                float turn = Heading(Mathf.Max(0, i - Reach), Mathf.Min(road.Count - 1, i + Reach));
                return turn > Bend ? 1 : turn < -Bend ? -1 : 0;
            }
            var turns = new List<(int, int, bool)>();
            for (int a = 0; a < road.Count; a++)
            {
                int side = Side(a), b = a;
                if (side == 0) continue;
                float total = 0;
                for (; b + 1 < road.Count && Side(b + 1) == side; b++) total += Heading(b, b + 1);
                if (total * side >= degrees) turns.Add((a, b, side < 0));
                a = b;
            }
            return turns;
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
            public float railHeight; // over 0: guardrail mapping, one picture per post (2 m) and the rail's full height
            public System.Func<int, bool> keep; // which samples get faces; null: all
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
                    if (keep != null && !keep(i)) continue;
                    int a = first + (i - from) * 2;
                    triangles.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 });
                }
            }

            void AddPoint(int i, int side, float offset, float up)
            {
                var point = RoadEdge.Point(road, i, side, offset, half, radius);
                var from = point - road[i].position;
                vertices.Add(point + Vector3.up * up);
                float along = road[i].distance + Vector3.Dot(from, road[i].forward);
                // 0.98 at most: the rail's top would sit exactly on the picture's edge, where it wraps round to the gaps between posts.
                uvs.Add(railHeight > 0 ? new Vector2(along / 2, Mathf.Min(up / railHeight, 0.98f)) : new Vector2(Vector3.Dot(from, road[i].Right) + up, along) / 4);
            }
        }
    }
}
