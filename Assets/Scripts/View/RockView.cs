using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// The rock itself, merged into 8x8-tile chunks: 36 draw calls where there used to be 1024
    /// cubes. Every vertex is a pure function of its world position, so tiles and chunks meet
    /// without seams, and digging one tile rebuilds only the chunks that touch it.
    /// </summary>
    public class RockView : MonoBehaviour
    {
        const int ChunkSize = 8;
        const int TopCuts = 4;
        const int WallRows = 5;

        GridManager _grid;
        DungeonLight _light;
        Material _material;

        readonly Dictionary<Vector2Int, Mesh> _chunks = new Dictionary<Vector2Int, Mesh>();
        readonly HashSet<Vector2Int> _dirty = new HashSet<Vector2Int>();

        readonly List<Vector3> _vertices = new List<Vector3>();
        readonly List<Vector3> _normals = new List<Vector3>();
        readonly List<Color32> _colours = new List<Color32>();
        readonly List<int> _triangles = new List<int>();

        public int ChunkCount => _chunks.Count;

        public void Configure(GridManager grid, DungeonLight light, Exploration fog)
        {
            _grid = grid;
            _light = light;
            _material = new Material(Resources.Load<Shader>("Shaders/DKRock"));

            for (int x = -DungeonLight.Border; x < grid.Width + DungeonLight.Border; x += ChunkSize)
            for (int z = -DungeonLight.Border; z < grid.Depth + DungeonLight.Border; z += ChunkSize)
            {
                var key = ChunkOf(x, z);
                var go = new GameObject($"Rock {key.x},{key.y}", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(transform, false);
                go.GetComponent<MeshRenderer>().sharedMaterial = _material;

                var mesh = new Mesh { name = go.name };
                mesh.MarkDynamic();
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                _chunks[key] = mesh;
                Rebuild(key, mesh);
            }

            BuildFloor();

            grid.TileDug += (x, z, was) => MarkDirty(x, z);
            fog.Revealed += MarkDirty;
        }

        void OnDestroy()
        {
            foreach (var mesh in _chunks.Values) Destroy(mesh);
            Destroy(_material);
        }

        void BuildFloor()
        {
            var go = new GameObject("Floor", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);

            float w = _grid.Width, d = _grid.Depth;
            var mesh = new Mesh { name = "Floor" };
            mesh.vertices = new[] { Vector3.zero, new Vector3(0f, 0f, d), new Vector3(w, 0f, d), new Vector3(w, 0f, 0f) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            go.GetComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = new Material(Resources.Load<Shader>("Shaders/DKFloor"));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Vector2Int ChunkOf(int x, int z) =>
            new Vector2Int(Mathf.FloorToInt(x / (float)ChunkSize), Mathf.FloorToInt(z / (float)ChunkSize));

        void MarkDirty(int x, int z)
        {
            // Diagonals included: the rounding of an edge depends on all eight neighbours.
            for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
                _dirty.Add(ChunkOf(x + i, z + j));
        }

        void LateUpdate()
        {
            if (_dirty.Count == 0) return;

            foreach (var key in _dirty)
                if (_chunks.TryGetValue(key, out var mesh)) Rebuild(key, mesh);

            _dirty.Clear();
        }

        // ---------------------------------------------------------------- building

        void Rebuild(Vector2Int key, Mesh mesh)
        {
            _vertices.Clear();
            _normals.Clear();
            _colours.Clear();
            _triangles.Clear();

            for (int x = key.x * ChunkSize; x < (key.x + 1) * ChunkSize; x++)
            for (int z = key.y * ChunkSize; z < (key.y + 1) * ChunkSize; z++)
            {
                if (!_light.LooksSolid(x, z)) continue;

                AddTop(x, z);
                AddWall(x, z, 1, 0);
                AddWall(x, z, -1, 0);
                AddWall(x, z, 0, 1);
                AddWall(x, z, 0, -1);
                AddNuggets(x, z);
            }

            mesh.Clear();
            mesh.SetVertices(_vertices);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colours);
            mesh.SetTriangles(_triangles, 0);
            mesh.RecalculateBounds();
        }

        void AddTop(int x, int z)
        {
            int first = _vertices.Count;

            for (int j = 0; j <= TopCuts; j++)
            for (int i = 0; i <= TopCuts; i++)
            {
                float px = x + i / (float)TopCuts, pz = z + j / (float)TopCuts;
                const float E = 0.06f;
                float h = Height(px, pz);
                var p = Push(new Vector3(px, h, pz));

                _vertices.Add(p);
                _normals.Add(new Vector3(Height(px - E, pz) - Height(px + E, pz), 2f * E,
                                         Height(px, pz - E) - Height(px, pz + E)).normalized);
                _colours.Add(default);
            }

            AddGrid(first, TopCuts, TopCuts, false);
        }

        void AddWall(int x, int z, int dx, int dz)
        {
            if (_light.LooksSolid(x + dx, z + dz)) return;

            // Origin and direction along the face, chosen so the winding faces the open tile.
            var origin = new Vector3(x + (dx > 0 ? 1f : 0f), 0f, z + (dz > 0 ? 1f : 0f));
            var along = new Vector3(Mathf.Abs(dz), 0f, Mathf.Abs(dx));
            var outward = new Vector3(dx, 0f, dz);
            int first = _vertices.Count;

            for (int j = 0; j <= WallRows; j++)
            for (int i = 0; i <= TopCuts; i++)
            {
                var flat = origin + along * (i / (float)TopCuts);
                float v = j / (float)WallRows;
                const float E = 0.04f;

                var p = WallPoint(flat, v);
                var du = WallPoint(flat + along * E, v) - WallPoint(flat - along * E, v);
                var dv = WallPoint(flat, Mathf.Min(1f, v + E)) - WallPoint(flat, Mathf.Max(0f, v - E));
                var n = Vector3.Cross(dv, du).normalized;
                if (Vector3.Dot(n, outward) < 0f) n = -n;
                // The lip turns upwards into the top surface instead of ending in a knife edge.
                n = Vector3.Slerp(n, Vector3.up, Mathf.Clamp01((v - 0.8f) * 2.2f));

                _vertices.Add(p);
                _normals.Add(n);
                _colours.Add(default);
            }

            AddGrid(first, TopCuts, WallRows, dx < 0 || dz > 0);
        }

        Vector3 WallPoint(Vector3 flat, float v) =>
            Push(new Vector3(flat.x, Height(flat.x, flat.z) * v, flat.z));

        void AddGrid(int first, int columns, int rows, bool flip)
        {
            int stride = columns + 1;
            for (int j = 0; j < rows; j++)
            for (int i = 0; i < columns; i++)
            {
                int a = first + j * stride + i, b = a + 1, c = a + stride, d = c + 1;
                Triangle(a, flip ? b : c, flip ? c : b);
                Triangle(b, flip ? d : c, flip ? c : d);
            }
        }

        void Triangle(int a, int b, int c)
        {
            _triangles.Add(a);
            _triangles.Add(b);
            _triangles.Add(c);
        }

        /// <summary>Lumps of gold pushing out of a seam that can be seen.</summary>
        void AddNuggets(int x, int z)
        {
            if (!_light.IsKnown(x, z)) return;
            if (_grid.GetTileState(x, z) == TileState.GemSeam) AddCrystals(x, z);
            if (_grid.GetTileState(x, z) != TileState.GoldSeam) return;

            for (int i = 0; i < 7; i++)
            {
                float px = x + 0.14f + 0.72f * DetailTextures.Hash(x * 7 + i, z, 21);
                float pz = z + 0.14f + 0.72f * DetailTextures.Hash(x, z * 7 + i, 22);
                float r = Mathf.Lerp(0.045f, 0.12f, DetailTextures.Hash(x + i, z - i, 23));
                AddLump(Push(new Vector3(px, Height(px, pz) + r * 0.1f, pz)), r, x * 31 + z * 17 + i, 1f, new Color32(255, 0, 0, 0));
            }
        }

        /// <summary>A gem seam stands up out of the rock, so it can be told from gold at a glance.</summary>
        void AddCrystals(int x, int z)
        {
            for (int i = 0; i < 11; i++)
            {
                float a = i * 137.5f * Mathf.Deg2Rad, r = 0.40f * Mathf.Sqrt(i / 11f);
                float px = x + 0.5f + Mathf.Cos(a) * r, pz = z + 0.5f + Mathf.Sin(a) * r;
                float size = Mathf.Lerp(0.17f, 0.08f, r / 0.4f) * (0.8f + 0.5f * DetailTextures.Hash(x + i, z - i, 24));
                AddLump(Push(new Vector3(px, Height(px, pz) + size * 0.5f, pz)), size, x * 31 + z * 17 + i, 2.4f,
                        new Color32(0, 255, (byte)(255f * DetailTextures.Hash(i, x + z, 25)), 0));
            }
        }

        static readonly Vector3[] Octa =
        {
            Vector3.up, Vector3.right, Vector3.forward, Vector3.left, Vector3.back, Vector3.down,
        };

        static readonly int[] OctaFaces = { 0, 2, 1, 0, 3, 2, 0, 4, 3, 0, 1, 4 };

        void AddLump(Vector3 at, float r, int seed, float tall, Color32 colour)
        {
            var turn = Quaternion.Euler(DetailTextures.Hash(seed, 1, 1) * 50f, DetailTextures.Hash(seed, 2, 1) * 360f,
                                        DetailTextures.Hash(seed, 3, 1) * 50f);

            // Flat faces on purpose, so each one catches a torch at a different moment.
            for (int f = 0; f < OctaFaces.Length; f += 3)
            {
                var a = at + turn * Octa[OctaFaces[f]] * (r * tall);
                var b = at + turn * Octa[OctaFaces[f + 1]] * (r * 0.9f);
                var c = at + turn * Octa[OctaFaces[f + 2]] * (r * 0.9f);
                var n = Vector3.Cross(b - a, c - a).normalized;
                int first = _vertices.Count;

                _vertices.Add(a);
                _vertices.Add(b);
                _vertices.Add(c);
                for (int k = 0; k < 3; k++)
                {
                    _normals.Add(n);
                    _colours.Add(colour);
                }

                Triangle(first, first + 1, first + 2);
            }
        }

        // ---------------------------------------------------------------- shape

        /// <summary>Rough on top, worn down where it meets open floor, and rising past the map.</summary>
        float Height(float x, float z)
        {
            float h = 1f + (Noise(x * 1.3f, z * 1.3f) - 0.5f) * 0.20f + (Noise(x * 3.7f + 9f, z * 3.7f) - 0.5f) * 0.09f;

            const float Bevel = 0.16f;
            float open = OpenDistance(x, z);
            if (open < Bevel)
            {
                float t = 1f - open / Bevel;
                h -= t * t * 0.13f;
            }

            float beyond = Mathf.Max(Mathf.Max(-x, x - _grid.Width), Mathf.Max(-z, z - _grid.Depth));
            if (beyond > 0f)
                h += Mathf.Min(beyond, 5f) * (0.10f + 0.38f * Noise(x * 0.55f + 40f, z * 0.55f));

            return h;
        }

        /// <summary>How far to the nearest open tile, up to a third of a tile away.</summary>
        float OpenDistance(float x, float z)
        {
            float best = 1f;
            int cx = Mathf.FloorToInt(x), cz = Mathf.FloorToInt(z);

            for (int i = cx - 1; i <= cx + 1; i++)
            for (int j = cz - 1; j <= cz + 1; j++)
            {
                if (_light.LooksSolid(i, j)) continue;
                float dx = Mathf.Max(0f, Mathf.Max(i - x, x - i - 1f));
                float dz = Mathf.Max(0f, Mathf.Max(j - z, z - j - 1f));
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dz * dz));
            }

            return best;
        }

        /// <summary>
        /// Pushes a point about a little, by the same amount whoever asks, so walls bulge and
        /// the tops of neighbouring tiles still share their edge exactly.
        /// </summary>
        static Vector3 Push(Vector3 p)
        {
            const float Amount = 0.13f;
            float lift = Mathf.Clamp01(p.y * 2.5f) * 0.6f + 0.4f;
            p.x += (Noise(p.z * 2.3f + p.y * 2.1f, p.x * 2.3f + 5f) - 0.5f) * Amount * lift;
            p.z += (Noise(p.x * 2.3f + 17f, p.z * 2.3f + p.y * 2.1f) - 0.5f) * Amount * lift;
            return p;
        }

        static float Noise(float x, float y)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = DetailTextures.Hash(xi, yi, 3), b = DetailTextures.Hash(xi + 1, yi, 3);
            float c = DetailTextures.Hash(xi, yi + 1, 3), d = DetailTextures.Hash(xi + 1, yi + 1, 3);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }
    }
}
