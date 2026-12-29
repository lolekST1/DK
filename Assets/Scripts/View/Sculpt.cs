using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// Clay. Shapes are pressed together as a signed distance field and skinned with surface
    /// nets, so an arm grows out of a shoulder instead of being pushed through it. This is how
    /// the project gets modelled creatures without shipping a single model file.
    ///
    /// Vertex colour is the shape's own, its alpha is occlusion; uv carries gloss (above 1 is
    /// metal) and glow, which is what DKEntity.shader reads.
    /// </summary>
    public class Sculpt
    {
        enum Form { Ball, Limb, Box }

        struct Shape
        {
            public Form Form;
            public Vector3 A, B;
            public float Ra, Rb;
            public Quaternion Unturn;
            public Color Colour;
            public float Gloss, Glow, Blend;
            public bool Carve;
        }

        readonly List<Shape> _shapes = new List<Shape>();

        Color _colour = Color.grey;
        float _gloss = 0.3f, _glow, _blend = 0.03f;

        // ---------------------------------------------------------------- describing it

        /// <summary>The material of everything added after this.</summary>
        public Sculpt Paint(float r, float g, float b, float gloss = 0.3f, float glow = 0f)
        {
            if (Lang.Sweet) (r, g, b, gloss) = Sugar(r, g, b, gloss);
            return Ice(r, g, b, gloss, glow);
        }

        /// <summary>A material that is already as sweet as it should be.</summary>
        public Sculpt Ice(float r, float g, float b, float gloss = 0.6f, float glow = 0f)
        {
            _colour = new Color(r, g, b).linear;
            _gloss = gloss;
            _glow = glow;
            return this;
        }

        /// <summary>
        /// Whatever has no candy model of its own keeps its shape and is made of sweets: stone and
        /// iron turn pink, dark things light, and metal shines like hard candy.
        /// </summary>
        static (float, float, float, float) Sugar(float r, float g, float b, float gloss)
        {
            Color.RGBToHSV(new Color(r, g, b), out float h, out float s, out float v);
            if (s < 0.22f) (h, s) = (0.93f, 0.30f);
            var c = Color.HSVToRGB(h, Mathf.Min(s, 0.60f), Mathf.Lerp(0.68f, 1f, v));
            return (c.r, c.g, c.b, Mathf.Min(gloss, 0.9f));
        }

        /// <summary>How softly the shapes added after this melt into the rest.</summary>
        public Sculpt Soft(float blend)
        {
            _blend = blend;
            return this;
        }

        public Sculpt Ball(float x, float y, float z, float rx, float ry, float rz, bool carve = false) =>
            Add(Form.Ball, new Vector3(x, y, z), new Vector3(rx, ry, rz), 0f, 0f, Quaternion.identity, carve);

        public Sculpt Ball(float x, float y, float z, float r) => Ball(x, y, z, r, r, r);

        public Sculpt Limb(float ax, float ay, float az, float bx, float by, float bz, float ra, float rb) =>
            Add(Form.Limb, new Vector3(ax, ay, az), new Vector3(bx, by, bz), ra, rb, Quaternion.identity, false);

        public Sculpt Box(float x, float y, float z, float hx, float hy, float hz, float round = 0.01f,
                          float pitch = 0f, float yaw = 0f, float roll = 0f, bool carve = false) =>
            Add(Form.Box, new Vector3(x, y, z), new Vector3(hx, hy, hz), round, 0f,
                Quaternion.Inverse(Quaternion.Euler(pitch, yaw, roll)), carve);

        /// <summary>The same shape on both sides. Give the right-hand one.</summary>
        public Sculpt Balls(float x, float y, float z, float rx, float ry, float rz) =>
            Ball(x, y, z, rx, ry, rz).Ball(-x, y, z, rx, ry, rz);

        public Sculpt Limbs(float ax, float ay, float az, float bx, float by, float bz, float ra, float rb) =>
            Limb(ax, ay, az, bx, by, bz, ra, rb).Limb(-ax, ay, az, -bx, by, bz, ra, rb);

        Sculpt Add(Form form, Vector3 a, Vector3 b, float ra, float rb, Quaternion unturn, bool carve)
        {
            _shapes.Add(new Shape
            {
                Form = form, A = a, B = b, Ra = ra, Rb = rb, Unturn = unturn, Carve = carve,
                Colour = _colour, Gloss = _gloss, Glow = _glow, Blend = _blend,
            });
            return this;
        }

        // ---------------------------------------------------------------- the field

        static float Distance(in Shape s, Vector3 p)
        {
            switch (s.Form)
            {
                case Form.Ball:
                {
                    var q = p - s.A;
                    float ax = q.x / s.B.x, ay = q.y / s.B.y, az = q.z / s.B.z;
                    float k0 = Mathf.Sqrt(ax * ax + ay * ay + az * az);
                    ax /= s.B.x;
                    ay /= s.B.y;
                    az /= s.B.z;
                    float k1 = Mathf.Sqrt(ax * ax + ay * ay + az * az);
                    return k1 < 1e-5f ? -Mathf.Min(s.B.x, Mathf.Min(s.B.y, s.B.z)) : k0 * (k0 - 1f) / k1;
                }
                case Form.Limb:
                {
                    var ab = s.B - s.A;
                    float t = Mathf.Clamp01(Vector3.Dot(p - s.A, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
                    return (p - s.A - ab * t).magnitude - Mathf.Lerp(s.Ra, s.Rb, t);
                }
                default:
                {
                    var q = s.Unturn * (p - s.A);
                    float x = Mathf.Abs(q.x) - s.B.x + s.Ra, y = Mathf.Abs(q.y) - s.B.y + s.Ra,
                          z = Mathf.Abs(q.z) - s.B.z + s.Ra;
                    float ox = Mathf.Max(x, 0f), oy = Mathf.Max(y, 0f), oz = Mathf.Max(z, 0f);
                    return Mathf.Sqrt(ox * ox + oy * oy + oz * oz)
                         + Mathf.Min(Mathf.Max(x, Mathf.Max(y, z)), 0f) - s.Ra;
                }
            }
        }

        float Field(Vector3 p)
        {
            float d = 1e3f;
            for (int i = 0; i < _shapes.Count; i++)
            {
                var s = _shapes[i];
                float e = Distance(s, p);

                if (s.Carve)
                {
                    d = Mathf.Max(d, -e);
                    continue;
                }

                float h = Mathf.Max(s.Blend - Mathf.Abs(d - e), 0f);
                d = Mathf.Min(d, e) - (s.Blend > 0f ? h * h * 0.25f / s.Blend : 0f);
            }

            return d;
        }

        // ---------------------------------------------------------------- skinning it

        /// <summary>Turns the clay into a mesh. The cell size decides how fine the skin is.</summary>
        public Mesh Bake(string name, float cell)
        {
            var bounds = new Bounds();
            bool any = false;
            foreach (var s in _shapes)
            {
                if (s.Carve) continue;
                var b = s.Form == Form.Limb
                    ? new Bounds((s.A + s.B) * 0.5f, Vector3.zero)
                    : new Bounds(s.A, Vector3.one * 2f * (s.Form == Form.Box ? s.B.magnitude : 0f));
                if (s.Form == Form.Ball) b = new Bounds(s.A, s.B * 2f);
                if (s.Form == Form.Limb)
                {
                    float r = Mathf.Max(s.Ra, s.Rb) * 2f;
                    b.Encapsulate(new Bounds(s.A, Vector3.one * r));
                    b.Encapsulate(new Bounds(s.B, Vector3.one * r));
                }

                if (any) bounds.Encapsulate(b);
                else bounds = b;
                any = true;
            }

            bounds.Expand(cell * 4f);
            var min = bounds.min;
            int nx = Mathf.CeilToInt(bounds.size.x / cell) + 1;
            int ny = Mathf.CeilToInt(bounds.size.y / cell) + 1;
            int nz = Mathf.CeilToInt(bounds.size.z / cell) + 1;

            var field = new float[nx * ny * nz];
            for (int z = 0, i = 0; z < nz; z++)
            for (int y = 0; y < ny; y++)
            for (int x = 0; x < nx; x++, i++)
                field[i] = Field(min + new Vector3(x, y, z) * cell);

            var at = new int[field.Length];
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            int sy = nx, sz = nx * ny;

            // One vertex per cell the surface passes through, at the average of its crossings.
            for (int z = 0; z < nz - 1; z++)
            for (int y = 0; y < ny - 1; y++)
            for (int x = 0; x < nx - 1; x++)
            {
                int o = z * sz + y * sy + x;
                var sum = Vector3.zero;
                int n = 0;

                for (int e = 0; e < 12; e++)
                {
                    int a = EdgeA[e], b = EdgeB[e];
                    float fa = field[o + (a & 1) + ((a >> 1) & 1) * sy + (a >> 2) * sz];
                    float fb = field[o + (b & 1) + ((b >> 1) & 1) * sy + (b >> 2) * sz];
                    if (fa < 0f == fb < 0f) continue;

                    float t = fa / (fa - fb);
                    var pa = new Vector3(a & 1, (a >> 1) & 1, a >> 2);
                    var pb = new Vector3(b & 1, (b >> 1) & 1, b >> 2);
                    sum += pa + (pb - pa) * t;
                    n++;
                }

                if (n == 0) continue;
                at[o] = vertices.Count;
                vertices.Add(min + (new Vector3(x, y, z) + sum / n) * cell);
            }

            for (int z = 1; z < nz - 1; z++)
            for (int y = 1; y < ny - 1; y++)
            for (int x = 1; x < nx - 1; x++)
            {
                int o = z * sz + y * sy + x;
                bool inside = field[o] < 0f;
                if (inside != field[o + 1] < 0f) Quad(at[o - sy - sz], at[o - sz], at[o], at[o - sy], inside);
                if (inside != field[o + sy] < 0f) Quad(at[o - 1 - sz], at[o - 1], at[o], at[o - sz], inside);
                if (inside != field[o + sz] < 0f) Quad(at[o - 1 - sy], at[o - sy], at[o], at[o - 1], inside);
            }

            void Quad(int a, int b, int c, int d, bool inside)
            {
                // Unity wants clockwise seen from outside.
                if (inside) (b, d) = (d, b);
                triangles.Add(a); triangles.Add(d); triangles.Add(c);
                triangles.Add(a); triangles.Add(c); triangles.Add(b);
            }

            return Finish(name, vertices, triangles, cell);
        }

        static readonly int[] EdgeA = { 0, 2, 4, 6, 0, 1, 4, 5, 0, 1, 2, 3 };
        static readonly int[] EdgeB = { 1, 3, 5, 7, 2, 3, 6, 7, 4, 5, 6, 7 };

        Mesh Finish(string name, List<Vector3> vertices, List<int> triangles, float cell)
        {
            var normals = new Vector3[vertices.Count];
            var colours = new Color[vertices.Count];
            var uvs = new Vector2[vertices.Count];

            for (int i = 0; i < normals.Length; i++)
            {
                var p = vertices[i];
                float e = cell * 0.6f;
                var n = new Vector3(
                    Field(p + new Vector3(e, 0f, 0f)) - Field(p - new Vector3(e, 0f, 0f)),
                    Field(p + new Vector3(0f, e, 0f)) - Field(p - new Vector3(0f, e, 0f)),
                    Field(p + new Vector3(0f, 0f, e)) - Field(p - new Vector3(0f, 0f, e))).normalized;
                normals[i] = n;

                // Folds and armpits: how much of the way out is still inside the clay.
                float ao = Mathf.Clamp01(Field(p + n * 0.05f) / 0.05f) * 0.6f
                         + Mathf.Clamp01(Field(p + n * 0.12f) / 0.12f) * 0.4f;

                var colour = Color.clear;
                float gloss = 0f, glow = 0f, total = 0f;
                foreach (var s in _shapes)
                {
                    if (s.Carve) continue;
                    float w = Mathf.Exp(-Mathf.Max(0f, Distance(s, p)) / (cell * 0.35f));
                    colour += s.Colour * w;
                    gloss += s.Gloss * w;
                    glow += s.Glow * w;
                    total += w;
                }

                total = Mathf.Max(total, 1e-9f);
                colour /= total;
                colour.a = 0.25f + 0.75f * ao;
                colours[i] = colour;
                uvs[i] = new Vector2(gloss / total, glow / total);
            }

            var mesh = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            if (vertices.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            mesh.normals = normals;
            mesh.colors = colours;
            mesh.uv = uvs;
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
