using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// The figures of the candy look, see <see cref="Lang.Sweet"/>. They share one round body with a
    /// big head and a friendly face, on the same joints as the ordinary ones, so nothing that moves
    /// them knows the difference. What tells them apart is colour, size and what they wear.
    /// </summary>
    public static partial class Models
    {
        /// <summary>What one of them has that the others have not. Everything may be left out.</summary>
        class Icing
        {
            public Color Skin, Belly = new Color(1f, 0.96f, 0.90f);
            public Color Limbs;
            public float Scale = 1.2f, Fat = 1f, Gloss = 0.55f;

            /// <summary>Added to the body, the head and the right hand, each in its own place.</summary>
            public Action<Sculpt> Body, Head, Hand;
        }

        static Color Tone(float r, float g, float b) => new Color(r, g, b);

        static Sculpt Of(Color c, float gloss = 0.55f) => new Sculpt().Soft(0.03f).Ice(c.r, c.g, c.b, gloss);

        static void Face(Sculpt clay, float z = 0f)
        {
            clay.Soft(0.004f).Ice(1f, 1f, 1f, 0.9f).Balls(0.050f, 0.112f, 0.103f + z, 0.036f, 0.044f, 0.026f)
                .Ice(0.20f, 0.10f, 0.14f, 0.95f).Balls(0.046f, 0.108f, 0.126f + z, 0.025f, 0.032f, 0.020f)
                .Ice(1f, 1f, 1f, 0.9f, 0.3f).Balls(0.040f, 0.121f, 0.145f + z, 0.010f, 0.011f, 0.008f)
                .Ice(1f, 0.52f, 0.60f, 0.3f).Balls(0.092f, 0.066f, 0.086f + z, 0.024f, 0.017f, 0.018f)
                .Ice(0.62f, 0.16f, 0.24f, 0.4f).Ball(0f, 0.050f, 0.116f + z, 0.030f, 0.017f, 0.016f)
                .Ice(1f, 0.56f, 0.62f, 0.5f).Ball(0f, 0.043f, 0.124f + z, 0.018f, 0.008f, 0.012f);
        }

        static Figure Sweetie(ModelKind kind, Icing icing)
        {
            string name = "Sweet" + kind;
            var limbs = icing.Limbs.a > 0f ? icing.Limbs : icing.Skin;

            Sculpt Arm(float s) => Of(limbs, icing.Gloss).Soft(0.02f).Limb(0f, 0f, 0f, 0.035f * s, -0.09f, 0.03f, 0.034f, 0.028f).Ball(0.036f * s, -0.105f, 0.04f, 0.036f);
            Sculpt Leg() => Of(limbs, icing.Gloss).Soft(0.02f).Limb(0f, 0f, 0f, 0f, -0.075f, 0f, 0.044f, 0.038f).Ball(0f, -0.105f, 0.022f, 0.044f, 0.028f, 0.062f);

            var body = Of(icing.Skin, icing.Gloss).Ball(0f, 0.095f, 0f, 0.112f * icing.Fat, 0.125f, 0.100f * icing.Fat)
                .Ice(icing.Belly.r, icing.Belly.g, icing.Belly.b, 0.3f).Ball(0f, 0.080f, 0.040f * icing.Fat, 0.080f * icing.Fat, 0.088f, 0.070f * icing.Fat);
            icing.Body?.Invoke(body.Soft(0.01f));

            var head = Of(icing.Skin, icing.Gloss).Ball(0f, 0.095f, 0f, 0.140f, 0.128f, 0.122f);
            Face(head);
            icing.Head?.Invoke(head.Soft(0.012f));

            var hand = Arm(1f);
            icing.Hand?.Invoke(hand.Soft(0.006f));

            return new Figure
            {
                Height = 0.66f,
                Scale = icing.Scale,
                Body = P(name + "Body", 0.016f, 0f, 0.175f, 0f, body),
                Head = P(name + "Head", 0.0125f, 0f, 0.365f, 0.01f, head),
                ArmL = P(name + "ArmL", 0.014f, -0.105f * icing.Fat, 0.325f, 0f, Arm(-1f)),
                ArmR = P(name + "ArmR", 0.014f, 0.105f * icing.Fat, 0.325f, 0f, hand),
                LegL = P(name + "LegL", 0.015f, -0.055f, 0.135f, 0f, Leg()),
                LegR = P(name + "LegR", 0.015f, 0.055f, 0.135f, 0f, Leg()),
            };
        }

        // ---------------------------------------------------------------- things to wear and to hold

        /// <summary>Everything in a hand points forward from the fist at (0.036, -0.105, 0.04).</summary>
        static Sculpt Spoon(Sculpt c, float size = 1f) => c.Ice(0.86f, 0.90f, 0.98f, 1.5f)
            .Limb(0.036f, -0.105f, -0.03f, 0.036f, -0.085f, 0.04f + 0.20f * size, 0.012f * size, 0.012f * size)
            .Ball(0.036f, -0.082f, 0.04f + 0.25f * size, 0.042f * size, 0.017f * size, 0.056f * size);

        static void Fork(Sculpt c)
        {
            c.Ice(0.86f, 0.90f, 0.98f, 1.5f).Limb(0.036f, -0.105f, -0.03f, 0.036f, -0.09f, 0.22f, 0.013f, 0.013f).Limb(-0.004f, -0.09f, 0.235f, 0.076f, -0.09f, 0.235f, 0.013f, 0.013f);
            for (int i = -1; i <= 1; i++) c.Limb(0.036f + i * 0.040f, -0.09f, 0.235f, 0.036f + i * 0.040f, -0.087f, 0.335f, 0.012f, 0.008f);
        }

        static void Lolly(Sculpt c, Color colour) => c.Ice(1f, 0.98f, 0.94f).Limb(0.036f, -0.105f, -0.03f, 0.036f, -0.09f, 0.20f, 0.011f, 0.011f)
            .Ice(colour.r, colour.g, colour.b, 0.9f).Ball(0.036f, -0.088f, 0.255f, 0.026f, 0.065f, 0.065f)
            .Ice(1f, 1f, 1f, 0.9f).Ball(0.036f, -0.088f, 0.255f, 0.031f, 0.030f, 0.030f);

        static void Crown(Sculpt c, float y, float size = 1f)
        {
            c.Ice(1f, 0.82f, 0.30f, 1.3f);
            for (int i = 0; i < 8; i++)
            {
                var d = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 0.085f * size;
                c.Limb(d.x, y, d.z, d.x * 1.12f, y + (i % 2 == 0 ? 0.075f : 0.03f) * size, d.z * 1.12f, 0.022f * size, 0.010f);
                if (i % 2 == 0) c.Ice(1f, 0.35f, 0.50f, 0.95f).Ball(d.x * 1.13f, y + 0.085f * size, d.z * 1.13f, 0.016f * size).Ice(1f, 0.82f, 0.30f, 1.3f);
            }
        }

        static void Ears(Sculpt c, Color colour, float x, float y, float r) => c.Ice(colour.r, colour.g, colour.b).Balls(x, y, -0.005f, r, r, r * 0.7f)
            .Ice(1f, 0.75f, 0.80f).Balls(x, y - 0.004f, r * 0.5f, r * 0.55f, r * 0.55f, r * 0.35f);

        static void Cherry(Sculpt c, float x, float y, float z, float r) => c.Ice(0.95f, 0.14f, 0.24f, 0.95f).Ball(x, y, z, r)
            .Ice(0.45f, 0.70f, 0.28f).Limb(x, y + r * 0.8f, z, x + r * 0.7f, y + r * 2.3f, z, r * 0.22f, r * 0.18f);

        static void Stripes(Sculpt c, float ax, float ay, float az, float bx, float by, float bz, float r, int count)
        {
            Vector3 a = new Vector3(ax, ay, az), b = new Vector3(bx, by, bz);
            for (int i = 0; i < count; i++)
            {
                if (i % 2 == 0) c.Ice(0.96f, 0.22f, 0.32f, 0.9f);
                else c.Ice(1f, 0.98f, 0.96f, 0.9f);
                Vector3 p = Vector3.Lerp(a, b, i / (float)count), q = Vector3.Lerp(a, b, (i + 1f) / count);
                c.Limb(p.x, p.y, p.z, q.x, q.y, q.z, r, r);
            }
        }

        // ---------------------------------------------------------------- everybody

        static Figure Sugared(ModelKind kind)
        {
            switch (kind)
            {
                case ModelKind.Beetle: return Ladybun();
                case ModelKind.Fly: return Buzzbun();
                case ModelKind.Wraith: return Meringhost();
                case ModelKind.Troll:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(1f, 0.80f, 0.86f), Scale = 1.55f, Fat = 1.22f, Gloss = 0.15f,
                        Head = c =>
                        {
                            Ears(c, Tone(1f, 0.80f, 0.86f), 0.105f, 0.205f, 0.048f);
                            c.Ice(1f, 0.94f, 0.95f, 0.2f).Ball(0f, 0.066f, 0.108f, 0.052f, 0.036f, 0.030f).Ice(0.45f, 0.20f, 0.24f, 0.8f).Ball(0f, 0.084f, 0.134f, 0.017f, 0.012f, 0.010f);
                        },
                        Hand = c => Lolly(c, Tone(0.60f, 0.42f, 0.95f)),
                    });
                case ModelKind.Scribe:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(0.80f, 0.50f, 0.25f), Belly = Tone(0.94f, 0.74f, 0.48f), Scale = 1.15f, Gloss = 0.2f,
                        Body = c => c.Ice(1f, 0.98f, 0.95f, 0.6f).Limb(-0.055f, 0.135f, 0.090f, 0f, 0.11f, 0.108f, 0.009f, 0.009f).Limb(0f, 0.11f, 0.108f, 0.055f, 0.135f, 0.090f, 0.009f, 0.009f)
                            .Limb(-0.050f, 0.085f, 0.100f, 0f, 0.06f, 0.113f, 0.009f, 0.009f).Limb(0f, 0.06f, 0.113f, 0.050f, 0.085f, 0.100f, 0.009f, 0.009f),
                        Head = c => c.Ice(0.80f, 0.50f, 0.25f, 0.2f).Limbs(0.075f, 0.19f, 0f, 0.115f, 0.265f, 0f, 0.035f, 0.008f)
                            .Ice(1f, 0.98f, 0.95f, 0.6f).Limb(-0.07f, 0.185f, 0.07f, 0f, 0.165f, 0.10f, 0.010f, 0.010f).Limb(0f, 0.165f, 0.10f, 0.07f, 0.185f, 0.07f, 0.010f, 0.010f)
                            .Ice(1f, 0.70f, 0.20f, 0.6f).Limb(0f, 0.082f, 0.125f, 0f, 0.060f, 0.160f, 0.020f, 0.006f),
                        Hand = c => c.Ice(0.55f, 0.75f, 1f, 0.5f).Box(0.036f, -0.075f, 0.075f, 0.055f, 0.045f, 0.018f, 0.008f, -35f)
                            .Ice(1f, 0.98f, 0.94f).Box(0.036f, -0.064f, 0.082f, 0.047f, 0.038f, 0.018f, 0.006f, -35f),
                    });
                case ModelKind.Tinker:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(0.72f, 0.45f, 0.28f), Belly = Tone(0.96f, 0.80f, 0.60f), Scale = 1.2f, Gloss = 0.3f,
                        Body = c => c.Ice(1f, 0.98f, 0.98f).Box(0f, 0.07f, 0.075f, 0.072f, 0.075f, 0.036f, 0.02f)
                            .Ice(0.52f, 0.30f, 0.20f, 0.3f).Ball(0f, 0.03f, -0.17f, 0.075f, 0.024f, 0.105f),
                        Head = c =>
                        {
                            Ears(c, Tone(0.72f, 0.45f, 0.28f), 0.115f, 0.185f, 0.032f);
                            // Two front teeth, and the hat of the trade.
                            c.Ice(1f, 1f, 0.98f, 0.8f).Box(0f, 0.030f, 0.128f, 0.017f, 0.018f, 0.009f, 0.004f)
                             .Ice(1f, 1f, 1f, 0.3f).Limb(0f, 0.20f, 0f, 0f, 0.235f, 0f, 0.085f, 0.085f).Ball(-0.05f, 0.30f, 0f, 0.065f).Ball(0.05f, 0.30f, 0f, 0.065f).Ball(0f, 0.32f, 0.02f, 0.065f);
                        },
                        Hand = c => Spoon(c),
                    });
                case ModelKind.Bones:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(1f, 0.97f, 0.95f), Belly = Tone(0.96f, 0.26f, 0.36f), Limbs = Tone(0.96f, 0.26f, 0.36f), Scale = 1.3f, Fat = 0.82f, Gloss = 0.9f,
                        Body = c => c.Ice(1f, 0.98f, 0.96f, 0.9f).Ball(0f, 0.115f, 0.052f, 0.075f, 0.013f, 0.055f).Ball(0f, 0.065f, 0.052f, 0.078f, 0.013f, 0.057f),
                        // The crook of the cane, right over the head.
                        Head = c =>
                        {
                            Stripes(c, 0f, 0.20f, -0.02f, 0f, 0.36f, -0.02f, 0.030f, 4);
                            Stripes(c, 0f, 0.36f, -0.02f, 0.09f, 0.40f, -0.02f, 0.030f, 2);
                            Stripes(c, 0.09f, 0.40f, -0.02f, 0.135f, 0.32f, -0.02f, 0.030f, 2);
                        },
                        Hand = c => Stripes(c, 0.036f, -0.105f, -0.04f, 0.036f, -0.09f, 0.32f, 0.018f, 7),
                    });
                case ModelKind.Drake:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(0.60f, 0.82f, 1f), Belly = Tone(1f, 0.76f, 0.88f), Scale = 1.4f, Fat = 1.1f, Gloss = 0.1f,
                        Body = c =>
                        {
                            for (int i = 0; i < 5; i++) c.Soft(0.03f).Ice(i % 2 == 0 ? 0.60f : 1f, i % 2 == 0 ? 0.82f : 0.72f, i % 2 == 0 ? 1f : 0.88f, 0.1f).Ball(0.02f * Mathf.Sin(i * 1.7f), 0.03f + i * 0.012f, -0.11f - i * 0.055f, 0.062f - i * 0.009f);
                            c.Soft(0.01f).Ice(1f, 0.72f, 0.88f, 0.2f).Balls(0.13f, 0.17f, -0.09f, 0.075f, 0.055f, 0.022f).Balls(0.19f, 0.21f, -0.10f, 0.050f, 0.045f, 0.020f);
                        },
                        Head = c =>
                        {
                            c.Soft(0.03f).Ice(1f, 0.72f, 0.88f, 0.1f).Ball(0f, 0.22f, 0f, 0.06f).Ball(0.045f, 0.20f, -0.05f, 0.05f).Ball(-0.045f, 0.20f, -0.05f, 0.05f)
                             .Soft(0.008f).Ice(1f, 0.88f, 0.45f, 0.8f).Limbs(0.085f, 0.19f, 0.01f, 0.12f, 0.27f, -0.01f, 0.022f, 0.007f);
                        },
                    });
                case ModelKind.Knight:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(1f, 0.82f, 0.68f), Belly = Tone(0.55f, 0.76f, 1f), Limbs = Tone(0.55f, 0.76f, 1f), Scale = 1.35f,
                        // A saucepan on the head and a bib under the chin.
                        Head = c => c.Ice(0.80f, 0.86f, 0.98f, 1.4f).Limb(0f, 0.195f, -0.005f, 0f, 0.235f, -0.005f, 0.112f, 0.112f).Limb(0.09f, 0.22f, -0.03f, 0.25f, 0.24f, -0.09f, 0.018f, 0.018f)
                            .Ice(1f, 0.40f, 0.50f, 0.9f).Ball(0f, 0.355f, -0.005f, 0.026f),
                        Body = c => c.Ice(1f, 1f, 1f, 0.2f).Ball(0f, 0.140f, 0.085f, 0.065f, 0.055f, 0.025f).Ice(1f, 0.40f, 0.50f, 0.6f).Ball(0f, 0.135f, 0.108f, 0.020f, 0.020f, 0.008f),
                        Hand = Fork,
                    });
                case ModelKind.Thief:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(0.72f, 0.70f, 0.80f), Belly = Tone(0.93f, 0.92f, 0.97f), Scale = 1.15f, Gloss = 0.2f,
                        Body = c =>
                        {
                            for (int i = 0; i < 5; i++) c.Soft(0.01f).Ice(i % 2 == 0 ? 0.42f : 0.88f, i % 2 == 0 ? 0.38f : 0.86f, i % 2 == 0 ? 0.50f : 0.94f, 0.2f).Ball(0f, 0.02f + i * 0.030f, -0.11f - i * 0.040f, 0.050f);
                        },
                        Head = c =>
                        {
                            Ears(c, Tone(0.72f, 0.70f, 0.80f), 0.10f, 0.200f, 0.038f);
                            // The mask goes round the eyes, and the cheeks are full.
                            c.Soft(0.004f).Ice(0.42f, 0.38f, 0.50f, 0.2f).Balls(0.062f, 0.108f, 0.080f, 0.058f, 0.050f, 0.030f)
                             .Ice(1f, 0.60f, 0.66f, 0.3f).Balls(0.115f, 0.050f, 0.060f, 0.042f, 0.036f, 0.040f);
                        },
                    });
                case ModelKind.Archer:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(1f, 0.84f, 0.70f), Belly = Tone(0.70f, 0.90f, 0.50f), Limbs = Tone(0.55f, 0.80f, 0.40f), Scale = 1.25f,
                        // A pea pod for a hat.
                        Head = c => c.Ice(0.50f, 0.78f, 0.36f, 0.6f).Ball(0f, 0.205f, -0.01f, 0.135f, 0.040f, 0.10f).Ice(0.70f, 0.92f, 0.45f, 0.8f).Ball(-0.065f, 0.235f, 0f, 0.036f).Ball(0f, 0.245f, 0f, 0.040f).Ball(0.065f, 0.235f, 0f, 0.036f),
                        Hand = c => { Spoon(c, 0.8f); c.Ice(0.70f, 0.92f, 0.45f, 0.8f).Ball(0.036f, -0.055f, 0.24f, 0.026f); },
                    });
                case ModelKind.Priest:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(1f, 0.84f, 0.72f), Belly = Tone(1f, 1f, 1f), Limbs = Tone(1f, 0.95f, 0.98f), Scale = 1.25f,
                        // A folded napkin with a pink hem.
                        Head = c => c.Ice(1f, 1f, 1f, 0.2f).Limb(0f, 0.19f, 0f, 0f, 0.34f, -0.02f, 0.095f, 0.012f).Limbs(0.06f, 0.19f, 0f, 0.12f, 0.29f, -0.01f, 0.055f, 0.010f)
                            .Ice(1f, 0.56f, 0.70f, 0.4f).Ball(0f, 0.180f, 0f, 0.125f, 0.018f, 0.112f),
                        Hand = c => c.Ice(1f, 1f, 1f, 0.2f).Box(0.036f, -0.10f, 0.10f, 0.050f, 0.008f, 0.060f, 0.006f).Ice(1f, 0.56f, 0.70f).Ball(0.036f, -0.088f, 0.10f, 0.020f, 0.010f, 0.020f),
                    });
                case ModelKind.Wizard:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(1f, 0.84f, 0.70f), Belly = Tone(0.78f, 0.62f, 1f), Limbs = Tone(0.70f, 0.55f, 0.98f), Scale = 1.25f,
                        // An ice cream cone, upside down, still dripping.
                        Head = c => c.Ice(0.95f, 0.72f, 0.40f, 0.3f).Limb(0f, 0.20f, 0f, 0.02f, 0.44f, -0.03f, 0.105f, 0.010f)
                            .Soft(0.02f).Ice(0.78f, 0.62f, 1f, 0.8f).Ball(0f, 0.190f, 0f, 0.150f, 0.032f, 0.135f).Balls(0.10f, 0.165f, 0.06f, 0.025f, 0.035f, 0.025f),
                        Hand = c => { Spoon(c, 0.9f); c.Ice(1f, 0.86f, 0.45f, 0.9f).Ball(0.036f, -0.060f, 0.265f, 0.038f, 0.030f, 0.042f); },
                    });
                case ModelKind.Sapper:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(1f, 0.84f, 0.70f), Belly = Tone(1f, 0.70f, 0.42f), Limbs = Tone(1f, 0.62f, 0.36f), Scale = 1.25f,
                        // The hoover rides on the back, hose and all.
                        Body = c => c.Ice(0.40f, 0.82f, 0.82f, 0.9f).Ball(0f, 0.11f, -0.13f, 0.090f, 0.110f, 0.075f).Ice(0.35f, 0.32f, 0.42f, 0.6f).Limb(0.06f, 0.18f, -0.13f, 0.13f, 0.16f, -0.02f, 0.018f, 0.018f),
                        Head = c => c.Ice(0.40f, 0.82f, 0.82f, 0.8f).Ball(0f, 0.200f, -0.005f, 0.130f, 0.055f, 0.120f).Ball(0f, 0.180f, 0.10f, 0.085f, 0.013f, 0.060f),
                        Hand = c => c.Ice(0.35f, 0.32f, 0.42f, 0.6f).Limb(0.036f, -0.105f, -0.03f, 0.036f, -0.115f, 0.20f, 0.020f, 0.020f).Ice(0.40f, 0.82f, 0.82f, 0.9f).Box(0.036f, -0.120f, 0.235f, 0.075f, 0.022f, 0.030f, 0.012f),
                    });
                case ModelKind.Lord:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(1f, 0.80f, 0.68f), Belly = Tone(1f, 1f, 1f), Limbs = Tone(0.92f, 0.30f, 0.42f), Scale = 2.0f, Fat = 1.5f,
                        // A bib, with yesterday's jam on it.
                        Body = c => c.Ice(0.92f, 0.30f, 0.42f, 0.5f).Ball(0f, 0.095f, -0.06f, 0.175f, 0.130f, 0.12f).Ice(0.95f, 0.14f, 0.24f, 0.9f).Ball(0.045f, 0.085f, 0.150f, 0.020f, 0.024f, 0.010f).Ball(-0.02f, 0.050f, 0.155f, 0.013f, 0.015f, 0.010f),
                        Head = c =>
                        {
                            Crown(c, 0.205f);
                            c.Soft(0.01f).Ice(0.62f, 0.36f, 0.22f, 0.3f).Limbs(0.008f, 0.076f, 0.128f, 0.075f, 0.088f, 0.112f, 0.017f, 0.006f);
                        },
                        Hand = Fork,
                    });
                case ModelKind.Breaker:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(1f, 0.80f, 0.66f), Belly = Tone(0.55f, 0.40f, 0.34f), Limbs = Tone(0.42f, 0.28f, 0.24f), Scale = 1.8f, Fat = 1.35f,
                        // A cooking pot, lid and handle.
                        Head = c => c.Ice(1f, 0.52f, 0.42f, 0.9f).Limb(0f, 0.20f, 0f, 0f, 0.245f, 0f, 0.118f, 0.118f).Limbs(0.11f, 0.23f, 0f, 0.165f, 0.24f, 0f, 0.018f, 0.018f).Ice(1f, 0.90f, 0.60f, 0.9f).Ball(0f, 0.375f, 0f, 0.026f),
                        Hand = c => Spoon(c, 1.5f),
                    });
                case ModelKind.Huntress:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(1f, 0.90f, 0.84f), Belly = Tone(0.62f, 0.92f, 0.90f), Limbs = Tone(0.45f, 0.82f, 0.84f), Scale = 1.55f, Fat = 0.9f,
                        // Hair like whipped cream, with a cherry in it.
                        Head = c =>
                        {
                            c.Soft(0.03f).Ice(1f, 0.93f, 0.72f, 0.4f).Ball(0f, 0.19f, -0.03f, 0.125f, 0.065f, 0.105f).Ball(0.01f, 0.26f, -0.04f, 0.080f, 0.055f, 0.075f).Ball(0f, 0.32f, -0.04f, 0.045f, 0.045f, 0.045f).Balls(0.13f, 0.08f, -0.05f, 0.045f, 0.09f, 0.05f);
                            Cherry(c.Soft(0.006f), 0f, 0.385f, -0.04f, 0.030f);
                        },
                        // The longest straw in the world.
                        Hand = c => Stripes(c, 0.036f, -0.12f, -0.12f, 0.036f, -0.07f, 0.40f, 0.014f, 9),
                    });
                case ModelKind.Paymaster:
                    return Sweetie(kind, new Icing
                    {
                        Skin = Tone(1f, 0.82f, 0.68f), Belly = Tone(1f, 0.86f, 0.40f), Limbs = Tone(0.36f, 0.68f, 0.52f), Scale = 1.65f, Fat = 1.3f,
                        // Nothing but pockets, and a sweet sticking out of each.
                        Body = c => c.Ice(0.36f, 0.68f, 0.52f, 0.4f).Balls(0.075f, 0.06f, 0.095f, 0.045f, 0.045f, 0.025f).Ice(1f, 0.40f, 0.55f, 0.9f).Ball(0.075f, 0.11f, 0.100f, 0.024f).Ice(0.50f, 0.70f, 1f, 0.9f).Ball(-0.075f, 0.11f, 0.100f, 0.024f),
                        Head = c => c.Ice(0.36f, 0.68f, 0.52f, 0.5f).Ball(0f, 0.200f, 0f, 0.155f, 0.016f, 0.145f).Limb(0f, 0.22f, 0f, 0f, 0.31f, 0f, 0.080f, 0.088f).Ice(1f, 0.86f, 0.40f, 0.9f).Ball(0f, 0.225f, 0f, 0.092f, 0.018f, 0.092f),
                        Hand = c => Lolly(c, Tone(1f, 0.45f, 0.60f)),
                    });
                default:
                    // Pale, because every jelly is dyed its own flavour, see GameBootstrap.Embody.
                    return Sweetie(ModelKind.Imp, new Icing
                    {
                        Skin = Tone(1f, 0.86f, 0.84f), Scale = 1f, Gloss = 0.95f,
                        Head = c => Ears(c, Tone(1f, 0.86f, 0.84f), 0.095f, 0.200f, 0.042f),
                        Hand = c => Spoon(c),
                    });
            }
        }

        static Figure Ladybun()
        {
            Sculpt Feet(float side, bool odd)
            {
                var clay = Of(Tone(0.45f, 0.24f, 0.18f), 0.7f).Soft(0.02f);
                for (int i = 0; i < 3; i++)
                {
                    float s = (i == 1) == odd ? side : -side, z = 0.13f - i * 0.13f;
                    clay.Limb(0.10f * s, 0f, z, 0.17f * s, -0.075f, z, 0.034f, 0.032f).Ball(0.175f * s, -0.09f, z + 0.01f, 0.040f, 0.030f, 0.048f);
                }

                return clay;
            }

            var shell = Of(Tone(0.98f, 0.24f, 0.30f), 0.95f).Ball(0f, 0.03f, -0.02f, 0.215f, 0.175f, 0.235f)
                .Soft(0.012f).Ice(0.98f, 0.82f, 0.56f, 0.2f).Ball(0f, -0.03f, -0.01f, 0.205f, 0.070f, 0.225f)
                .Ice(1f, 0.98f, 0.96f, 0.8f).Balls(0.10f, 0.145f, 0.03f, 0.040f, 0.030f, 0.040f).Balls(0.13f, 0.115f, -0.11f, 0.036f, 0.032f, 0.036f).Ball(0f, 0.185f, -0.08f, 0.040f, 0.024f, 0.040f);
            var head = Of(Tone(0.99f, 0.86f, 0.70f), 0.4f).Ball(0f, 0.095f, 0f, 0.125f, 0.115f, 0.115f);
            Face(head);
            head.Soft(0.008f).Ice(0.45f, 0.24f, 0.18f, 0.7f).Limbs(0.05f, 0.19f, 0f, 0.09f, 0.29f, 0.03f, 0.010f, 0.010f).Ice(0.98f, 0.24f, 0.30f, 0.9f).Balls(0.09f, 0.30f, 0.03f, 0.024f, 0.024f, 0.024f);

            return new Figure
            {
                Height = 0.52f,
                Body = P("SweetBeetleBody", 0.019f, 0f, 0.18f, 0f, shell),
                Head = P("SweetBeetleHead", 0.0125f, 0f, 0.20f, 0.19f, head),
                LegL = P("SweetBeetleLegA", 0.016f, 0f, 0.12f, 0f, Feet(1f, false)),
                LegR = P("SweetBeetleLegB", 0.016f, 0f, 0.12f, 0f, Feet(1f, true)),
            };
        }

        static Figure Buzzbun()
        {
            Sculpt Wing(float s) => Of(Tone(0.88f, 0.96f, 1f), 0.95f).Soft(0.02f).Ball(0.12f * s, 0.02f, -0.02f, 0.12f, 0.014f, 0.075f).Ball(0.09f * s, 0.01f, -0.09f, 0.075f, 0.013f, 0.055f);

            var body = Of(Tone(1f, 0.82f, 0.28f), 0.4f).Ball(0f, 0f, -0.02f, 0.110f, 0.100f, 0.135f).Soft(0.01f)
                .Ice(0.50f, 0.28f, 0.18f, 0.6f).Ball(0f, 0f, -0.03f, 0.114f, 0.104f, 0.020f).Ball(0f, -0.002f, -0.09f, 0.100f, 0.090f, 0.018f)
                .Ice(1f, 0.98f, 0.94f, 0.6f).Limb(0f, -0.01f, -0.145f, 0f, -0.015f, -0.18f, 0.020f, 0.008f);
            var head = Of(Tone(1f, 0.86f, 0.40f), 0.4f).Ball(0f, 0.095f, 0f, 0.120f, 0.110f, 0.108f);
            Face(head, -0.008f);
            head.Soft(0.008f).Ice(0.50f, 0.28f, 0.18f, 0.6f).Limbs(0.04f, 0.19f, 0f, 0.075f, 0.28f, 0.03f, 0.010f, 0.010f).Ice(1f, 0.56f, 0.70f, 0.9f).Balls(0.076f, 0.29f, 0.03f, 0.024f, 0.024f, 0.024f);

            Sculpt Foot() => Of(Tone(0.50f, 0.28f, 0.18f), 0.6f).Limb(0f, 0f, 0f, 0f, -0.06f, 0.01f, 0.018f, 0.018f).Ball(0f, -0.075f, 0.015f, 0.026f, 0.020f, 0.032f);
            return new Figure
            {
                Height = 0.80f,
                Body = P("SweetFlyBody", 0.015f, 0f, 0.46f, 0f, body),
                Head = P("SweetFlyHead", 0.0125f, 0f, 0.47f, 0.10f, head),
                ArmL = P("SweetFlyWingL", 0.012f, -0.05f, 0.555f, -0.03f, Wing(-1f)),
                ArmR = P("SweetFlyWingR", 0.012f, 0.05f, 0.555f, -0.03f, Wing(1f)),
                LegL = P("SweetFlyLegL", 0.012f, -0.045f, 0.38f, 0.02f, Foot()),
                LegR = P("SweetFlyLegR", 0.012f, 0.045f, 0.38f, 0.02f, Foot()),
            };
        }

        static Figure Meringhost()
        {
            var cream = Tone(1f, 0.97f, 0.98f);
            // Piped on in rings, each one smaller than the last.
            var body = Of(cream, 0.2f).Soft(0.015f).Ball(0f, -0.06f, 0f, 0.150f, 0.050f, 0.145f).Ball(0f, 0f, 0f, 0.130f, 0.050f, 0.125f).Ball(0f, 0.06f, 0f, 0.110f, 0.050f, 0.105f).Ball(0f, 0.115f, 0f, 0.090f, 0.050f, 0.088f);
            var head = Of(cream, 0.2f).Ball(0f, 0.095f, 0f, 0.135f, 0.122f, 0.118f);
            Face(head);
            head.Soft(0.025f).Ice(cream.r, cream.g, cream.b, 0.2f).Ball(0f, 0.20f, 0f, 0.075f, 0.040f, 0.070f).Limb(0f, 0.23f, 0f, 0.035f, 0.31f, -0.02f, 0.040f, 0.008f);
            Sculpt Sleeve(float s) => Of(cream, 0.2f).Limb(0f, 0f, 0f, 0.04f * s, -0.10f, 0.03f, 0.036f, 0.026f);

            return new Figure
            {
                Height = 0.74f,
                Scale = 1.15f,
                Body = P("SweetWraithBody", 0.016f, 0f, 0.25f, 0f, body),
                Head = P("SweetWraithHead", 0.0125f, 0f, 0.42f, 0.01f, head),
                ArmL = P("SweetWraithArmL", 0.014f, -0.09f, 0.36f, 0f, Sleeve(-1f)),
                ArmR = P("SweetWraithArmR", 0.014f, 0.09f, 0.36f, 0f, Sleeve(1f)),
            };
        }

        // ---------------------------------------------------------------- things about the place

        /// <summary>Three tiers, hung round the middle because that is where the heart beats from.</summary>
        static Mesh SweetHeartFlesh => Prop("SweetHeartFlesh", 0.026f, c =>
        {
            void Tier(float y, float r, float h, Color sponge)
            {
                c.Soft(0.02f).Ice(sponge.r, sponge.g, sponge.b, 0.4f).Limb(0f, y, 0f, 0f, y + 0.02f, 0f, r * 0.55f, r * 0.55f).Ball(0f, y, 0f, r, h, r)
                    .Ice(1f, 0.97f, 0.95f, 0.8f).Ball(0f, y + h * 0.55f, 0f, r * 0.93f, h * 0.62f, r * 0.93f);
                for (int i = 0; i < 10; i++)
                {
                    var d = Quaternion.Euler(0f, i * 36f, 0f) * Vector3.forward * r * 0.86f;
                    c.Limb(d.x, y + h * 0.55f, d.z, d.x * 1.12f, y + h * (i % 2 == 0 ? 0f : 0.3f), d.z * 1.12f, 0.035f, 0.030f);
                }
            }

            Tier(-0.34f, 0.46f, 0.17f, Tone(0.98f, 0.55f, 0.70f));
            Tier(-0.08f, 0.34f, 0.16f, Tone(0.62f, 0.84f, 0.98f));
            Tier(0.16f, 0.23f, 0.14f, Tone(1f, 0.84f, 0.45f));
            for (int i = 0; i < 8; i++)
            {
                var d = Quaternion.Euler(0f, i * 45f + 20f, 0f) * Vector3.forward;
                Cherry(c.Soft(0.004f), d.x * 0.36f, -0.19f, d.z * 0.36f, 0.042f);
            }

            Cherry(c.Soft(0.006f), 0f, 0.37f, 0f, 0.085f);
        }, true);

        /// <summary>A plate on a stand, with lollipops round it.</summary>
        static Mesh SweetHeartThrone => Prop("SweetHeartThrone", 0.032f, c =>
        {
            c.Soft(0.02f).Ice(1f, 0.98f, 0.96f, 0.8f).Ball(0f, 0.02f, 0f, 0.62f, 0.07f, 0.62f).Limb(0f, 0.05f, 0f, 0f, 0.28f, 0f, 0.16f, 0.12f).Ball(0f, 0.33f, 0f, 0.56f, 0.05f, 0.56f);
            for (int i = 0; i < 6; i++)
            {
                var d = Quaternion.Euler(0f, i * 60f + 30f, 0f) * Vector3.forward * 0.78f;
                var colour = Color.HSVToRGB(i / 6f, 0.55f, 1f);
                c.Soft(0.01f).Ice(1f, 0.98f, 0.94f, 0.5f).Limb(d.x, 0f, d.z, d.x, 0.52f, d.z, 0.034f, 0.034f)
                    .Ice(colour.r, colour.g, colour.b, 0.95f).Ball(d.x, 0.62f, d.z, 0.15f)
                    .Ice(1f, 1f, 1f, 0.95f).Ball(d.x * 1.03f, 0.66f, d.z * 1.03f, 0.132f, 0.045f, 0.132f);
            }
        }, true);

        /// <summary>A marshmallow to lie on, a pillow, and a blanket turned back.</summary>
        static Mesh SweetNest => Prop("SweetNest", 0.021f, c => c
            .Soft(0.015f).Ice(1f, 0.95f, 0.96f, 0.15f).Box(0f, 0.07f, 0f, 0.27f, 0.065f, 0.33f, 0.06f)
            .Ice(0.62f, 0.82f, 1f, 0.2f).Box(0f, 0.115f, -0.09f, 0.28f, 0.045f, 0.235f, 0.04f)
            .Ice(1f, 0.72f, 0.82f, 0.2f).Box(0f, 0.150f, 0.115f, 0.28f, 0.022f, 0.045f, 0.02f)
            .Ice(1f, 0.90f, 0.55f, 0.2f).Ball(0f, 0.155f, 0.23f, 0.17f, 0.055f, 0.085f), true);

        /// <summary>Four steps up, one way down.</summary>
        static Mesh SweetDummy => Prop("SweetDummy", 0.020f, c =>
        {
            c.Soft(0.008f).Ice(1f, 0.52f, 0.62f, 0.9f).Box(0f, 0.27f, 0.02f, 0.105f, 0.020f, 0.30f, 0.015f, 48f)
                .Ice(1f, 0.86f, 0.42f, 0.9f).Box(0.105f, 0.30f, 0.02f, 0.018f, 0.045f, 0.30f, 0.015f, 48f).Box(-0.105f, 0.30f, 0.02f, 0.018f, 0.045f, 0.30f, 0.015f, 48f)
                .Ice(0.55f, 0.80f, 1f, 0.9f).Limbs(0.095f, 0f, -0.27f, 0.095f, 0.62f, -0.20f, 0.020f, 0.020f);
            for (int i = 1; i < 5; i++) c.Limb(-0.095f, i * 0.105f, -0.27f + i * 0.012f, 0.095f, i * 0.105f, -0.27f + i * 0.012f, 0.018f, 0.018f);
        }, true);

        static Mesh SweetGrub => Prop("SweetGrub", 0.0145f, c => c.Soft(0.03f)
            .Ice(0.93f, 0.62f, 0.30f, 0.5f).Limb(-0.05f, 0.045f, 0f, 0.05f, 0.045f, 0f, 0.050f, 0.050f).Ball(0f, 0.055f, 0f, 0.055f)
            .Soft(0.006f).Ice(1f, 0.90f, 0.70f, 0.3f).Limb(-0.045f, 0.085f, -0.02f, -0.025f, 0.092f, 0.025f, 0.012f, 0.012f).Limb(0f, 0.095f, -0.025f, 0.015f, 0.098f, 0.025f, 0.012f, 0.012f).Limb(0.045f, 0.082f, -0.02f, 0.055f, 0.085f, 0.022f, 0.012f, 0.012f), true);

        /// <summary>Building blocks, where the other look has chains.</summary>
        static Mesh SweetShackles => Prop("SweetShackles", 0.018f, c => c.Soft(0.004f)
            .Ice(1f, 0.52f, 0.60f, 0.8f).Box(-0.05f, 0.06f, 0f, 0.06f, 0.06f, 0.06f, 0.015f, 0f, 12f)
            .Ice(0.52f, 0.76f, 1f, 0.8f).Box(0.09f, 0.06f, 0.03f, 0.06f, 0.06f, 0.06f, 0.015f, 0f, -20f)
            .Ice(1f, 0.86f, 0.42f, 0.8f).Box(0.02f, 0.18f, 0.01f, 0.06f, 0.06f, 0.06f, 0.015f, 0f, 35f), true);

        static Mesh SweetIconPick => Prop("SweetIconPick", 0.03f, c => c.Soft(0.02f)
            .Ice(0.90f, 0.93f, 1f, 0.95f).Limb(-0.40f, -0.44f, 0f, 0.12f, 0.12f, 0f, 0.060f, 0.050f).Ball(0.25f, 0.26f, 0f, 0.21f, 0.23f, 0.08f)
            .Ice(1f, 0.50f, 0.68f, 0.9f).Ball(0.25f, 0.28f, -0.06f, 0.15f, 0.16f, 0.07f), true);

        /// <summary>A small cloud, and what falls out of it.</summary>
        static Mesh SweetIconBolt => Prop("SweetIconBolt", 0.026f, c =>
        {
            c.Soft(0.03f).Ice(1f, 0.98f, 1f, 0.3f).Ball(-0.18f, 0.22f, 0f, 0.20f, 0.17f, 0.16f).Ball(0.05f, 0.30f, 0f, 0.23f, 0.20f, 0.18f).Ball(0.26f, 0.20f, 0f, 0.17f, 0.14f, 0.15f).Soft(0.002f);
            for (int i = 0; i < 9; i++)
            {
                var colour = Color.HSVToRGB(i * 0.618f % 1f, 0.65f, 1f);
                float x = -0.26f + i % 3 * 0.24f + i / 3 * 0.05f, y = -0.06f - i / 3 * 0.18f;
                c.Ice(colour.r, colour.g, colour.b, 0.8f).Limb(x, y, 0f, x + 0.05f * (i % 2 == 0 ? 1f : -1f), y - 0.09f, 0f, 0.034f, 0.034f);
            }
        }, true);

        /// <summary>A heart with a plaster on it.</summary>
        static Mesh SweetIconHeal => Prop("SweetIconHeal", 0.026f, c => c.Soft(0.05f)
            .Ice(1f, 0.32f, 0.46f, 0.9f).Balls(0.17f, 0.14f, 0f, 0.22f, 0.21f, 0.14f).Limb(0f, 0.04f, 0f, 0f, -0.34f, 0f, 0.20f, 0.03f)
            .Soft(0.004f).Ice(1f, 0.86f, 0.66f, 0.3f).Limb(-0.11f, -0.03f, -0.145f, 0.13f, 0.11f, -0.145f, 0.062f, 0.062f).Ice(1f, 0.97f, 0.92f, 0.2f).Ball(0.01f, 0.04f, -0.205f, 0.045f, 0.045f, 0.012f), true);

        /// <summary>Big round glasses, a nose and a moustache: nobody will know.</summary>
        static Mesh SweetIconEye => Prop("SweetIconEye", 0.022f, c => c.Soft(0.006f)
            .Ice(0.52f, 0.36f, 0.86f, 0.8f).Balls(0.20f, 0.12f, 0f, 0.20f, 0.20f, 0.05f).Limb(-0.10f, 0.14f, 0f, 0.10f, 0.14f, 0f, 0.03f, 0.03f).Limbs(0.36f, 0.16f, 0f, 0.44f, 0.22f, 0.02f, 0.03f, 0.03f)
            .Ice(1f, 1f, 1f, 0.9f).Balls(0.20f, 0.12f, -0.03f, 0.155f, 0.155f, 0.05f).Ice(0.20f, 0.10f, 0.14f, 0.9f).Balls(0.16f, 0.10f, -0.08f, 0.06f, 0.075f, 0.03f)
            .Ice(1f, 0.70f, 0.62f, 0.5f).Ball(0f, -0.06f, -0.08f, 0.09f, 0.11f, 0.09f).Ice(0.55f, 0.32f, 0.20f, 0.3f).Limbs(0.03f, -0.20f, -0.05f, 0.25f, -0.17f, -0.03f, 0.07f, 0.015f), true);

        /// <summary>Stripes to lie on. Faces the way a guard would look.</summary>
        static Mesh SweetIconGuard => Prop("SweetIconGuard", 0.018f, c =>
        {
            for (int i = 0; i < 6; i++)
            {
                c.Soft(0.002f);
                if (i % 2 == 0) c.Ice(1f, 0.45f, 0.55f, 0.4f);
                else c.Ice(1f, 0.98f, 0.94f, 0.4f);
                float t = i / 5f;
                c.Box(0f, 0.12f + 0.42f * t * t, 0.20f - 0.44f * t, 0.15f, 0.018f, 0.052f, 0.008f, 45f * t);
            }

            c.Ice(0.90f, 0.62f, 0.34f, 0.5f).Limbs(0.17f, 0f, -0.16f, 0.17f, 0.16f, 0.26f, 0.018f, 0.018f).Limbs(0.17f, 0f, 0.16f, 0.17f, 0.58f, -0.26f, 0.018f, 0.018f)
                .Limb(-0.17f, 0.58f, -0.26f, 0.17f, 0.58f, -0.26f, 0.018f, 0.018f).Limb(-0.17f, 0.16f, 0.26f, 0.17f, 0.16f, 0.26f, 0.018f, 0.018f);
        }, true);

        /// <summary>Two scoops, tall enough to be seen from the other end of the kingdom.</summary>
        static Mesh SweetBanner => Prop("SweetBanner", 0.022f, c => Cherry(c.Soft(0.01f)
            .Ice(0.94f, 0.68f, 0.36f, 0.3f).Limb(0f, 0.02f, 0f, 0f, 0.44f, 0f, 0.020f, 0.135f)
            .Soft(0.02f).Ice(1f, 0.62f, 0.76f, 0.7f).Ball(0f, 0.56f, 0f, 0.175f, 0.150f, 0.175f).Ice(0.66f, 0.92f, 0.76f, 0.7f).Ball(0f, 0.76f, 0f, 0.150f, 0.135f, 0.150f).Soft(0.004f), 0f, 0.92f, 0f, 0.055f), true);

        /// <summary>A playpen: low enough to climb out of, if only it were not such fun.</summary>
        static Mesh SweetCage => Prop("SweetCage", 0.024f, c =>
        {
            c.Soft(0.004f);
            for (int i = 0; i < 10; i++)
            {
                var a = Quaternion.Euler(0f, i * 36f, 0f) * Vector3.forward * 0.40f;
                var b = Quaternion.Euler(0f, i * 36f + 36f, 0f) * Vector3.forward * 0.40f;
                var colour = Color.HSVToRGB(i / 10f, 0.50f, 1f);
                c.Ice(colour.r, colour.g, colour.b, 0.8f).Limb(a.x, 0f, a.z, a.x, 0.30f, a.z, 0.032f, 0.032f).Ball(a.x, 0.35f, a.z, 0.048f)
                 .Ice(1f, 0.98f, 0.95f, 0.6f).Limb(a.x, 0.24f, a.z, b.x, 0.24f, b.z, 0.022f, 0.022f).Limb(a.x, 0.08f, a.z, b.x, 0.08f, b.z, 0.022f, 0.022f);
            }
        }, true);

        static void Feather(Sculpt c, float x, float y, float z, float tall, Color colour) => c.Soft(0.003f)
            .Ice(colour.r, colour.g, colour.b, 0.2f).Ball(x, y + tall * 0.60f, z, tall * 0.17f, tall * 0.42f, tall * 0.07f).Ice(1f, 0.98f, 0.94f, 0.4f).Limb(x, y, z, x, y + tall * 0.95f, z, tall * 0.035f, tall * 0.02f);

        static Mesh SweetSpikes => Prop("SweetSpikes", 0.014f, c =>
        {
            for (int i = 0; i < 9; i++) Feather(c, -0.22f + i % 3 * 0.22f, 0f, -0.22f + i / 3 * 0.22f, 0.42f, Color.HSVToRGB(i * 0.618f % 1f, 0.42f, 1f));
        }, true);

        static Mesh SweetFeathers => Prop("SweetFeathers", 0.022f, c =>
        {
            for (int i = -1; i <= 1; i++) Feather(c, i * 0.24f, -0.42f + 0.04f * Mathf.Abs(i), 0f, 0.86f - 0.16f * Mathf.Abs(i), i == 0 ? Tone(1f, 0.55f, 0.72f) : i < 0 ? Tone(0.55f, 0.80f, 1f) : Tone(1f, 0.86f, 0.45f));
        }, true);

        static Mesh SweetPopcorn => Prop("SweetPopcorn", 0.024f, c =>
        {
            for (int i = -2; i <= 2; i++)
            {
                c.Soft(0.002f);
                if (i % 2 == 0) c.Ice(1f, 0.36f, 0.44f, 0.4f);
                else c.Ice(1f, 0.98f, 0.95f, 0.4f);
                c.Box(i * 0.12f, -0.18f, 0f, 0.062f, 0.27f, 0.20f, 0.01f);
            }

            for (int i = 0; i < 14; i++)
            {
                c.Soft(0.015f).Ice(1f, i % 3 == 0 ? 0.86f : 0.95f, i % 3 == 0 ? 0.52f : 0.80f, 0.2f)
                    .Ball(-0.26f + i % 5 * 0.13f + i / 5 * 0.05f, 0.14f + i / 5 * 0.10f - 0.02f * (i % 2), -0.10f + i % 3 * 0.09f, 0.088f);
            }
        }, true);

        /// <summary>The cuff is three strings of jelly beads, each a little further along the rainbow.</summary>
        static Mesh SweetHandPalm => Prop("SweetHandPalm", 0.016f, c =>
        {
            c.Soft(0.05f).Ice(1f, 0.98f, 0.98f, 0.3f).Box(0f, 0f, 0f, 0.15f, 0.055f, 0.16f, 0.05f)
                .Limb(0f, 0.005f, -0.14f, 0f, 0.02f, -0.34f, 0.085f, 0.085f)
                .Balls(0.115f, 0.035f, 0.13f, 0.045f, 0.045f, 0.045f).Balls(0.04f, 0.045f, 0.15f, 0.045f, 0.045f, 0.045f).Soft(0.003f);
            for (int ring = 0; ring < 3; ring++)
                for (int i = 0; i < 10; i++)
                {
                    float a = (i + ring * 0.5f) * Mathf.PI / 5f;
                    var colour = Color.HSVToRGB((i + ring * 0.5f) / 10f % 1f, 0.72f, 1f);
                    c.Ice(colour.r, colour.g, colour.b, 0.95f, 0.12f).Ball(Mathf.Cos(a) * 0.118f, 0.02f + Mathf.Sin(a) * 0.112f, -0.255f - ring * 0.068f, 0.040f);
                }
        }, true);

        /// <summary>The hand without its claws.</summary>
        static Mesh SweetHandFinger => Prop("SweetHandFinger", 0.0175f, c => c.Soft(0.02f)
            .Ice(1f, 0.98f, 0.98f, 0.3f).Limb(0f, 0f, 0f, 0f, 0.02f, 0.12f, 0.046f, 0.044f).Limb(0f, 0.02f, 0.12f, 0f, 0f, 0.25f, 0.044f, 0.040f), true);

        static Mesh SweetHeap(string name, int stage) => Prop(name, 0.022f, c =>
        {
            int count = stage == 0 ? 6 : stage == 1 ? 16 : 34;
            float radius = stage == 0 ? 0.13f : stage == 1 ? 0.25f : 0.36f, height = stage == 0 ? 0.04f : stage == 1 ? 0.12f : 0.26f;
            c.Soft(0.004f).Ice(1f, 0.70f, 0.80f, 0.8f).Ball(0f, 0f, 0f, radius * 0.85f, height, radius * 0.85f);
            for (int i = 0; i < count; i++)
            {
                float r = Mathf.Sqrt((i + 0.5f) / count) * radius;
                var d = Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * r;
                float y = height * Mathf.Sqrt(Mathf.Max(0f, 1f - r * r / (radius * radius))) + 0.03f;
                var colour = Color.HSVToRGB(i * 0.618f % 1f, 0.62f, 1f);
                c.Ice(colour.r, colour.g, colour.b, 0.95f).Ball(d.x, y, d.z, 0.058f, 0.046f, 0.058f);
            }
        }, true);

        static Mesh Prop(string name, float cell, Action<Sculpt> shape, bool sweet) => Prop(name, cell, c =>
        {
            shape(c);
            return c;
        });
    }
}
