using UnityEngine;

namespace DK
{
    /// <summary>
    /// The map of the world, drawn by hand as it were: hills in contour lines, water in blue
    /// wash, a burnt edge, and the ways between the lands in ink. The way already gone is red.
    /// </summary>
    public static class Parchment
    {
        public const int Width = 820, Height = 320;

        static readonly Color Paper = new Color(0.80f, 0.68f, 0.48f), Stain = new Color(0.62f, 0.46f, 0.28f);
        static readonly Color Ink = new Color(0.24f, 0.14f, 0.08f), Wash = new Color(0.42f, 0.54f, 0.54f), Trodden = new Color(0.62f, 0.08f, 0.04f);

        static Color32[] _blank;

        /// <summary>Where a land lies, in pixels of the map from its bottom left.</summary>
        public static Vector2 PlaceOf(LandId land)
        {
            int step = Lands.StepOf(land), side = (int)land % 2;
            float x = 62f + step * 116f;
            if (step == 0 || step == Lands.Steps - 1) return new Vector2(x, 166f);

            // Off the ruler, but the same every time.
            float drift = (DetailTextures.Hash((int)land, 3, 51) - 0.5f) * 34f;
            return new Vector2(x + drift * 0.6f, (side == 0 ? 238f : 92f) + drift);
        }

        public static Texture2D Draw(Campaign campaign)
        {
            var pixels = (Color32[])Blank().Clone();
            for (int step = 0; step + 1 < Lands.Steps; step++)
                foreach (var from in Lands.OnStep(step))
                    foreach (var to in Lands.OnStep(step + 1))
                        Way(pixels, PlaceOf(from), PlaceOf(to), campaign.HasWon(from) && campaign.HasWon(to));

            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false);
            return texture;
        }

        static void Way(Color32[] pixels, Vector2 a, Vector2 b, bool trodden)
        {
            var along = b - a;
            float length = along.magnitude;
            var side = new Vector2(-along.y, along.x) / length;
            for (float t = 22f; t < length - 22f; t += 0.5f)
            {
                if (!trodden && t % 9f > 5f) continue;

                var at = a + along * (t / length) + side * (Mathf.Sin(t / length * Mathf.PI) * 9f);
                float r = trodden ? 2.1f : 1.2f;
                for (int y = Mathf.FloorToInt(at.y - r); y <= at.y + r; y++)
                for (int x = Mathf.FloorToInt(at.x - r); x <= at.x + r; x++)
                {
                    if (x < 0 || y < 0 || x >= Width || y >= Height || (new Vector2(x, y) - at).sqrMagnitude > r * r) continue;
                    int i = y * Width + x;
                    pixels[i] = Color.Lerp(pixels[i], trodden ? Trodden : Ink, 0.55f);
                }
            }
        }

        static Color32[] Blank()
        {
            if (_blank != null) return _blank;

            var height = new float[Width * Height];
            var hill = PlaceOf(LandId.MarshalsHill);
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                float rise = Mathf.Exp(-(new Vector2(x, y) - hill).sqrMagnitude / 5200f) * 0.30f;
                height[y * Width + x] = DetailTextures.Fbm(x / (float)Width, y / (float)Width, 9, 3, 61) + rise;
            }

            _blank = new Color32[Width * Height];
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                int i = y * Width + x;
                float h = height[i], fibre = DetailTextures.Hash(x, y, 62);
                var c = Color.Lerp(Stain, Paper, Mathf.Clamp01(DetailTextures.Fbm(x / (float)Width, y / (float)Width, 14, 4, 63) * 1.6f - 0.1f)) * (0.94f + 0.10f * fibre);

                const float Shore = 0.36f;
                float right = height[y * Width + Mathf.Min(x + 1, Width - 1)], up = height[Mathf.Min(y + 1, Height - 1) * Width + x];
                if (h < Shore) c = Color.Lerp(c, Wash, y % 5 == 0 ? 0.62f : 0.42f);
                if (h < Shore != right < Shore || h < Shore != up < Shore) c = Color.Lerp(c, Ink, 0.65f);
                else if (h > 0.5f && ((int)(h * 26f) != (int)(right * 26f) || (int)(h * 26f) != (int)(up * 26f))) c = Color.Lerp(c, Ink, 0.24f);

                // Burnt at the rim, and torn.
                float rim = Mathf.Min(Mathf.Min(x, Width - 1 - x), Mathf.Min(y, Height - 1 - y)) - 7f * DetailTextures.Fbm(x / (float)Width, y / (float)Width, 48, 2, 64);
                c = Color.Lerp(new Color(0.12f, 0.06f, 0.03f), c, Mathf.Clamp01(rim / 20f + 0.12f));
                c.a = Mathf.Clamp01(rim);
                _blank[i] = c;
            }

            return _blank;
        }
    }
}
