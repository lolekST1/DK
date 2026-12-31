using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>What comes home from an outing to be looked at, in stone and brass and out of the pantry.</summary>
    public static partial class Models
    {
        public static Mesh Of(Ornament ornament)
        {
            switch (ornament)
            {
                case Ornament.Bell: return Sweet ? SweetBell : Bell;
                case Ornament.Statue: return Sweet ? SweetStatue : Statue;
                case Ornament.Lantern: return Sweet ? SweetLantern : Lantern;
                case Ornament.Fountain: return Sweet ? SweetFountain : Fountain;
                default: return Sweet ? SweetPennant : Pennant;
            }
        }

        // ---------------------------------------------------------------- as they were

        /// <summary>From a farm, so it is more of a scarecrow's idea of a standard: blue, and patched.</summary>
        static Mesh Pennant => Prop("Pennant", 0.02f, c => c.Soft(0.008f)
            .Paint(0.36f, 0.30f, 0.24f, 0.3f).Ball(0f, 0.02f, 0f, 0.13f, 0.055f, 0.13f)
            .Paint(0.42f, 0.27f, 0.13f, 0.3f).Limb(0f, 0.03f, 0f, 0f, 0.98f, 0f, 0.022f, 0.017f)
            .Paint(0.12f, 0.26f, 0.58f, 0.3f).Box(0.14f, 0.80f, 0f, 0.130f, 0.125f, 0.014f, 0.008f).Limb(0.26f, 0.86f, 0f, 0.42f, 0.89f, 0f, 0.055f, 0.012f).Limb(0.26f, 0.74f, 0f, 0.42f, 0.71f, 0f, 0.055f, 0.012f)
            .Soft(0.004f).Paint(0.92f, 0.76f, 0.30f, 1.2f, 0.1f).Ball(0.13f, 0.80f, -0.018f, 0.055f, 0.055f, 0.012f).Ball(0.13f, 0.80f, 0.018f, 0.055f, 0.055f, 0.012f)
            .Ball(0f, 1.0f, 0f, 0.032f));

        static Mesh Bell => Prop("Bell", 0.02f, c => c.Soft(0.008f)
            .Paint(0.34f, 0.20f, 0.10f, 0.3f).Limbs(0.27f, 0f, 0f, 0.25f, 0.76f, 0f, 0.034f, 0.030f).Limbs(0.27f, 0.03f, -0.14f, 0.27f, 0.03f, 0.14f, 0.030f, 0.030f).Box(0f, 0.79f, 0f, 0.31f, 0.035f, 0.040f, 0.012f)
            .Soft(0.03f).Paint(0.80f, 0.55f, 0.20f, 1.8f, 0.05f).Ball(0f, 0.60f, 0f, 0.105f, 0.105f, 0.105f).Limb(0f, 0.58f, 0f, 0f, 0.42f, 0f, 0.110f, 0.150f)
            .Soft(0.006f).Limb(0f, 0.68f, 0f, 0f, 0.77f, 0f, 0.026f, 0.026f).Ball(0f, 0.32f, 0f, 0.185f, 0.036f, 0.185f)
            .Paint(0.24f, 0.22f, 0.24f, 1.6f).Ball(0f, 0.25f, 0f, 0.048f));

        /// <summary>One of theirs, sword down, on a plinth he never expected to stand on here.</summary>
        static Mesh Statue => Prop("Statue", 0.02f, c => c.Soft(0.010f)
            .Paint(0.36f, 0.35f, 0.38f, 0.4f).Box(0f, 0.06f, 0f, 0.21f, 0.06f, 0.21f, 0.015f).Box(0f, 0.17f, 0f, 0.16f, 0.06f, 0.16f, 0.012f)
            .Soft(0.02f).Paint(0.66f, 0.66f, 0.70f, 0.7f).Limbs(0.055f, 0.24f, 0f, 0.05f, 0.48f, 0f, 0.048f, 0.052f).Limb(0f, 0.50f, 0f, 0f, 0.70f, 0f, 0.090f, 0.110f)
            .Ball(0f, 0.87f, 0f, 0.075f, 0.088f, 0.078f).Limbs(0.125f, 0.72f, 0f, 0.04f, 0.54f, 0.12f, 0.042f, 0.034f)
            .Soft(0.006f).Box(0f, 0.38f, 0.14f, 0.022f, 0.150f, 0.014f, 0.006f).Box(0f, 0.55f, 0.14f, 0.075f, 0.016f, 0.018f, 0.006f).Limb(0f, 0.56f, 0.14f, 0f, 0.63f, 0.14f, 0.017f, 0.017f)
            .Paint(0.20f, 0.20f, 0.24f, 0.3f).Box(0f, 0.875f, 0.072f, 0.048f, 0.011f, 0.012f, 0.004f)
            .Paint(0.30f, 0.44f, 0.20f, 0.2f).Ball(0.13f, 0.235f, 0.08f, 0.055f, 0.020f, 0.055f).Ball(-0.09f, 0.79f, -0.05f, 0.045f, 0.028f, 0.045f));

        static Mesh Lantern => Prop("Lantern", 0.018f, c => c.Soft(0.006f)
            .Paint(0.20f, 0.20f, 0.24f, 1.5f).Box(0f, 0.03f, 0f, 0.12f, 0.03f, 0.12f, 0.012f).Limb(0f, 0.04f, 0f, 0f, 0.62f, 0f, 0.030f, 0.022f)
            .Box(0f, 0.64f, 0f, 0.100f, 0.020f, 0.100f, 0.008f).Limbs(0.075f, 0.65f, 0.075f, 0.075f, 0.88f, 0.075f, 0.014f, 0.014f).Limbs(0.075f, 0.65f, -0.075f, 0.075f, 0.88f, -0.075f, 0.014f, 0.014f)
            .Box(0f, 0.895f, 0f, 0.115f, 0.020f, 0.115f, 0.010f).Limb(0f, 0.90f, 0f, 0f, 0.985f, 0f, 0.085f, 0.018f)
            .Paint(1f, 0.70f, 0.26f, 0.6f, 5f).Ball(0f, 0.765f, 0f, 0.052f, 0.085f, 0.052f));

        static Mesh Fountain => Prop("Fountain", 0.021f, c =>
        {
            c.Soft(0.008f).Paint(0.50f, 0.49f, 0.52f, 0.5f);
            for (int i = 0; i < 8; i++)
            {
                var d = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 0.335f;
                c.Box(d.x, 0.085f, d.z, 0.145f, 0.085f, 0.040f, 0.012f, 0f, i * 45f);
            }

            return c.Limb(0f, 0f, 0f, 0f, 0.42f, 0f, 0.060f, 0.050f).Soft(0.02f).Ball(0f, 0.44f, 0f, 0.175f, 0.050f, 0.175f)
                .Soft(0.004f).Paint(0.16f, 0.46f, 0.72f, 1.6f, 0.5f).Ball(0f, 0.085f, 0f, 0.300f, 0.045f, 0.300f).Ball(0f, 0.475f, 0f, 0.140f, 0.026f, 0.140f)
                .Paint(0.55f, 0.85f, 1f, 1.6f, 1f).Limb(0f, 0.48f, 0f, 0f, 0.66f, 0f, 0.026f, 0.016f).Limbs(0f, 0.66f, 0f, 0.11f, 0.52f, 0f, 0.014f, 0.022f).Limb(0f, 0.66f, 0f, 0f, 0.52f, -0.11f, 0.014f, 0.022f)
                .Limbs(0.17f, 0.45f, 0f, 0.21f, 0.12f, 0f, 0.016f, 0.026f).Limb(0f, 0.45f, -0.17f, 0f, 0.12f, -0.21f, 0.016f, 0.026f);
        });

        // ---------------------------------------------------------------- out of the pantry

        /// <summary>A stick of rock with a flag of sour tape on it.</summary>
        static Mesh SweetPennant => Prop("SweetPennant", 0.02f, c =>
        {
            c.Soft(0.004f).Ice(0.62f, 0.36f, 0.20f, 0.4f).Ball(0f, 0.03f, 0f, 0.14f, 0.06f, 0.14f);
            for (int i = 0; i < 8; i++)
                c.Ice(1f, i % 2 == 0 ? 0.30f : 0.97f, i % 2 == 0 ? 0.46f : 0.94f, 0.8f).Limb(0f, 0.08f + i * 0.115f, 0f, 0f, 0.17f + i * 0.115f, 0f, 0.030f, 0.030f);
            var flavours = new[] { new Color(1f, 0.42f, 0.55f), new Color(1f, 0.85f, 0.35f), new Color(0.50f, 0.88f, 0.58f), new Color(0.48f, 0.72f, 1f) };
            for (int i = 0; i < flavours.Length; i++)
                c.Ice(flavours[i].r, flavours[i].g, flavours[i].b, 0.6f).Box(0.20f, 0.90f - i * 0.062f, 0f, 0.180f, 0.032f, 0.018f, 0.006f);
            c.Ice(1f, 0.86f, 0.36f, 0.9f).Ball(0f, 1.04f, 0f, 0.055f);
        }, true);

        /// <summary>A jelly in a mould's shape, hung between two wafer rolls, with a cherry to ring it.</summary>
        static Mesh SweetBell => Prop("SweetBell", 0.02f, c => c.Soft(0.006f)
            .Ice(0.93f, 0.70f, 0.40f, 0.3f).Limbs(0.27f, 0f, 0f, 0.27f, 0.78f, 0f, 0.045f, 0.045f).Ice(0.52f, 0.29f, 0.16f, 0.7f).Limb(-0.32f, 0.81f, 0f, 0.32f, 0.81f, 0f, 0.045f, 0.045f)
            .Soft(0.03f).Ice(1f, 0.56f, 0.72f, 0.95f, 0.08f).Ball(0f, 0.60f, 0f, 0.115f, 0.115f, 0.115f).Limb(0f, 0.58f, 0f, 0f, 0.42f, 0f, 0.120f, 0.160f)
            .Soft(0.006f).Ice(1f, 0.97f, 0.92f, 0.6f).Ball(0f, 0.33f, 0f, 0.200f, 0.044f, 0.200f).Limb(0f, 0.70f, 0f, 0f, 0.79f, 0f, 0.026f, 0.026f)
            .Ice(0.90f, 0.10f, 0.20f, 0.95f).Ball(0f, 0.25f, 0f, 0.058f), true);

        /// <summary>A gingerbread man on a cupcake.</summary>
        static Mesh SweetStatue => Prop("SweetStatue", 0.02f, c => c.Soft(0.01f)
            .Ice(0.55f, 0.80f, 0.95f, 0.4f).Limb(0f, 0.05f, 0f, 0f, 0.12f, 0f, 0.15f, 0.19f).Soft(0.03f).Ice(1f, 0.93f, 0.86f, 0.7f).Ball(0f, 0.25f, 0f, 0.215f, 0.085f, 0.215f)
            .Soft(0.02f).Ice(0.72f, 0.42f, 0.20f, 0.35f).Limbs(0.075f, 0.33f, 0f, 0.055f, 0.50f, 0f, 0.060f, 0.060f).Ball(0f, 0.58f, 0f, 0.125f, 0.140f, 0.075f).Limbs(0.09f, 0.64f, 0f, 0.22f, 0.72f, 0f, 0.052f, 0.052f)
            .Ball(0f, 0.84f, 0f, 0.145f, 0.140f, 0.080f)
            .Soft(0.003f).Ice(1f, 1f, 1f, 0.7f).Balls(0.055f, 0.87f, 0.074f, 0.022f, 0.022f, 0.014f).Limb(-0.055f, 0.80f, 0.076f, 0f, 0.782f, 0.082f, 0.013f, 0.013f).Limb(0f, 0.782f, 0.082f, 0.055f, 0.80f, 0.076f, 0.013f, 0.013f)
            .Ice(0.95f, 0.25f, 0.38f, 0.9f).Ball(0f, 0.64f, 0.074f, 0.024f).Ice(0.40f, 0.80f, 0.45f, 0.9f).Ball(0f, 0.55f, 0.076f, 0.024f), true);

        /// <summary>A lollipop that glows, for sweeties who do not care for the dark.</summary>
        static Mesh SweetLantern => Prop("SweetLantern", 0.02f, c => c.Soft(0.006f)
            .Ice(0.50f, 0.30f, 0.18f, 0.6f).Ball(0f, 0.03f, 0f, 0.13f, 0.055f, 0.13f).Ice(1f, 0.98f, 0.94f, 0.7f).Limb(0f, 0.04f, 0f, 0f, 0.60f, 0f, 0.028f, 0.028f)
            .Ice(1f, 0.76f, 0.30f, 0.9f, 2.2f).Ball(0f, 0.77f, 0f, 0.180f, 0.180f, 0.110f)
            .Soft(0.003f).Ice(1f, 0.48f, 0.30f, 0.9f, 1.2f).Ball(0f, 0.77f, 0.092f, 0.095f, 0.095f, 0.030f).Ice(1f, 0.94f, 0.60f, 0.9f, 2.4f).Ball(0f, 0.77f, 0.115f, 0.045f, 0.045f, 0.022f)
            .Ice(0.48f, 0.82f, 0.95f, 0.8f).Balls(0.070f, 0.575f, 0.02f, 0.065f, 0.038f, 0.026f).Ball(0f, 0.575f, 0.03f, 0.028f), true);

        /// <summary>Chocolate all the way down.</summary>
        static Mesh SweetFountain => Prop("SweetFountain", 0.021f, c =>
        {
            c.Soft(0.006f);
            for (int i = 0; i < 12; i++)
            {
                var d = Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * 0.33f;
                c.Ice(0.94f, 0.72f, 0.42f, 0.3f).Limb(d.x, 0.02f, d.z, d.x, 0.17f, d.z, 0.085f, 0.085f);
            }

            c.Ice(1f, 0.90f, 0.80f, 0.5f).Limb(0f, 0.02f, 0f, 0f, 0.62f, 0f, 0.060f, 0.045f)
             .Soft(0.03f).Ice(0.40f, 0.20f, 0.11f, 1.3f).Ball(0f, 0.13f, 0f, 0.290f, 0.060f, 0.290f).Ball(0f, 0.38f, 0f, 0.200f, 0.050f, 0.200f).Ball(0f, 0.60f, 0f, 0.115f, 0.045f, 0.115f)
             .Limb(0f, 0.38f, 0f, 0f, 0.14f, 0f, 0.150f, 0.185f).Limb(0f, 0.60f, 0f, 0f, 0.40f, 0f, 0.070f, 0.110f)
             .Soft(0.004f).Ice(0.92f, 0.14f, 0.24f, 0.95f).Ball(0f, 0.70f, 0f, 0.062f).Ice(1f, 0.98f, 0.95f, 0.6f).Balls(0.20f, 0.18f, -0.14f, 0.040f, 0.032f, 0.040f).Ball(0.02f, 0.18f, -0.25f, 0.040f, 0.032f, 0.040f);
        }, true);
    }
}
