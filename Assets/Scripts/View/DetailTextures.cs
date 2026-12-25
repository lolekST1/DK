using UnityEngine;

namespace DK
{
    /// <summary>
    /// The one tiling stone texture every surface is drawn from, made at startup. Channels:
    /// height, distance to the nearest crack, grain, and slow large-scale variation. The slope
    /// texture is the height's gradient, for bump mapping.
    ///
    /// Computing this per pixel in the shader would look the same and cost a few dozen noise
    /// evaluations per pixel per frame.
    /// </summary>
    public static class DetailTextures
    {
        const int Size = 512;

        static Texture2D _detail, _slope;

        public static Texture2D Detail
        {
            get
            {
                if (_detail == null) Build();
                return _detail;
            }
        }

        public static Texture2D Slope
        {
            get
            {
                if (_slope == null) Build();
                return _slope;
            }
        }

        static void Build()
        {
            var height = new float[Size * Size];
            var pixels = new Color32[Size * Size];

            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = x / (float)Size, v = y / (float)Size;

                float large = Fbm(u, v, 4, 4, 11);
                float fine = Fbm(u, v, 24, 3, 37);
                // Warp the cells so the cracks wander instead of drawing a honeycomb.
                float wu = u + (large - 0.5f) * 0.10f, wv = v + (fine - 0.5f) * 0.035f;
                Cells(wu, wv, 7, out float crack, out float tone);

                float h = Mathf.Clamp01(0.42f * tone + 0.36f * large + 0.34f * fine - 0.05f);
                h *= Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(crack * 5f));

                int i = y * Size + x;
                height[i] = h;
                pixels[i] = new Color32(Byte(h), Byte(crack * 1.6f), Byte(Contrast(Fbm(u, v, 64, 2, 71))),
                                        Byte(Contrast(Fbm(u, v, 5, 3, 93))));
            }

            _detail = Make(pixels, "DK_Detail");

            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float dx = At(height, x + 1, y) - At(height, x - 1, y);
                float dy = At(height, x, y + 1) - At(height, x, y - 1);
                pixels[y * Size + x] = new Color32(Byte(0.5f + dx * 2.6f), Byte(0.5f + dy * 2.6f), 0, 255);
            }

            _slope = Make(pixels, "DK_Slope");
        }

        static float At(float[] h, int x, int y) => h[(y & (Size - 1)) * Size + (x & (Size - 1))];

        static byte Byte(float v) => (byte)(Mathf.Clamp01(v) * 255f);

        static float Contrast(float v) => Mathf.Clamp01((v - 0.5f) * 1.7f + 0.5f);

        static Texture2D Make(Color32[] pixels, string name)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4,
                hideFlags = HideFlags.DontUnloadUnusedAsset,
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        // ---------------------------------------------------------------- noise that tiles

        /// <summary>0 to 1, repeatable, and the same on every platform.</summary>
        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
            }
        }

        static float Value(float u, float v, int period, int seed)
        {
            float x = u * period, y = v * period;
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);

            int x0 = Wrap(xi, period), x1 = Wrap(xi + 1, period);
            int y0 = Wrap(yi, period), y1 = Wrap(yi + 1, period);

            float a = Hash(x0, y0, seed), b = Hash(x1, y0, seed);
            float c = Hash(x0, y1, seed), d = Hash(x1, y1, seed);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        static int Wrap(int v, int period) => ((v % period) + period) % period;

        internal static float Fbm(float u, float v, int period, int octaves, int seed)
        {
            float sum = 0f, amp = 0.5f, total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Value(u, v, period, seed + i) * amp;
                total += amp;
                period *= 2;
                amp *= 0.55f;
            }

            return sum / total;
        }

        /// <summary>Cracked slabs: distance to the nearest joint, and a shade per slab.</summary>
        static void Cells(float u, float v, int period, out float crack, out float tone)
        {
            float x = u * period, y = v * period;
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float first = 9f, second = 9f;
            tone = 0f;

            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int cx = Wrap(xi + i, period), cy = Wrap(yi + j, period);
                float dx = xi + i + 0.1f + 0.8f * Hash(cx, cy, 5) - x;
                float dy = yi + j + 0.1f + 0.8f * Hash(cx, cy, 6) - y;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                if (d < first)
                {
                    second = first;
                    first = d;
                    tone = Hash(cx, cy, 7);
                }
                else if (d < second) second = d;
            }

            crack = second - first;
        }
    }
}
