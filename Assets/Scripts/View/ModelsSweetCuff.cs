using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// The cuff of the candy hand: a sour rainbow strip wound once round the wrist, its end lying over
    /// its beginning. Not clay like the rest: grains of sugar this small would need far too fine a cell.
    /// </summary>
    public static partial class Models
    {
        public static Mesh SweetHandCuff
        {
            get
            {
                if (!Props.TryGetValue("SweetHandCuff", out var mesh)) Props["SweetHandCuff"] = mesh = SourStrip();
                return mesh;
            }
        }

        static Mesh SourStrip()
        {
            const float Front = -0.205f, Width = 0.205f, Thick = 0.016f, Inner = 0.100f, Turns = 1.12f;
            const int Along = 80, Across = 15, Grains = 2600;

            // From the fingers back: raspberry, orange, lemon, apple, blackcurrant.
            Color[] stripes =
            {
                new Color(0.95f, 0.16f, 0.30f), new Color(0.98f, 0.30f, 0.30f), new Color(1f, 0.55f, 0.12f), new Color(1f, 0.86f, 0.16f),
                new Color(0.20f, 0.72f, 0.36f), new Color(0.42f, 0.20f, 0.50f), new Color(0.36f, 0.14f, 0.42f),
            };

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var colours = new List<Color>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var dice = new System.Random(7);
            float Roll(float low, float high) => low + (high - low) * (float)dice.NextDouble();

            Color Stripe(float v)
            {
                float at = Mathf.Clamp01(v) * (stripes.Length - 1);
                int i = Mathf.Min((int)at, stripes.Length - 2);
                return Color.Lerp(stripes[i], stripes[i + 1], Mathf.SmoothStep(0f, 1f, at - i)).linear;
            }

            Vector3 Out(float u)
            {
                float a = (u * Turns + 0.17f) * Mathf.PI * 2f;
                return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            }

            Vector3 Tangent(float u) => Vector3.Cross(Vector3.forward, Out(u));

            // The second time round it lies on top of itself.
            Vector3 At(float u, float v, float up)
            {
                float over = Thick * 1.1f * Mathf.SmoothStep(0f, 1f, (u * Turns - 0.90f) / 0.10f);
                return Out(u) * (Inner + over + up) + new Vector3(0f, 0.014f, Front - v * Width);
            }

            void Add(Vector3 at, Vector3 normal, Color colour, float gloss)
            {
                vertices.Add(at);
                normals.Add(normal);
                colours.Add(new Color(colour.r, colour.g, colour.b, 1f));
                uvs.Add(new Vector2(gloss, 0.10f));
            }

            void Triangle(int a, int b, int c, Vector3 outward)
            {
                bool right = Vector3.Dot(Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]), outward) > 0f;
                triangles.Add(a);
                triangles.Add(right ? b : c);
                triangles.Add(right ? c : b);
            }

            void Sheet(int columns, int rows, Func<float, float, Vector3> place, Func<float, Vector3> normal, Func<float, float> stripe)
            {
                int first = vertices.Count;
                for (int x = 0; x <= columns; x++)
                    for (int y = 0; y <= rows; y++)
                    {
                        float u = x / (float)columns, v = y / (float)rows;
                        Add(place(u, v), normal(u), Color.Lerp(Stripe(stripe(v)), Color.white, Roll(0f, 0.22f)), 0.5f);
                    }

                for (int x = 0; x < columns; x++)
                    for (int y = 0; y < rows; y++)
                    {
                        int o = first + x * (rows + 1) + y;
                        var outward = normal((x + 0.5f) / columns);
                        Triangle(o, o + 1, o + rows + 1, outward);
                        Triangle(o + 1, o + rows + 2, o + rows + 1, outward);
                    }
            }

            Sheet(Along, Across, (u, v) => At(u, v, Thick), Out, v => v);
            Sheet(Along, Across, (u, v) => At(u, v, 0f), u => -Out(u), v => v);
            Sheet(Along, 1, (u, v) => At(u, 0f, v * Thick), _ => Vector3.forward, _ => 0f);
            Sheet(Along, 1, (u, v) => At(u, 1f, v * Thick), _ => Vector3.back, _ => 1f);
            Sheet(1, Across, (u, v) => At(0f, v, u * Thick), _ => -Tangent(0f), v => v);
            Sheet(1, Across, (u, v) => At(1f, v, u * Thick), _ => Tangent(1f), v => v);

            for (int i = 0; i < Grains; i++)
            {
                // One in six sits on a cut edge, where the outline shows it.
                bool edge = i % 6 == 0;
                float u = Roll(0f, 1f), v = edge ? i % 12 / 6 : Roll(0.01f, 0.99f);
                var at = At(u, v, edge ? Roll(0.2f, 1f) * Thick : Thick);
                var turn = Quaternion.Euler(Roll(0f, 360f), Roll(0f, 360f), Roll(0f, 360f));
                float size = Roll(0.0022f, 0.0048f);
                var colour = Color.Lerp(Stripe(v), Color.white, Roll(0.20f, 0.90f));

                // Four corners of a cube that make a tetrahedron, the fewest faces a crystal can have.
                var corners = new[]
                {
                    turn * new Vector3(size, size, size), turn * new Vector3(size, -size, -size),
                    turn * new Vector3(-size, size, -size), turn * new Vector3(-size, -size, size),
                };
                for (int face = 0; face < 4; face++)
                {
                    var normal = -corners[face].normalized;
                    int o = vertices.Count;
                    for (int c = 1; c < 4; c++) Add(at + corners[(face + c) % 4], normal, colour, 0.95f);
                    Triangle(o, o + 1, o + 2, normal);
                }
            }

            var mesh = new Mesh { name = "SweetHandCuff", hideFlags = HideFlags.DontUnloadUnusedAsset };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colours);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
