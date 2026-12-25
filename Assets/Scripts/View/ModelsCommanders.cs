using UnityEngine;

namespace DK
{
    /// <summary>
    /// The three commanders who are not the High Marshal, and what only the campaign puts on
    /// the floor. Each is known by the outline alone: the widest, the thinnest and the roundest.
    /// </summary>
    public static partial class Models
    {
        static Figure Breaker()
        {
            var iron = new Color(0.34f, 0.35f, 0.40f);
            var rust = new Color(0.72f, 0.34f, 0.12f);

            Sculpt Limbo(float s) => new Sculpt().Soft(0.015f)
                .Paint(iron.r, iron.g, iron.b, 1.75f).Ball(0f, 0.01f, 0f, 0.085f, 0.075f, 0.080f)
                .Paint(Skin.r, Skin.g, Skin.b, 0.3f).Limb(0f, -0.02f, 0f, 0.045f * s, -0.15f, 0.01f, 0.058f, 0.050f)
                .Paint(Leather.r, Leather.g, Leather.b, 0.35f).Limb(0.045f * s, -0.15f, 0.01f, 0.025f * s, -0.25f, 0.07f, 0.056f, 0.060f)
                .Ball(0.020f * s, -0.275f, 0.085f, 0.055f);

            Sculpt Boot() => new Sculpt().Soft(0.012f)
                .Paint(0.24f, 0.18f, 0.15f, 0.2f).Limb(0f, 0f, 0f, 0f, -0.13f, 0.005f, 0.078f, 0.066f)
                .Paint(iron.r, iron.g, iron.b, 1.7f).Limb(0f, -0.13f, 0f, 0f, -0.225f, 0f, 0.066f, 0.062f).Ball(0f, -0.248f, 0.035f, 0.066f, 0.040f, 0.095f);

            var body = new Sculpt().Soft(0.03f)
                .Paint(iron.r, iron.g, iron.b, 1.75f).Limb(0f, 0.06f, 0f, 0f, 0.24f, -0.01f, 0.150f, 0.175f)
                .Soft(0.010f).Paint(rust.r, rust.g, rust.b, 0.3f).Box(0f, 0.03f, 0.045f, 0.115f, 0.190f, 0.110f, 0.040f)
                .Paint(Leather.r, Leather.g, Leather.b, 0.35f).Box(0f, 0.02f, 0f, 0.165f, 0.026f, 0.150f, 0.018f)
                .Limb(-0.13f, 0.30f, 0.07f, 0.10f, 0.04f, 0.155f, 0.022f, 0.022f)
                .Paint(0.90f, 0.68f, 0.26f, 1.8f).Box(0f, 0.02f, 0.158f, 0.036f, 0.032f, 0.012f, 0.008f);
            // Powder kegs across the back, because the rock does not always give in to a pick.
            foreach (float s in new[] { -1f, 1f })
                body.Soft(0.004f).Paint(0.44f, 0.24f, 0.11f, 0.35f).Limb(0.085f * s, 0.10f, -0.19f, 0.085f * s, 0.27f, -0.19f, 0.070f, 0.070f)
                    .Paint(iron.r, iron.g, iron.b, 1.7f).Box(0.085f * s, 0.13f, -0.19f, 0.074f, 0.012f, 0.074f, 0.010f).Box(0.085f * s, 0.24f, -0.19f, 0.074f, 0.012f, 0.074f, 0.010f)
                    .Paint(1f, 0.55f, 0.12f, 0.6f, 2.4f).Ball(0.085f * s, 0.355f, -0.19f, 0.014f);

            return new Figure
            {
                Height = 1.10f,
                Scale = 1.26f,
                Body = P("BreakerBody", 0.021f, 0f, 0.29f, 0f, body),
                Head = P("BreakerHead", 0.017f, 0f, 0.60f, 0.03f, new Sculpt().Soft(0.012f)
                    .Paint(Skin.r, Skin.g, Skin.b).Ball(0f, 0.055f, 0.02f, 0.080f, 0.075f, 0.080f).Ball(0f, 0.050f, 0.105f, 0.022f, 0.022f, 0.020f)
                    .Soft(0.025f).Paint(rust.r, rust.g * 0.8f, rust.b * 0.6f, 0.2f).Ball(0f, 0.005f, 0.065f, 0.080f, 0.055f, 0.050f)
                    .Limbs(0.030f, -0.01f, 0.085f, 0.040f, -0.115f, 0.110f, 0.036f, 0.014f)
                    .Soft(0.008f).Paint(iron.r, iron.g, iron.b, 1.8f).Ball(0f, 0.110f, 0f, 0.105f, 0.075f, 0.110f).Box(0f, 0.095f, 0f, 0.118f, 0.014f, 0.122f, 0.012f)
                    // The lamp he works by.
                    .Paint(0.90f, 0.68f, 0.26f, 1.8f).Ball(0f, 0.130f, 0.105f, 0.036f, 0.036f, 0.024f)
                    .Paint(1f, 0.80f, 0.36f, 0.9f, 4f).Ball(0f, 0.130f, 0.124f, 0.025f, 0.025f, 0.014f)
                    .Paint(0.05f, 0.04f, 0.04f, 0.6f).Balls(0.032f, 0.066f, 0.092f, 0.010f, 0.010f, 0.009f)),
                ArmL = P("BreakerArmL", 0.018f, -0.205f, 0.55f, 0f, Limbo(-1f)),
                ArmR = P("BreakerArmR", 0.018f, 0.205f, 0.55f, 0f, Limbo(1f).Soft(0.004f)
                    .Paint(0.46f, 0.27f, 0.13f, 0.3f).Limb(0.020f, -0.275f, -0.14f, 0.020f, -0.275f, 0.46f, 0.022f, 0.022f)
                    .Paint(0.58f, 0.60f, 0.66f, 1.9f).Box(0.020f, -0.275f, 0.45f, 0.034f, 0.062f, 0.042f, 0.010f)
                    .Limb(0.020f, -0.235f, 0.45f, 0.020f, -0.040f, 0.37f, 0.036f, 0.006f).Limb(0.020f, -0.315f, 0.45f, 0.020f, -0.510f, 0.37f, 0.036f, 0.006f)),
                LegL = P("BreakerLegL", 0.018f, -0.085f, 0.29f, 0f, Boot()),
                LegR = P("BreakerLegR", 0.018f, 0.085f, 0.29f, 0f, Boot()),
            };
        }

        static Figure Huntress()
        {
            var cloak = new Color(0.72f, 0.78f, 0.84f);
            var dark = new Color(0.16f, 0.20f, 0.28f);
            var pale = new Color(0.90f, 0.80f, 0.76f);

            var bow = Arm(-1f, dark, pale, 0.030f).Soft(0.004f).Paint(0.82f, 0.86f, 0.92f, 1.6f);
            foreach (float s in new[] { -1f, 1f })
                bow.Limb(-0.012f, -0.218f, 0.125f, -0.012f, -0.218f + 0.14f * s, 0.125f, 0.013f, 0.011f)
                   .Limb(-0.012f, -0.218f + 0.14f * s, 0.125f, -0.012f, -0.218f + 0.31f * s, 0.030f, 0.011f, 0.006f)
                   .Limb(-0.012f, -0.218f + 0.31f * s, 0.030f, -0.012f, -0.218f + 0.36f * s, 0.060f, 0.007f, 0.004f);
            bow.Paint(0.60f, 0.90f, 1f, 0.3f, 1.2f).Limb(-0.012f, -0.525f, 0.034f, -0.012f, 0.089f, 0.034f, 0.0045f, 0.0045f);

            return new Figure
            {
                Height = 1.12f,
                Scale = 1.22f,
                Body = P("HuntressBody", 0.018f, 0f, 0.38f, 0f, new Sculpt().Soft(0.03f)
                    .Paint(dark.r, dark.g, dark.b, 0.3f).Limb(0f, -0.01f, 0f, 0f, 0.20f, 0f, 0.078f, 0.090f).Limb(0f, -0.01f, 0f, 0f, -0.10f, 0f, 0.088f, 0.105f)
                    // The cloak hangs behind and opens in front.
                    .Paint(cloak.r, cloak.g, cloak.b, 0.25f).Limb(-0.07f, 0.23f, -0.05f, -0.13f, -0.27f, -0.11f, 0.050f, 0.040f).Limb(0.07f, 0.23f, -0.05f, 0.13f, -0.27f, -0.11f, 0.050f, 0.040f)
                    .Limb(0f, 0.24f, -0.07f, 0f, -0.29f, -0.17f, 0.065f, 0.060f)
                    .Soft(0.010f).Limb(-0.10f, 0.245f, 0f, 0.10f, 0.245f, 0f, 0.050f, 0.050f)
                    .Soft(0.004f).Paint(0.60f, 0.90f, 1f, 0.9f, 1.8f).Ball(0f, 0.225f, 0.075f, 0.018f)
                    .Paint(0.80f, 0.84f, 0.90f, 1.8f).Box(0f, 0.015f, 0f, 0.092f, 0.014f, 0.090f, 0.010f)),
                Head = P("HuntressHead", 0.0155f, 0f, 0.65f, 0.005f, new Sculpt().Soft(0.012f)
                    .Paint(pale.r, pale.g, pale.b).Ball(0f, 0.068f, 0.022f, 0.064f, 0.078f, 0.068f).Ball(0f, 0.058f, 0.088f, 0.011f, 0.015f, 0.013f)
                    .Soft(0.025f).Paint(cloak.r, cloak.g, cloak.b, 0.25f).Ball(0f, 0.090f, -0.030f, 0.090f, 0.098f, 0.088f).Limb(0f, 0.15f, -0.04f, 0f, 0.17f, -0.15f, 0.050f, 0.008f)
                    .Soft(0.010f).Paint(0.95f, 0.95f, 0.98f, 0.5f).Limbs(0.052f, 0.09f, 0.055f, 0.062f, -0.09f, 0.075f, 0.022f, 0.010f)
                    // Antlers, silvered.
                    .Soft(0.004f).Paint(0.86f, 0.90f, 0.96f, 1.6f).Limbs(0.045f, 0.165f, 0f, 0.105f, 0.275f, -0.02f, 0.014f, 0.010f)
                    .Limbs(0.105f, 0.275f, -0.02f, 0.085f, 0.375f, -0.01f, 0.010f, 0.003f).Limbs(0.085f, 0.235f, -0.01f, 0.150f, 0.285f, 0.03f, 0.009f, 0.003f)
                    .Paint(0.50f, 0.90f, 1f, 0.9f, 3f).Balls(0.025f, 0.075f, 0.082f, 0.009f, 0.009f, 0.008f)),
                ArmL = P("HuntressArmL", 0.0135f, -0.105f, 0.61f, 0f, bow),
                ArmR = P("HuntressArmR", 0.015f, 0.105f, 0.61f, 0f, Arm(1f, dark, pale, 0.030f)),
                LegL = P("HuntressLegL", 0.016f, -0.050f, 0.34f, 0f, Leg(dark, new Color(0.55f, 0.60f, 0.68f), 0.34f, 0.040f)),
                LegR = P("HuntressLegR", 0.016f, 0.050f, 0.34f, 0f, Leg(dark, new Color(0.55f, 0.60f, 0.68f), 0.34f, 0.040f)),
            };
        }

        static Figure Paymaster()
        {
            var plum = new Color(0.46f, 0.10f, 0.30f);
            var gold = new Color(0.95f, 0.72f, 0.24f);
            var white = new Color(0.90f, 0.88f, 0.84f);

            var body = new Sculpt().Soft(0.03f)
                .Paint(plum.r, plum.g, plum.b, 0.35f).Ball(0f, 0.07f, 0.015f, 0.175f, 0.170f, 0.165f).Limb(0f, 0.16f, 0f, 0f, 0.25f, 0f, 0.130f, 0.110f)
                .Box(0f, -0.085f, 0f, 0.140f, 0.055f, 0.125f, 0.040f)
                .Soft(0.008f).Paint(white.r, white.g, white.b, 0.2f).Limb(-0.055f, 0.275f, 0.03f, 0.055f, 0.275f, 0.03f, 0.048f, 0.048f).Box(0f, 0.18f, 0.125f, 0.034f, 0.075f, 0.030f, 0.014f)
                .Soft(0.004f).Paint(gold.r, gold.g, gold.b, 1.85f).Box(0f, -0.030f, 0.005f, 0.168f, 0.016f, 0.158f, 0.012f);
            for (int i = 0; i < 4; i++) body.Ball(0f, 0.115f - i * 0.045f, 0.182f - 0.003f * i * i, 0.013f, 0.013f, 0.010f);
            // A chain of office, link by link.
            for (int i = 0; i <= 8; i++)
            {
                float a = (i / 8f - 0.5f) * 2f;
                body.Ball(0.115f * a, 0.115f + 0.115f * a * a, 0.150f - 0.045f * a * a, 0.017f, 0.017f, 0.012f);
            }

            return new Figure
            {
                Height = 1.06f,
                Scale = 1.24f,
                Body = P("PaymasterBody", 0.020f, 0f, 0.30f, 0f, body),
                Head = P("PaymasterHead", 0.0165f, 0f, 0.59f, 0.01f, new Sculpt().Soft(0.014f)
                    .Paint(0.88f, 0.62f, 0.50f).Ball(0f, 0.065f, 0.02f, 0.082f, 0.080f, 0.078f).Ball(0f, 0.015f, 0.035f, 0.072f, 0.040f, 0.060f).Ball(0f, 0.058f, 0.098f, 0.020f, 0.018f, 0.018f)
                    .Soft(0.004f).Paint(0.30f, 0.20f, 0.14f, 0.2f).Limbs(0.006f, 0.032f, 0.100f, 0.062f, 0.050f, 0.085f, 0.011f, 0.004f)
                    .Paint(0.05f, 0.04f, 0.04f, 0.6f).Balls(0.030f, 0.080f, 0.088f, 0.009f, 0.010f, 0.008f)
                    // A flat hat and a feather that cost more than a knight.
                    .Soft(0.012f).Paint(plum.r * 0.7f, plum.g * 0.7f, plum.b * 0.7f, 0.3f).Ball(0f, 0.125f, 0f, 0.150f, 0.026f, 0.140f).Ball(0f, 0.155f, -0.005f, 0.095f, 0.050f, 0.090f)
                    .Soft(0.004f).Paint(gold.r, gold.g, gold.b, 1.85f).Ball(0.075f, 0.150f, 0.055f, 0.022f)
                    .Paint(white.r, white.g, white.b, 0.2f).Limb(0.080f, 0.155f, 0.045f, 0.125f, 0.265f, -0.06f, 0.012f, 0.026f).Limb(0.125f, 0.265f, -0.06f, 0.110f, 0.240f, -0.17f, 0.026f, 0.006f)),
                // The purse, open, and always held out.
                ArmL = P("PaymasterArmL", 0.016f, -0.160f, 0.53f, 0f, Arm(-1f, plum, white, 0.042f).Soft(0.012f)
                    .Paint(0.52f, 0.34f, 0.18f, 0.3f).Ball(-0.012f, -0.285f, 0.095f, 0.078f, 0.075f, 0.078f).Limb(-0.012f, -0.235f, 0.095f, -0.012f, -0.205f, 0.095f, 0.046f, 0.062f)
                    .Soft(0.003f).Paint(gold.r, gold.g, gold.b, 1.9f, 0.3f).Ball(-0.012f, -0.192f, 0.095f, 0.052f, 0.020f, 0.052f).Ball(0.015f, -0.175f, 0.110f, 0.022f, 0.010f, 0.022f).Ball(-0.035f, -0.172f, 0.090f, 0.022f, 0.010f, 0.022f)),
                ArmR = P("PaymasterArmR", 0.016f, 0.160f, 0.53f, 0f, Arm(1f, plum, white, 0.042f).Soft(0.004f)
                    .Paint(0.20f, 0.11f, 0.08f, 0.6f).Limb(0.012f, -0.225f, -0.10f, 0.012f, -0.225f, 0.40f, 0.015f, 0.018f)
                    .Paint(gold.r, gold.g, gold.b, 1.9f).Ball(0.012f, -0.225f, 0.42f, 0.042f).Limb(0.012f, -0.225f, 0.45f, 0.012f, -0.225f, 0.50f, 0.018f, 0.004f)),
                LegL = P("PaymasterLegL", 0.016f, -0.070f, 0.24f, 0f, Leg(white, new Color(0.14f, 0.09f, 0.08f), 0.24f, 0.052f)),
                LegR = P("PaymasterLegR", 0.016f, 0.070f, 0.24f, 0f, Leg(white, new Color(0.14f, 0.09f, 0.08f), 0.24f, 0.052f)),
            };
        }

        /// <summary>A stone with a sign in it, for everything a keeper has learned on the way. One colour each.</summary>
        public static Mesh Rune(int number) => Prop("Rune" + number, 0.018f, c =>
        {
            var glow = Color.HSVToRGB(number / 8f, 0.75f, 1f);
            c.Soft(0.010f).Paint(0.24f, 0.21f, 0.22f, 0.4f).Box(0f, 0.17f, 0f, 0.070f, 0.18f, 0.042f, 0.022f, -4f, 0f, number % 2 == 0 ? 3f : -4f).Box(0f, 0.02f, 0f, 0.095f, 0.028f, 0.066f, 0.014f)
                .Soft(0.002f).Paint(glow.r, glow.g, glow.b, 0.5f, 3.2f).Limb(0f, 0.08f, 0.048f, 0f, 0.28f, 0.038f, 0.011f, 0.011f);
            // Each stroke is on one side or the other, so no two signs are the same.
            for (int i = 0; i < 3; i++)
            {
                float side = (number >> i & 1) == 0 ? -1f : 1f, y = 0.13f + i * 0.055f;
                c.Limb(0f, y, 0.045f, 0.040f * side, y + 0.030f, 0.042f, 0.010f, 0.008f);
            }

            return c;
        });
    }
}
