using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Nullborne.Drift.World
{
    /// <summary>Draws the trees in view, skipping those hidden behind the mountain. Tree materials need GPU instancing.</summary>
    public class Forest
    {
        const int Batch = 500; // what fits in one instanced draw
        const float DetailReach = 45; // metres; further trunks are plain boxes
        const float ShadowLength = 120; // metres; a tree out of view but closer than this can still cast a shadow into it
        const int PlainTrunk = 40; // only parts with more triangles than this get a plain version

        public int Planted { get; private set; }
        public int Drawn { get; private set; }

        readonly Mesh[] meshes;
        readonly Mesh[][] plain; // per kind and part; null where the original is simple enough
        readonly Material[][] materials;
        readonly List<Matrix4x4>[] planting;
        readonly Matrix4x4[][] placed; // per kind, sorted by square
        readonly int[][] starts;
        readonly List<int>[] squares;
        readonly Bounds[] bounds = new Bounds[Sightlines.Squares * Sightlines.Squares];
        readonly bool[] used = new bool[Sightlines.Squares * Sightlines.Squares];
        readonly Matrix4x4[] batch = new Matrix4x4[Batch];
        readonly Plane[] view = new Plane[6];
        Sightlines sight;
        float plotSize;

        public Forest(GameObject[] kinds)
        {
            meshes = System.Array.ConvertAll(kinds, k => k.GetComponentInChildren<MeshFilter>().sharedMesh);
            materials = System.Array.ConvertAll(kinds, k => k.GetComponentInChildren<MeshRenderer>().sharedMaterials);
            plain = System.Array.ConvertAll(meshes, PlainParts);
            planting = System.Array.ConvertAll(kinds, k => new List<Matrix4x4>());
            squares = System.Array.ConvertAll(kinds, k => new List<int>());
            placed = new Matrix4x4[kinds.Length][];
            starts = new int[kinds.Length][];
        }

        public void Destroy()
        {
            foreach (var parts in plain) foreach (var mesh in parts) if (mesh) Object.Destroy(mesh);
        }

        public void Clear(Sightlines sightlines, float size)
        {
            sight = sightlines;
            plotSize = size;
            foreach (var list in planting) list.Clear();
            foreach (var list in squares) list.Clear();
            System.Array.Clear(used, 0, used.Length);
        }

        public static int SquareAt(Vector3 position, float plotSize)
        {
            int Along(float at) => Mathf.Clamp((int)((at / plotSize + 0.5f) * Sightlines.Squares), 0, Sightlines.Squares - 1);
            return Along(position.z) * Sightlines.Squares + Along(position.x);
        }

        public void Add(int kind, Vector3 position, float turn, Vector3 scale)
        {
            int square = SquareAt(position, plotSize);
            planting[kind].Add(Matrix4x4.TRS(position, Quaternion.Euler(0, turn, 0), scale));
            squares[kind].Add(square);
            var size = Vector3.Scale(meshes[kind].bounds.size, scale);
            float across = Mathf.Max(size.x, size.z) * 1.42f;
            var box = new Bounds(position + Vector3.up * size.y / 2, new Vector3(across, size.y, across));
            if (used[square]) bounds[square].Encapsulate(box); else bounds[square] = box;
            used[square] = true;
        }

        public void Finish()
        {
            Planted = 0;
            for (int k = 0; k < meshes.Length; k++)
            {
                var start = starts[k] = new int[used.Length + 1];
                foreach (int square in squares[k]) start[square + 1]++;
                for (int i = 0; i < used.Length; i++) start[i + 1] += start[i];
                var next = (int[])start.Clone();
                placed[k] = new Matrix4x4[planting[k].Count];
                for (int i = 0; i < placed[k].Length; i++) placed[k][next[squares[k][i]]++] = planting[k][i];
                Planted += placed[k].Length;
            }
        }

        public void Draw(Camera camera)
        {
            Drawn = 0;
            if (sight == null) return;
            GeometryUtility.CalculateFrustumPlanes(camera, view);
            var eye = camera.transform.position;
            var seen = sight.trees[sight.NearestStop(eye)];
            float shadows = UniversalRenderPipeline.asset.shadowDistance;
            for (int k = 0; k < meshes.Length; k++)
            {
                DrawKind(k, seen, eye, 0, DetailReach, true, true);
                DrawKind(k, seen, eye, DetailReach, Mathf.Max(DetailReach, shadows), false, true);
                DrawKind(k, seen, eye, Mathf.Max(DetailReach, shadows), float.MaxValue, false, false);
            }
        }

        void DrawKind(int kind, int[] seen, Vector3 eye, float from, float to, bool detailed, bool shadows)
        {
            int filled = 0;
            foreach (int square in seen)
            {
                int first = starts[kind][square], count = starts[kind][square + 1] - first;
                if (count == 0) continue;
                float away = Mathf.Sqrt(bounds[square].SqrDistance(eye));
                if (away < from || away >= to) continue;
                if ((!shadows || away > ShadowLength) && !GeometryUtility.TestPlanesAABB(view, bounds[square])) continue;
                while (count > 0)
                {
                    int take = Mathf.Min(count, Batch - filled);
                    System.Array.Copy(placed[kind], first, batch, filled, take);
                    filled += take;
                    first += take;
                    count -= take;
                    if (filled == Batch) { Flush(kind, filled, detailed, shadows); filled = 0; }
                }
            }
            if (filled > 0) Flush(kind, filled, detailed, shadows);
        }

        void Flush(int kind, int count, bool detailed, bool shadows)
        {
            Drawn += count;
            for (int part = 0; part < materials[kind].Length; part++)
            {
                var how = new RenderParams(materials[kind][part])
                {
                    worldBounds = new Bounds(Vector3.zero, Vector3.one * plotSize * 2), // already sorted out above
                    shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = shadows
                };
                bool simple = !detailed && plain[kind][part];
                Graphics.RenderMeshInstanced(how, simple ? plain[kind][part] : meshes[kind], simple ? 0 : part, batch, count);
            }
        }

        static Mesh[] PlainParts(Mesh mesh)
        {
            var parts = new Mesh[mesh.subMeshCount];
            for (int i = 0; i < parts.Length; i++)
                if (mesh.GetIndexCount(i) / 3 > PlainTrunk) parts[i] = Trunk(mesh.GetSubMesh(i).bounds);
            return parts;
        }

        /// <summary>Four sides, narrower at the top.</summary>
        static Mesh Trunk(Bounds box)
        {
            var vertices = new Vector3[10];
            var normals = new Vector3[10];
            var uvs = new Vector2[10];
            var triangles = new List<int>();
            float radius = Mathf.Min(box.extents.x, box.extents.z) * 0.8f;
            for (int i = 0; i <= 4; i++)
            {
                var outward = Quaternion.Euler(0, i * 90, 0) * Vector3.forward;
                var centre = new Vector3(box.center.x, 0, box.center.z);
                vertices[i * 2] = centre + outward * radius + Vector3.up * box.min.y;
                vertices[i * 2 + 1] = centre + outward * (radius * 0.4f) + Vector3.up * box.max.y;
                normals[i * 2] = normals[i * 2 + 1] = outward;
                uvs[i * 2] = new Vector2(i / 4f, 0);
                uvs[i * 2 + 1] = new Vector2(i / 4f, box.size.y / (radius * 5));
                if (i == 4) break;
                int a = i * 2;
                triangles.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 });
            }
            return new Mesh { name = "Plain trunk", vertices = vertices, normals = normals, uv = uvs, triangles = triangles.ToArray() };
        }
    }
}
