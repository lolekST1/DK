using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>
    /// The second batch of clay: the creatures that come for a particular room, the company a
    /// knight keeps, and the furniture of the newer rooms. Same rules as the first batch.
    /// </summary>
    public static partial class Models
    {
        // Both enums are in the same order as their stretch of ModelKind.
        // A turncoat goes on looking like what they were.
        public static ModelKind Of(CreatureKind kind, HeroKind was) => kind == CreatureKind.Turncoat ? Of(was) : ModelKind.Beetle + (int)kind;

        public static ModelKind Of(HeroKind kind) => ModelKind.Knight + (int)kind;

        /// <summary>Whoever was talked round up there still looks like what it is.</summary>
        public static ModelKind Of(HeroRecord who) => who.HasPast ? ModelKind.Beetle + (int)who.Past : Of(who.Kind);

        /// <summary>A sleeve, a forearm and a fist, hanging from the shoulder.</summary>
        static Sculpt Arm(float s, Color sleeve, Color hand, float thick = 0.032f) => new Sculpt().Soft(0.02f)
            .Paint(sleeve.r, sleeve.g, sleeve.b, 0.25f).Limb(0f, 0f, 0f, 0.03f * s, -0.11f, 0.01f, thick * 1.1f, thick)
            .Limb(0.03f * s, -0.11f, 0.01f, 0.015f * s, -0.20f, 0.06f, thick, thick * 1.15f)
            .Paint(hand.r, hand.g, hand.b, 0.3f).Ball(0.012f * s, -0.218f, 0.072f, thick * 0.95f);

        static Sculpt Leg(Color cloth, Color boot, float length, float thick = 0.04f) => new Sculpt().Soft(0.02f)
            .Paint(cloth.r, cloth.g, cloth.b, 0.2f).Limb(0f, 0f, 0f, 0f, -length + 0.05f, 0f, thick, thick * 0.75f)
            .Paint(boot.r, boot.g, boot.b, 0.3f).Ball(0f, -length + 0.032f, 0.025f, thick * 0.95f, 0.032f, thick * 1.65f);

        // ---------------------------------------------------------------- the dungeon's own

        static Figure Scribe()
        {
            var robe = new Color(0.34f, 0.17f, 0.46f);
            var skin = new Color(0.70f, 0.74f, 0.58f);
            var boot = new Color(0.20f, 0.13f, 0.10f);
            return new Figure
            {
                Height = 0.72f,
                Body = P("ScribeBody", 0.018f, 0f, 0.25f, 0f, new Sculpt().Soft(0.03f)
                    .Paint(robe.r, robe.g, robe.b, 0.2f).Limb(0f, -0.13f, 0f, 0f, 0.17f, -0.01f, 0.135f, 0.080f)
                    .Balls(0.085f, 0.17f, -0.01f, 0.045f, 0.04f, 0.045f)
                    .Soft(0.006f).Paint(0.86f, 0.64f, 0.24f, 1.7f).Box(0f, -0.205f, 0f, 0.135f, 0.012f, 0.135f, 0.012f)
                    .Paint(0.90f, 0.84f, 0.66f, 0.3f).Box(0f, 0.02f, 0.112f, 0.032f, 0.15f, 0.010f, 0.006f, -8f)
                    .Paint(0.30f, 0.17f, 0.08f, 0.3f).Limb(-0.11f, 0.0f, 0.03f, 0.11f, 0.0f, 0.03f, 0.018f, 0.018f)
                    .Paint(0.62f, 0.20f, 0.14f, 0.4f).Box(0.12f, -0.035f, 0.05f, 0.022f, 0.045f, 0.036f, 0.006f)),
                Head = P("ScribeHead", 0.0155f, 0f, 0.47f, 0.02f, new Sculpt().Soft(0.03f)
                    .Paint(robe.r * 0.85f, robe.g * 0.85f, robe.b * 0.85f, 0.2f).Ball(0f, 0.075f, -0.025f, 0.098f, 0.105f, 0.095f)
                    .Limb(0f, 0.13f, -0.06f, 0f, 0.15f, -0.17f, 0.055f, 0.012f)
                    .Soft(0.012f).Paint(skin.r, skin.g, skin.b, 0.35f).Ball(0f, 0.055f, 0.04f, 0.072f, 0.075f, 0.055f)
                    .Limb(0f, 0.055f, 0.08f, 0f, 0.015f, 0.145f, 0.020f, 0.012f)
                    .Soft(0.004f).Paint(0.90f, 0.88f, 0.82f, 0.1f).Limb(0f, 0.0f, 0.075f, 0f, -0.11f, 0.085f, 0.036f, 0.008f)
                    .Paint(0.80f, 0.60f, 0.24f, 1.8f).Balls(0.034f, 0.075f, 0.087f, 0.031f, 0.031f, 0.012f)
                    .Paint(0.45f, 0.95f, 1f, 0.95f, 2.2f).Balls(0.034f, 0.075f, 0.097f, 0.023f, 0.023f, 0.009f)),
                // An open book, held up to read.
                ArmL = P("ScribeArmL", 0.0145f, -0.095f, 0.42f, 0f, Arm(-1f, robe, skin).Soft(0.004f)
                    .Paint(0.45f, 0.10f, 0.10f, 0.4f).Box(0.02f, -0.195f, 0.135f, 0.085f, 0.010f, 0.062f, 0.005f, -28f)
                    .Paint(0.94f, 0.90f, 0.76f, 0.3f, 0.12f).Box(-0.02f, -0.178f, 0.138f, 0.036f, 0.011f, 0.054f, 0.005f, -28f, 0f, 10f)
                    .Box(0.06f, -0.178f, 0.138f, 0.036f, 0.011f, 0.054f, 0.005f, -28f, 0f, -10f)),
                ArmR = P("ScribeArmR", 0.0145f, 0.095f, 0.42f, 0f, Arm(1f, robe, skin).Soft(0.003f)
                    .Paint(0.94f, 0.94f, 0.98f, 0.3f).Limb(0.012f, -0.225f, 0.09f, 0.05f, -0.06f, 0.10f, 0.007f, 0.018f)),
                LegL = P("ScribeLegL", 0.015f, -0.05f, 0.13f, 0f, Leg(robe, boot, 0.13f, 0.034f)),
                LegR = P("ScribeLegR", 0.015f, 0.05f, 0.13f, 0f, Leg(robe, boot, 0.13f, 0.034f)),
            };
        }

        static Figure Tinker()
        {
            var skin = new Color(0.66f, 0.42f, 0.24f);
            var shirt = new Color(0.32f, 0.36f, 0.40f);
            var boot = new Color(0.22f, 0.14f, 0.09f);
            return new Figure
            {
                Height = 0.66f,
                Body = P("TinkerBody", 0.018f, 0f, 0.22f, 0f, new Sculpt().Soft(0.04f)
                    .Paint(shirt.r, shirt.g, shirt.b, 0.2f).Limb(0f, 0.02f, 0f, 0f, 0.15f, 0f, 0.115f, 0.105f)
                    .Balls(0.11f, 0.16f, 0f, 0.055f, 0.05f, 0.055f)
                    .Soft(0.010f).Paint(0.46f, 0.26f, 0.12f, 0.35f).Box(0f, 0.05f, 0.095f, 0.080f, 0.115f, 0.030f, 0.020f)
                    .Paint(0.26f, 0.15f, 0.08f, 0.3f).Box(0f, 0.01f, 0f, 0.125f, 0.018f, 0.122f, 0.014f)
                    .Paint(0.85f, 0.62f, 0.24f, 1.8f).Box(0f, 0.01f, 0.128f, 0.022f, 0.022f, 0.008f, 0.004f)
                    .Balls(0.055f, 0.135f, 0.122f, 0.012f, 0.012f, 0.008f)
                    .Paint(0.62f, 0.64f, 0.70f, 1.8f).Limb(0.095f, 0.02f, 0.095f, 0.105f, -0.075f, 0.10f, 0.010f, 0.010f)
                    .Limb(0.105f, -0.075f, 0.10f, 0.125f, -0.10f, 0.105f, 0.016f, 0.006f)),
                Head = P("TinkerHead", 0.0155f, 0f, 0.44f, 0.015f, new Sculpt().Soft(0.03f)
                    .Paint(skin.r, skin.g, skin.b, 0.35f).Ball(0f, 0.05f, 0.01f, 0.095f, 0.085f, 0.09f).Ball(0f, 0.01f, 0.05f, 0.07f, 0.04f, 0.055f)
                    .Limbs(0.085f, 0.055f, 0f, 0.20f, 0.10f, -0.03f, 0.034f, 0.006f)
                    .Limb(0f, 0.04f, 0.09f, 0f, 0.025f, 0.135f, 0.026f, 0.022f)
                    .Soft(0.006f).Paint(0.28f, 0.16f, 0.09f, 0.3f).Ball(0f, 0.095f, -0.01f, 0.092f, 0.058f, 0.088f)
                    .Paint(0.80f, 0.56f, 0.22f, 1.8f).Balls(0.042f, 0.078f, 0.088f, 0.037f, 0.037f, 0.022f)
                    .Paint(1f, 0.55f, 0.12f, 0.95f, 2.6f).Balls(0.042f, 0.078f, 0.107f, 0.026f, 0.026f, 0.010f)
                    .Paint(0.92f, 0.86f, 0.66f, 0.5f).Limbs(0.03f, -0.015f, 0.09f, 0.036f, 0.025f, 0.105f, 0.010f, 0.003f)),
                ArmL = P("TinkerArmL", 0.015f, -0.13f, 0.39f, 0f, Arm(-1f, shirt, skin, 0.036f)),
                ArmR = P("TinkerArmR", 0.015f, 0.13f, 0.39f, 0f, Arm(1f, shirt, skin, 0.036f).Soft(0.004f)
                    .Paint(0.42f, 0.25f, 0.12f).Limb(0.012f, -0.225f, 0.0f, 0.012f, -0.215f, 0.24f, 0.014f, 0.014f)
                    .Paint(0.56f, 0.58f, 0.64f, 1.85f).Box(0.012f, -0.215f, 0.25f, 0.032f, 0.066f, 0.034f, 0.010f)),
                LegL = P("TinkerLegL", 0.015f, -0.06f, 0.19f, 0f, Leg(new Color(0.28f, 0.22f, 0.18f), boot, 0.19f, 0.048f)),
                LegR = P("TinkerLegR", 0.015f, 0.06f, 0.19f, 0f, Leg(new Color(0.28f, 0.22f, 0.18f), boot, 0.19f, 0.048f)),
            };
        }

        static Figure Bones()
        {
            Sculpt Bone(Sculpt clay) => clay.Paint(0.86f, 0.81f, 0.66f, 0.45f);

            Sculpt Chest()
            {
                var clay = Bone(new Sculpt().Soft(0.010f)).Limb(0f, -0.05f, -0.03f, 0f, 0.26f, -0.03f, 0.024f, 0.022f)
                    .Ball(0f, -0.045f, 0f, 0.085f, 0.036f, 0.05f).Limb(-0.115f, 0.245f, -0.01f, 0.115f, 0.245f, -0.01f, 0.020f, 0.020f);
                for (int i = 0; i < 4; i++)
                {
                    float y = 0.215f - i * 0.048f, w = 0.092f - i * 0.010f;
                    clay.Limbs(0.012f, y + 0.012f, -0.04f, w, y, 0.005f, 0.012f, 0.013f).Limbs(w, y, 0.005f, 0.018f, y - 0.02f, 0.068f, 0.013f, 0.010f);
                }

                return clay.Limb(0f, 0.215f, 0.066f, 0f, 0.06f, 0.066f, 0.014f, 0.010f)
                    .Soft(0.006f).Paint(0.34f, 0.10f, 0.08f, 0.2f).Box(0f, -0.09f, 0.02f, 0.075f, 0.062f, 0.045f, 0.012f)
                    .Paint(0.38f, 0.28f, 0.20f, 1.4f).Balls(0.13f, 0.255f, -0.01f, 0.056f, 0.036f, 0.056f)
                    .Paint(0.20f, 0.95f, 0.75f, 0.9f, 2.6f).Ball(0f, 0.13f, 0.0f, 0.026f);
            }

            Sculpt Limbo(float s) => Bone(new Sculpt().Soft(0.008f)).Limb(0f, 0f, 0f, 0.03f * s, -0.12f, 0.005f, 0.018f, 0.016f)
                .Ball(0.03f * s, -0.12f, 0.005f, 0.023f).Limb(0.03f * s, -0.12f, 0.005f, 0.018f * s, -0.225f, 0.065f, 0.016f, 0.014f)
                .Ball(0.016f * s, -0.24f, 0.075f, 0.027f);

            Sculpt Shin() => Bone(new Sculpt().Soft(0.008f)).Limb(0f, 0f, 0f, 0f, -0.12f, 0.01f, 0.021f, 0.017f)
                .Ball(0f, -0.125f, 0.012f, 0.026f).Limb(0f, -0.13f, 0.01f, 0f, -0.235f, -0.005f, 0.017f, 0.015f)
                .Ball(0f, -0.255f, 0.028f, 0.027f, 0.018f, 0.058f);

            return new Figure
            {
                Height = 0.86f,
                Body = P("BonesBody", 0.0145f, 0f, 0.32f, 0f, Chest()),
                Head = P("BonesHead", 0.015f, 0f, 0.62f, 0f, Bone(new Sculpt().Soft(0.02f))
                    .Ball(0f, 0.085f, 0f, 0.080f, 0.082f, 0.088f).Ball(0f, 0.025f, 0.04f, 0.050f, 0.038f, 0.045f)
                    .Soft(0.005f).Paint(0.04f, 0.03f, 0.03f, 0.1f).Balls(0.033f, 0.078f, 0.070f, 0.024f, 0.022f, 0.022f)
                    .Ball(0f, 0.045f, 0.084f, 0.010f, 0.014f, 0.010f).Box(0f, 0.012f, 0.082f, 0.030f, 0.005f, 0.008f, 0.002f)
                    .Paint(0.20f, 0.95f, 0.75f, 0.9f, 4f).Balls(0.033f, 0.078f, 0.088f, 0.0095f, 0.0095f, 0.008f)
                    .Paint(0.40f, 0.31f, 0.24f, 1.5f).Ball(0f, 0.125f, -0.008f, 0.092f, 0.062f, 0.098f)
                    .Limb(0f, 0.12f, 0.085f, 0f, 0.045f, 0.098f, 0.012f, 0.007f).Limb(0f, 0.17f, 0f, 0f, 0.25f, 0f, 0.018f, 0.003f)),
                ArmL = P("BonesArmL", 0.0145f, -0.135f, 0.565f, 0f, Limbo(-1f).Soft(0.006f)
                    .Paint(0.36f, 0.22f, 0.12f, 0.3f).Ball(-0.045f, -0.225f, 0.10f, 0.020f, 0.125f, 0.115f)
                    .Paint(0.46f, 0.36f, 0.28f, 1.6f).Ball(-0.062f, -0.225f, 0.10f, 0.022f, 0.040f, 0.040f)
                    .Box(-0.055f, -0.225f, 0.10f, 0.012f, 0.122f, 0.012f, 0.004f).Box(-0.055f, -0.225f, 0.10f, 0.012f, 0.012f, 0.112f, 0.004f)),
                ArmR = P("BonesArmR", 0.0145f, 0.135f, 0.565f, 0f, Limbo(1f).Soft(0.003f)
                    .Paint(0.28f, 0.16f, 0.09f).Limb(0.016f, -0.24f, 0.01f, 0.016f, -0.24f, 0.13f, 0.014f, 0.014f)
                    .Paint(0.52f, 0.40f, 0.30f, 1.6f).Box(0.016f, -0.24f, 0.135f, 0.012f, 0.052f, 0.012f, 0.004f)
                    .Paint(0.62f, 0.56f, 0.50f, 1.75f).Box(0.016f, -0.24f, 0.29f, 0.010f, 0.026f, 0.15f, 0.005f)
                    .Limb(0.016f, -0.24f, 0.44f, 0.016f, -0.225f, 0.49f, 0.018f, 0.003f)),
                LegL = P("BonesLegL", 0.0145f, -0.055f, 0.28f, 0f, Shin()),
                LegR = P("BonesLegR", 0.0145f, 0.055f, 0.28f, 0f, Shin()),
            };
        }

        static Figure Drake()
        {
            Sculpt Claw(float s) => new Sculpt().Soft(0.016f).Paint(0.62f, 0.14f, 0.09f, 0.7f)
                .Limb(0f, 0f, 0f, 0.035f * s, -0.075f, 0.05f, 0.034f, 0.024f).Limb(0.035f * s, -0.075f, 0.05f, 0.02f * s, -0.105f, 0.12f, 0.024f, 0.022f)
                .Soft(0.004f).Paint(0.95f, 0.86f, 0.62f, 0.7f).Limb(0.02f * s, -0.11f, 0.125f, 0.02f * s, -0.135f, 0.165f, 0.011f, 0.002f)
                .Limb(0.04f * s, -0.105f, 0.12f, 0.055f * s, -0.13f, 0.155f, 0.010f, 0.002f).Limb(0f, -0.105f, 0.125f, -0.012f * s, -0.13f, 0.16f, 0.010f, 0.002f);

            Sculpt Haunch(float s) => new Sculpt().Soft(0.03f).Paint(0.62f, 0.14f, 0.09f, 0.7f)
                .Limb(0f, 0f, 0f, 0.02f * s, -0.10f, 0.05f, 0.078f, 0.042f).Limb(0.02f * s, -0.10f, 0.05f, 0.015f * s, -0.19f, -0.005f, 0.040f, 0.030f)
                .Ball(0.015f * s, -0.215f, 0.035f, 0.045f, 0.028f, 0.075f)
                .Soft(0.004f).Paint(0.95f, 0.86f, 0.62f, 0.7f).Limb(0.04f * s, -0.22f, 0.10f, 0.045f * s, -0.235f, 0.14f, 0.012f, 0.003f)
                .Limb(-0.005f * s, -0.22f, 0.10f, -0.01f * s, -0.235f, 0.14f, 0.012f, 0.003f);

            var body = new Sculpt().Soft(0.05f).Paint(0.62f, 0.14f, 0.09f, 0.7f)
                .Limb(0f, 0f, -0.05f, 0f, 0.16f, 0.06f, 0.125f, 0.095f).Limb(0f, 0.16f, 0.06f, 0f, 0.27f, 0.10f, 0.070f, 0.055f)
                .Limb(0f, -0.02f, -0.13f, 0f, -0.14f, -0.32f, 0.080f, 0.042f).Limb(0f, -0.14f, -0.32f, 0.05f, -0.10f, -0.48f, 0.042f, 0.012f)
                .Soft(0.02f).Paint(0.93f, 0.66f, 0.30f, 0.6f).Ball(0f, 0.05f, 0.055f, 0.080f, 0.125f, 0.080f)
                .Soft(0.005f).Paint(0.24f, 0.07f, 0.08f, 0.6f);
            for (int i = 0; i < 6; i++)
            {
                float t = i / 5f;
                body.Limb(0f, 0.24f - t * 0.27f, 0.045f - t * 0.24f, 0f, 0.31f - t * 0.27f, -0.02f - t * 0.26f, 0.022f, 0.003f);
            }

            // Folded, so the wings read from above without hiding who is next to it.
            foreach (float s in new[] { -1f, 1f })
                body.Paint(0.40f, 0.08f, 0.08f, 0.5f).Limb(0.08f * s, 0.16f, -0.02f, 0.26f * s, 0.34f, -0.10f, 0.022f, 0.013f)
                    .Limb(0.26f * s, 0.34f, -0.10f, 0.27f * s, 0.05f, -0.30f, 0.013f, 0.004f)
                    .Paint(0.78f, 0.26f, 0.12f, 0.6f, 0.08f).Box(0.185f * s, 0.18f, -0.13f, 0.024f, 0.145f, 0.10f, 0.012f, 24f, 28f * s, -22f * s);

            return new Figure
            {
                Height = 0.72f,
                Body = P("DrakeBody", 0.021f, 0f, 0.29f, 0f, body),
                Head = P("DrakeHead", 0.0165f, 0f, 0.56f, 0.12f, new Sculpt().Soft(0.03f)
                    .Paint(0.66f, 0.15f, 0.09f, 0.7f).Ball(0f, 0.03f, 0.02f, 0.078f, 0.070f, 0.085f).Limb(0f, 0.015f, 0.07f, 0f, -0.005f, 0.18f, 0.052f, 0.036f)
                    .Balls(0.045f, 0.075f, 0.055f, 0.022f, 0.016f, 0.03f)
                    .Soft(0.008f).Paint(0.88f, 0.78f, 0.56f, 0.7f).Limbs(0.045f, 0.075f, -0.02f, 0.085f, 0.165f, -0.13f, 0.022f, 0.004f)
                    .Limbs(0.022f, -0.02f, 0.185f, 0.024f, -0.055f, 0.19f, 0.008f, 0.002f)
                    .Paint(0.10f, 0.02f, 0.02f, 0.1f).Balls(0.018f, 0.022f, 0.208f, 0.008f, 0.007f, 0.008f)
                    .Paint(1f, 0.78f, 0.12f, 0.9f, 4f).Balls(0.056f, 0.052f, 0.075f, 0.014f, 0.015f, 0.018f)
                    .Paint(1f, 0.38f, 0.05f, 0.5f, 2.5f).Ball(0f, -0.022f, 0.20f, 0.018f, 0.008f, 0.018f)),
                ArmL = P("DrakeArmL", 0.0145f, -0.09f, 0.43f, 0.08f, Claw(-1f)),
                ArmR = P("DrakeArmR", 0.0145f, 0.09f, 0.43f, 0.08f, Claw(1f)),
                LegL = P("DrakeLegL", 0.017f, -0.10f, 0.24f, -0.03f, Haunch(-1f)),
                LegR = P("DrakeLegR", 0.017f, 0.10f, 0.24f, -0.03f, Haunch(1f)),
            };
        }

        static Figure Wraith()
        {
            Sculpt Sleeve(float s) => new Sculpt().Soft(0.02f).Paint(0.20f, 0.36f, 0.42f, 0.3f, 0.10f)
                .Limb(0f, 0f, 0f, 0.04f * s, -0.12f, 0.05f, 0.036f, 0.050f).Limb(0.04f * s, -0.12f, 0.05f, 0.05f * s, -0.24f, 0.04f, 0.036f, 0.004f)
                .Soft(0.006f).Paint(0.72f, 0.95f, 0.95f, 0.6f, 0.9f).Limb(0.04f * s, -0.12f, 0.06f, 0.03f * s, -0.17f, 0.13f, 0.018f, 0.016f)
                .Limb(0.03f * s, -0.17f, 0.13f, 0.03f * s, -0.23f, 0.18f, 0.009f, 0.002f).Limb(0.045f * s, -0.165f, 0.13f, 0.065f * s, -0.22f, 0.175f, 0.009f, 0.002f)
                .Limb(0.015f * s, -0.165f, 0.13f, -0.005f * s, -0.225f, 0.17f, 0.009f, 0.002f);

            var shroud = new Sculpt().Soft(0.03f).Paint(0.17f, 0.31f, 0.37f, 0.3f, 0.12f)
                .Limb(0f, 0.20f, 0f, 0f, 0f, -0.02f, 0.095f, 0.115f).Balls(0.10f, 0.215f, 0f, 0.05f, 0.045f, 0.05f);
            // The hem has gone to rags, and there is nothing under it.
            for (int i = 0; i < 9; i++)
            {
                var d = Quaternion.Euler(0f, i * 40f, 0f) * Vector3.forward;
                float drop = -0.17f - 0.11f * DetailTextures.Hash(i, 3, 17);
                shroud.Limb(d.x * 0.075f, 0.01f, d.z * 0.075f - 0.02f, d.x * 0.115f, drop, d.z * 0.115f - 0.07f, 0.045f, 0.004f);
            }

            return new Figure
            {
                Height = 0.90f,
                Body = P("WraithBody", 0.018f, 0f, 0.40f, 0f, shroud.Soft(0.005f)
                    .Paint(0.62f, 0.72f, 0.74f, 1.7f).Limbs(0.012f, 0.13f, 0.095f, 0.095f, 0.21f, 0.055f, 0.008f, 0.008f)
                    .Paint(0.55f, 1f, 0.95f, 0.9f, 3f).Ball(0f, 0.12f, 0.10f, 0.018f, 0.024f, 0.012f)),
                Head = P("WraithHead", 0.0155f, 0f, 0.66f, 0f, new Sculpt().Soft(0.03f)
                    .Paint(0.17f, 0.31f, 0.37f, 0.3f, 0.12f).Ball(0f, 0.07f, -0.015f, 0.095f, 0.110f, 0.098f).Limb(0f, 0.14f, -0.05f, 0f, 0.17f, -0.17f, 0.05f, 0.006f)
                    .Soft(0.008f).Paint(0.01f, 0.02f, 0.03f, 0.05f).Ball(0f, 0.055f, 0.05f, 0.062f, 0.078f, 0.045f)
                    .Paint(0.55f, 1f, 0.95f, 0.9f, 5f).Limbs(0.018f, 0.068f, 0.090f, 0.042f, 0.082f, 0.080f, 0.010f, 0.006f)),
                ArmL = P("WraithArmL", 0.0145f, -0.125f, 0.61f, 0f, Sleeve(-1f)),
                ArmR = P("WraithArmR", 0.0145f, 0.125f, 0.61f, 0f, Sleeve(1f)),
            };
        }

        // ---------------------------------------------------------------- the company a knight keeps

        static readonly Color Skin = new Color(0.80f, 0.58f, 0.44f);
        static readonly Color Leather = new Color(0.34f, 0.20f, 0.11f);

        static Figure Archer()
        {
            var green = new Color(0.17f, 0.36f, 0.16f);
            var bow = Arm(-1f, green, Skin).Soft(0.004f).Paint(0.52f, 0.30f, 0.13f, 0.5f);
            // The bow stands upright in the fist; the curve is three straight pieces a side.
            foreach (float s in new[] { -1f, 1f })
                bow.Limb(-0.012f, -0.218f, 0.115f, -0.012f, -0.218f + 0.11f * s, 0.105f, 0.013f, 0.011f)
                   .Limb(-0.012f, -0.218f + 0.11f * s, 0.105f, -0.012f, -0.218f + 0.21f * s, 0.045f, 0.011f, 0.007f)
                   .Limb(-0.012f, -0.218f + 0.21f * s, 0.045f, -0.012f, -0.218f + 0.235f * s, 0.055f, 0.007f, 0.005f);
            bow.Paint(0.92f, 0.90f, 0.82f, 0.2f).Limb(-0.012f, -0.42f, 0.048f, -0.012f, -0.016f, 0.048f, 0.0045f, 0.0045f);

            var body = new Sculpt().Soft(0.03f)
                .Paint(green.r, green.g, green.b, 0.2f).Limb(0f, 0.02f, 0f, 0f, 0.21f, 0f, 0.092f, 0.094f).Box(0f, -0.055f, 0f, 0.10f, 0.055f, 0.088f, 0.03f)
                .Soft(0.008f).Paint(Leather.r, Leather.g, Leather.b, 0.35f).Box(0f, 0.01f, 0f, 0.104f, 0.018f, 0.102f, 0.012f)
                .Limb(-0.085f, 0.23f, 0.05f, 0.085f, 0.04f, 0.085f, 0.016f, 0.016f)
                .Limb(0.05f, 0.05f, -0.12f, -0.05f, 0.24f, -0.13f, 0.045f, 0.045f);
            for (int i = 0; i < 4; i++)
                body.Soft(0.002f).Paint(0.90f, 0.16f + 0.2f * (i % 2), 0.12f, 0.2f)
                    .Limb(-0.045f + 0.012f * i, 0.25f, -0.15f + 0.014f * (i % 2 * 2), -0.075f + 0.012f * i, 0.33f, -0.15f + 0.014f * (i % 2 * 2), 0.007f, 0.012f);

            return new Figure
            {
                Height = 0.82f,
                Body = P("ArcherBody", 0.017f, 0f, 0.30f, 0f, body),
                Head = P("ArcherHead", 0.0155f, 0f, 0.56f, 0.005f, new Sculpt().Soft(0.012f)
                    .Paint(Skin.r, Skin.g, Skin.b).Ball(0f, 0.07f, 0.02f, 0.070f, 0.080f, 0.072f).Ball(0f, 0.06f, 0.092f, 0.014f, 0.018f, 0.016f)
                    .Soft(0.025f).Paint(green.r * 0.8f, green.g * 0.8f, green.b * 0.8f, 0.2f).Ball(0f, 0.095f, -0.025f, 0.090f, 0.090f, 0.085f)
                    .Limb(0f, 0.13f, 0.05f, 0f, 0.125f, 0.13f, 0.045f, 0.010f).Ball(0f, 0f, -0.01f, 0.085f, 0.035f, 0.080f)
                    .Soft(0.003f).Paint(0.86f, 0.14f, 0.10f, 0.2f).Limb(0.07f, 0.13f, -0.01f, 0.10f, 0.24f, -0.11f, 0.013f, 0.005f)
                    .Paint(0.06f, 0.05f, 0.05f, 0.6f).Balls(0.026f, 0.076f, 0.085f, 0.009f, 0.010f, 0.008f)),
                ArmL = P("ArcherArmL", 0.0135f, -0.108f, 0.50f, 0f, bow),
                ArmR = P("ArcherArmR", 0.015f, 0.108f, 0.50f, 0f, Arm(1f, green, Skin)),
                LegL = P("ArcherLegL", 0.016f, -0.052f, 0.27f, 0f, Leg(new Color(0.36f, 0.27f, 0.17f), Leather, 0.27f)),
                LegR = P("ArcherLegR", 0.016f, 0.052f, 0.27f, 0f, Leg(new Color(0.36f, 0.27f, 0.17f), Leather, 0.27f)),
            };
        }

        static Figure Priest()
        {
            var robe = new Color(0.90f, 0.87f, 0.78f);
            return new Figure
            {
                Height = 0.86f,
                Body = P("PriestBody", 0.018f, 0f, 0.30f, 0f, new Sculpt().Soft(0.03f)
                    .Paint(robe.r, robe.g, robe.b, 0.2f).Limb(0f, -0.13f, 0f, 0f, 0.20f, 0f, 0.142f, 0.098f).Balls(0.10f, 0.20f, 0f, 0.05f, 0.045f, 0.05f)
                    .Soft(0.006f).Paint(0.92f, 0.70f, 0.24f, 1.7f).Box(0f, -0.235f, 0f, 0.142f, 0.013f, 0.142f, 0.013f)
                    .Paint(0.66f, 0.08f, 0.10f, 0.25f).Box(-0.045f, 0.03f, 0.112f, 0.020f, 0.185f, 0.014f, 0.006f, -7f).Box(0.045f, 0.03f, 0.112f, 0.020f, 0.185f, 0.014f, 0.006f, -7f)
                    .Paint(0.92f, 0.70f, 0.24f, 1.8f, 0.1f).Ball(0f, 0.10f, 0.112f, 0.024f, 0.024f, 0.010f)),
                Head = P("PriestHead", 0.0155f, 0f, 0.55f, 0f, new Sculpt().Soft(0.012f)
                    .Paint(Skin.r, Skin.g, Skin.b).Ball(0f, 0.07f, 0.01f, 0.074f, 0.084f, 0.076f).Ball(0f, 0.06f, 0.088f, 0.014f, 0.018f, 0.016f)
                    .Paint(0.52f, 0.34f, 0.18f, 0.2f).Ball(0f, 0.065f, -0.03f, 0.082f, 0.060f, 0.062f)
                    .Soft(0.004f).Paint(robe.r, robe.g, robe.b, 0.3f).Limb(0f, 0.135f, 0f, 0f, 0.195f, 0f, 0.070f, 0.052f).Limb(0f, 0.19f, 0f, 0f, 0.25f, 0f, 0.050f, 0.010f)
                    .Paint(0.92f, 0.70f, 0.24f, 1.8f).Box(0f, 0.125f, 0f, 0.076f, 0.012f, 0.076f, 0.012f)
                    .Box(0f, 0.18f, 0.062f, 0.008f, 0.035f, 0.008f, 0.003f).Box(0f, 0.19f, 0.062f, 0.024f, 0.008f, 0.008f, 0.003f)
                    .Paint(0.06f, 0.05f, 0.05f, 0.6f).Balls(0.027f, 0.074f, 0.080f, 0.009f, 0.010f, 0.008f)),
                ArmL = P("PriestArmL", 0.0145f, -0.115f, 0.50f, 0f, Arm(-1f, robe, Skin, 0.035f).Soft(0.003f)
                    .Paint(0.42f, 0.10f, 0.08f, 0.4f).Box(-0.025f, -0.205f, 0.115f, 0.020f, 0.058f, 0.044f, 0.006f)
                    .Paint(0.92f, 0.70f, 0.24f, 1.8f).Box(-0.046f, -0.205f, 0.115f, 0.004f, 0.030f, 0.008f, 0.002f).Box(-0.046f, -0.195f, 0.115f, 0.004f, 0.008f, 0.022f, 0.002f)),
                ArmR = P("PriestArmR", 0.0145f, 0.115f, 0.50f, 0f, Arm(1f, robe, Skin, 0.035f).Soft(0.004f)
                    .Paint(0.46f, 0.28f, 0.14f).Limb(0.012f, -0.225f, 0f, 0.012f, -0.205f, 0.30f, 0.013f, 0.013f)
                    .Paint(0.92f, 0.70f, 0.24f, 1.85f).Ball(0.012f, -0.20f, 0.33f, 0.046f)
                    .Paint(1f, 0.90f, 0.55f, 0.9f, 2.6f).Ball(0.012f, -0.20f, 0.33f, 0.050f, 0.018f, 0.050f)),
                LegL = P("PriestLegL", 0.015f, -0.052f, 0.15f, 0f, Leg(robe, Leather, 0.15f, 0.036f)),
                LegR = P("PriestLegR", 0.015f, 0.052f, 0.15f, 0f, Leg(robe, Leather, 0.15f, 0.036f)),
            };
        }

        static Figure Wizard()
        {
            var robe = new Color(0.12f, 0.20f, 0.62f);
            return new Figure
            {
                Height = 0.96f,
                Body = P("WizardBody", 0.018f, 0f, 0.29f, 0f, new Sculpt().Soft(0.03f)
                    .Paint(robe.r, robe.g, robe.b, 0.3f).Limb(0f, -0.13f, 0f, 0f, 0.20f, 0f, 0.142f, 0.088f).Balls(0.09f, 0.20f, 0f, 0.048f, 0.042f, 0.048f)
                    .Soft(0.005f).Paint(0.80f, 0.84f, 0.95f, 1.7f).Box(0f, -0.23f, 0f, 0.142f, 0.012f, 0.142f, 0.012f).Box(0f, 0.01f, 0f, 0.118f, 0.014f, 0.116f, 0.012f)
                    .Paint(1f, 0.86f, 0.36f, 0.8f, 0.8f).Ball(-0.055f, -0.09f, 0.118f, 0.014f, 0.014f, 0.010f).Ball(0.05f, -0.13f, 0.124f, 0.017f, 0.017f, 0.010f).Ball(0.045f, 0.08f, 0.092f, 0.011f, 0.011f, 0.008f)),
                Head = P("WizardHead", 0.0155f, 0f, 0.54f, 0f, new Sculpt().Soft(0.012f)
                    .Paint(Skin.r, Skin.g, Skin.b).Ball(0f, 0.07f, 0.01f, 0.070f, 0.080f, 0.074f).Limb(0f, 0.065f, 0.075f, 0f, 0.05f, 0.11f, 0.018f, 0.015f)
                    .Soft(0.02f).Paint(0.88f, 0.88f, 0.90f, 0.2f).Ball(0f, 0.02f, 0.045f, 0.056f, 0.046f, 0.042f).Limb(0f, 0.0f, 0.07f, 0f, -0.17f, 0.095f, 0.045f, 0.008f)
                    .Soft(0.012f).Paint(robe.r, robe.g, robe.b, 0.3f).Ball(0f, 0.115f, 0f, 0.142f, 0.016f, 0.142f)
                    .Limb(0f, 0.12f, 0f, 0f, 0.24f, -0.01f, 0.078f, 0.040f).Limb(0f, 0.24f, -0.01f, 0.03f, 0.36f, -0.07f, 0.040f, 0.006f)
                    .Soft(0.003f).Paint(0.80f, 0.84f, 0.95f, 1.7f).Box(0f, 0.138f, 0f, 0.078f, 0.012f, 0.078f, 0.012f)
                    .Paint(0.45f, 0.75f, 1f, 0.9f, 2f).Balls(0.026f, 0.082f, 0.078f, 0.009f, 0.009f, 0.008f)),
                ArmL = P("WizardArmL", 0.0145f, -0.105f, 0.49f, 0f, Arm(-1f, robe, Skin, 0.036f)),
                ArmR = P("WizardArmR", 0.0145f, 0.105f, 0.49f, 0f, Arm(1f, robe, Skin, 0.036f).Soft(0.004f)
                    .Paint(0.40f, 0.24f, 0.12f).Limb(0.03f, -0.46f, 0.08f, 0.03f, 0.20f, 0.10f, 0.015f, 0.014f)
                    .Limb(0.03f, 0.20f, 0.10f, 0.075f, 0.26f, 0.10f, 0.014f, 0.007f).Limb(0.03f, 0.20f, 0.10f, -0.015f, 0.26f, 0.10f, 0.014f, 0.007f)
                    .Paint(0.35f, 0.70f, 1f, 0.95f, 3.4f).Ball(0.03f, 0.262f, 0.10f, 0.036f)),
                LegL = P("WizardLegL", 0.015f, -0.05f, 0.15f, 0f, Leg(robe, Leather, 0.15f, 0.036f)),
                LegR = P("WizardLegR", 0.015f, 0.05f, 0.15f, 0f, Leg(robe, Leather, 0.15f, 0.036f)),
            };
        }

        static Figure Sapper()
        {
            var coat = new Color(0.60f, 0.36f, 0.13f);
            return new Figure
            {
                Height = 0.70f,
                Body = P("SapperBody", 0.019f, 0f, 0.24f, 0f, new Sculpt().Soft(0.035f)
                    .Paint(coat.r, coat.g, coat.b, 0.25f).Limb(0f, 0.02f, 0f, 0f, 0.16f, 0f, 0.125f, 0.120f).Balls(0.125f, 0.17f, 0f, 0.058f, 0.052f, 0.058f)
                    .Soft(0.006f).Paint(Leather.r, Leather.g, Leather.b, 0.35f).Box(0f, 0.01f, 0f, 0.134f, 0.022f, 0.132f, 0.014f)
                    .Limbs(0.075f, 0.23f, 0.05f, 0.075f, 0.02f, 0.115f, 0.015f, 0.015f)
                    // A keg of powder with a lit fuse, which is all anybody needs to know about it.
                    .Paint(0.44f, 0.25f, 0.11f, 0.35f).Limb(0f, 0.02f, -0.18f, 0f, 0.20f, -0.18f, 0.088f, 0.088f)
                    .Paint(0.40f, 0.41f, 0.46f, 1.7f).Box(0f, 0.045f, -0.18f, 0.094f, 0.012f, 0.094f, 0.09f).Box(0f, 0.175f, -0.18f, 0.094f, 0.012f, 0.094f, 0.09f)
                    .Paint(0.85f, 0.80f, 0.66f, 0.2f).Limb(0f, 0.27f, -0.18f, 0.03f, 0.34f, -0.19f, 0.008f, 0.006f)
                    .Paint(1f, 0.55f, 0.12f, 0.5f, 5f).Ball(0.033f, 0.35f, -0.192f, 0.016f)),
                Head = P("SapperHead", 0.0155f, 0f, 0.47f, 0.01f, new Sculpt().Soft(0.012f)
                    .Paint(Skin.r, Skin.g * 0.92f, Skin.b * 0.88f).Ball(0f, 0.06f, 0.015f, 0.080f, 0.076f, 0.076f).Ball(0f, 0.05f, 0.095f, 0.022f, 0.022f, 0.020f)
                    .Soft(0.02f).Paint(0.62f, 0.24f, 0.08f, 0.2f).Ball(0f, 0.0f, 0.045f, 0.082f, 0.060f, 0.052f).Limb(-0.03f, -0.02f, 0.07f, -0.045f, -0.13f, 0.10f, 0.036f, 0.010f).Limb(0.03f, -0.02f, 0.07f, 0.045f, -0.13f, 0.10f, 0.036f, 0.010f)
                    .Soft(0.005f).Paint(0.56f, 0.58f, 0.64f, 1.8f).Ball(0f, 0.10f, -0.005f, 0.092f, 0.072f, 0.092f).Ball(0f, 0.095f, 0f, 0.112f, 0.012f, 0.112f)
                    .Paint(0.92f, 0.70f, 0.24f, 1.8f).Box(0f, 0.135f, 0.076f, 0.014f, 0.030f, 0.012f, 0.004f)
                    .Paint(0.06f, 0.05f, 0.05f, 0.6f).Balls(0.030f, 0.070f, 0.086f, 0.009f, 0.010f, 0.008f)),
                ArmL = P("SapperArmL", 0.0155f, -0.15f, 0.41f, 0f, Arm(-1f, coat, Skin, 0.040f)),
                ArmR = P("SapperArmR", 0.0155f, 0.15f, 0.41f, 0f, Arm(1f, coat, Skin, 0.040f).Soft(0.004f)
                    .Paint(0.40f, 0.24f, 0.12f).Limb(0.012f, -0.225f, -0.03f, 0.012f, -0.215f, 0.30f, 0.016f, 0.016f)
                    .Paint(0.50f, 0.52f, 0.58f, 1.85f).Box(0.012f, -0.215f, 0.31f, 0.046f, 0.095f, 0.046f, 0.012f)),
                LegL = P("SapperLegL", 0.016f, -0.068f, 0.21f, 0f, Leg(new Color(0.26f, 0.22f, 0.20f), Leather, 0.21f, 0.052f)),
                LegR = P("SapperLegR", 0.016f, 0.068f, 0.21f, 0f, Leg(new Color(0.26f, 0.22f, 0.20f), Leather, 0.21f, 0.052f)),
            };
        }

        // ---------------------------------------------------------------- furniture

        /// <summary>A ring of stones round a puddle of something. The grubs are separate.</summary>
        public static Mesh Wallow => Prop("Wallow", 0.024f, c =>
        {
            c.Soft(0.03f).Paint(0.16f, 0.10f, 0.05f, 0.9f).Ball(0f, 0f, 0f, 0.30f, 0.035f, 0.30f);
            for (int i = 0; i < 11; i++)
            {
                float a = i * 32.7f, r = 0.30f + 0.03f * DetailTextures.Hash(i, 1, 6);
                var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                float k = 0.8f + 0.5f * DetailTextures.Hash(i, 2, 6), s = 0.055f + 0.025f * DetailTextures.Hash(i, 3, 6);
                c.Soft(0.012f).Paint(0.27f * k, 0.25f * k, 0.20f * k, 0.3f).Ball(d.x, 0.025f, d.z, s, s * 0.8f, s);
            }

            // Caps that nobody planted.
            return c.Soft(0.006f).Paint(0.86f, 0.80f, 0.66f, 0.3f).Limb(0.27f, 0.03f, 0.13f, 0.28f, 0.14f, 0.14f, 0.018f, 0.014f).Limb(0.21f, 0.03f, 0.21f, 0.20f, 0.10f, 0.22f, 0.014f, 0.011f)
                .Paint(0.42f, 0.85f, 0.50f, 0.6f, 0.9f).Ball(0.28f, 0.15f, 0.14f, 0.058f, 0.034f, 0.058f).Ball(0.20f, 0.11f, 0.22f, 0.042f, 0.026f, 0.042f);
        });

        public static Mesh Grub => Sweet ? SweetGrub : Prop("Grub", 0.0145f, c =>
        {
            // Curled up on its side, in stripes, with a row of stubby legs along the inside.
            const float Curl = 0.085f;
            for (int i = 0; i < 8; i++)
            {
                float a = (-35f + i * 34f) * Mathf.Deg2Rad, r = 0.050f - 0.0032f * i;
                float x = Mathf.Cos(a) * Curl, z = Mathf.Sin(a) * Curl;
                bool pale = i % 2 == 0;
                c.Soft(0.010f).Paint(pale ? 0.86f : 0.62f, pale ? 0.84f : 0.66f, pale ? 0.56f : 0.28f, 0.75f, 0.05f).Ball(x, r, z, r, r, r);
                if (i > 0) c.Soft(0.003f).Paint(0.30f, 0.20f, 0.08f, 0.4f).Limb(x * 0.62f, 0.022f, z * 0.62f, x * 0.28f, 0.006f, z * 0.28f, 0.011f, 0.006f);
            }

            float hx = Mathf.Cos(-68f * Mathf.Deg2Rad) * Curl, hz = Mathf.Sin(-68f * Mathf.Deg2Rad) * Curl;
            c.Soft(0.006f).Paint(0.36f, 0.16f, 0.07f, 0.8f).Ball(hx, 0.048f, hz, 0.042f, 0.040f, 0.042f)
                .Soft(0.002f).Paint(0.14f, 0.07f, 0.04f, 0.7f).Limb(hx - 0.030f, 0.040f, hz - 0.022f, hx - 0.075f, 0.030f, hz - 0.006f, 0.010f, 0.003f)
                .Limb(hx - 0.010f, 0.036f, hz - 0.038f, hx - 0.058f, 0.028f, hz - 0.044f, 0.010f, 0.003f)
                .Paint(1f, 0.85f, 0.45f, 0.9f, 1.5f).Ball(hx - 0.022f, 0.078f, hz - 0.018f, 0.010f).Ball(hx + 0.002f, 0.080f, hz - 0.030f, 0.010f);
            return c;
        });

        /// <summary>For the tool bar only: what a guard post is about.</summary>
        public static Mesh IconGuard => Sweet ? SweetIconGuard : Prop("IconGuard", 0.022f, c => c.Soft(0.008f)
            .Paint(0.46f, 0.36f, 0.28f, 1.7f).Box(0f, 0.08f, 0f, 0.31f, 0.27f, 0.05f, 0.05f).Limb(0f, -0.10f, 0f, 0f, -0.36f, 0f, 0.27f, 0.02f)
            .Paint(0.58f, 0.07f, 0.06f, 0.4f).Box(0f, 0.09f, 0.17f, 0.24f, 0.20f, 0.12f, 0.04f).Limb(0f, -0.10f, 0.12f, 0f, -0.28f, 0.10f, 0.19f, 0.03f)
            .Paint(0.95f, 0.72f, 0.24f, 1.7f, 0.1f).Ball(0f, 0.10f, 0.30f, 0.10f, 0.09f, 0.03f).Limbs(0.06f, 0.16f, 0.30f, 0.17f, 0.27f, 0.29f, 0.03f, 0.008f)
            .Box(0f, 0.0f, 0.30f, 0.055f, 0.04f, 0.03f, 0.01f)
            .Paint(0.10f, 0.02f, 0.02f, 0.2f).Balls(0.038f, 0.10f, 0.33f, 0.022f, 0.022f, 0.014f));

        public static Mesh Lectern => Prop("Lectern", 0.02f, c => c.Soft(0.008f)
            .Paint(0.34f, 0.18f, 0.08f, 0.5f).Box(0f, 0.025f, 0f, 0.13f, 0.025f, 0.11f, 0.012f).Limb(0f, 0.04f, 0f, 0f, 0.38f, 0f, 0.040f, 0.030f)
            .Box(0f, 0.42f, 0f, 0.155f, 0.016f, 0.115f, 0.008f, -24f)
            .Paint(0.50f, 0.08f, 0.10f, 0.4f).Box(0f, 0.445f, -0.004f, 0.145f, 0.010f, 0.098f, 0.005f, -24f)
            .Paint(0.95f, 0.90f, 0.74f, 0.3f, 0.15f).Box(-0.068f, 0.465f, -0.008f, 0.064f, 0.013f, 0.088f, 0.008f, -24f, 0f, 7f).Box(0.068f, 0.465f, -0.008f, 0.064f, 0.013f, 0.088f, 0.008f, -24f, 0f, -7f)
            // Whatever did not fit on the desk.
            .Paint(0.16f, 0.30f, 0.46f, 0.4f).Box(0.22f, 0.028f, 0.05f, 0.075f, 0.028f, 0.055f, 0.007f, 0f, 14f)
            .Paint(0.52f, 0.34f, 0.12f, 0.4f).Box(0.215f, 0.082f, 0.05f, 0.068f, 0.025f, 0.052f, 0.007f, 0f, -9f)
            .Paint(0.36f, 0.12f, 0.34f, 0.4f).Box(0.22f, 0.130f, 0.052f, 0.062f, 0.022f, 0.048f, 0.007f, 0f, 22f)
            .Paint(0.92f, 0.88f, 0.78f, 0.4f).Limb(0.22f, 0.15f, 0.05f, 0.22f, 0.215f, 0.05f, 0.020f, 0.017f)
            .Paint(1f, 0.70f, 0.22f, 0.5f, 6f).Ball(0.22f, 0.246f, 0.05f, 0.012f, 0.024f, 0.012f));

        public static Mesh Anvil => Prop("Anvil", 0.021f, c => c.Soft(0.010f)
            .Paint(0.33f, 0.19f, 0.09f, 0.3f).Limb(0f, 0f, 0f, 0f, 0.15f, 0f, 0.125f, 0.110f)
            .Paint(0.20f, 0.21f, 0.25f, 1.7f).Box(0f, 0.19f, 0f, 0.085f, 0.028f, 0.065f, 0.012f).Box(0f, 0.235f, 0f, 0.052f, 0.032f, 0.040f, 0.010f)
            .Box(0f, 0.292f, 0f, 0.125f, 0.032f, 0.060f, 0.010f).Limb(0.11f, 0.297f, 0f, 0.235f, 0.312f, 0f, 0.040f, 0.006f)
            .Soft(0.004f).Paint(1f, 0.36f, 0.06f, 0.6f, 2.6f).Box(-0.02f, 0.330f, 0f, 0.060f, 0.010f, 0.018f, 0.004f, 0f, 12f)
            .Paint(0.42f, 0.25f, 0.12f).Limb(-0.17f, 0.02f, 0.10f, -0.115f, 0.25f, 0.075f, 0.014f, 0.014f)
            .Paint(0.52f, 0.54f, 0.60f, 1.85f).Box(-0.110f, 0.275f, 0.073f, 0.058f, 0.030f, 0.030f, 0.008f, 0f, 0f, -12f));

        public static Mesh IconBridge => Prop("IconBridge", 0.022f, c =>
        {
            c.Soft(0.006f).Paint(0.10f, 0.30f, 0.42f, 1.9f).Box(0f, -0.10f, 0f, 0.42f, 0.03f, 0.34f, 0.02f).Paint(0.62f, 0.40f, 0.20f, 0.3f);
            for (int i = -3; i <= 3; i++) c.Box(i * 0.115f, 0.06f, 0f, 0.046f, 0.03f, 0.21f, 0.008f);
            return c.Paint(0.36f, 0.21f, 0.10f, 0.35f).Box(0f, 0.02f, 0.17f, 0.42f, 0.03f, 0.03f, 0.008f).Box(0f, 0.02f, -0.17f, 0.42f, 0.03f, 0.03f, 0.008f);
        });

        public static Mesh Crate => Prop("Crate", 0.017f, c =>
        {
            c.Soft(0.004f).Paint(0.66f, 0.43f, 0.21f, 0.3f).Box(0f, 0.085f, 0f, 0.081f, 0.081f, 0.081f, 0.006f).Paint(0.36f, 0.21f, 0.10f, 0.35f);
            foreach (float s in new[] { -1f, 1f })
                c.Box(0.074f * s, 0.085f, 0.074f, 0.014f, 0.085f, 0.014f, 0.004f).Box(0.074f * s, 0.085f, -0.074f, 0.014f, 0.085f, 0.014f, 0.004f)
                 .Box(0f, 0.085f + 0.074f * s, 0.074f, 0.085f, 0.013f, 0.013f, 0.004f).Box(0f, 0.085f + 0.074f * s, -0.074f, 0.085f, 0.013f, 0.013f, 0.004f)
                 .Box(0.074f * s, 0.085f + 0.074f, 0f, 0.013f, 0.013f, 0.085f, 0.004f);
            return c.Paint(0.62f, 0.64f, 0.70f, 1.8f).Box(0f, 0.166f, 0f, 0.022f, 0.008f, 0.022f, 0.004f);
        });

        /// <summary>A standard to stand under. Also the picture for calling everybody to one.</summary>
        /// <summary>Seen through somebody else's.</summary>
        public static Mesh IconEye => Sweet ? SweetIconEye : Prop("IconEye", 0.02f, c => c.Soft(0.02f)
            .Paint(0.40f, 0.11f, 0.13f, 0.4f).Ball(0f, 0f, 0.02f, 0.40f, 0.22f, 0.10f)
            .Soft(0.006f).Paint(0.95f, 0.90f, 0.78f, 0.6f).Ball(0f, 0f, -0.04f, 0.31f, 0.15f, 0.09f)
            .Paint(1f, 0.52f, 0.08f, 0.9f, 1.4f).Ball(0f, 0f, -0.11f, 0.125f, 0.125f, 0.045f)
            .Paint(0.03f, 0.01f, 0.01f, 0.9f).Ball(0f, 0f, -0.15f, 0.032f, 0.105f, 0.025f));

        /// <summary>Round whoever is kept, bars and a lid. Wide enough to look out of.</summary>
        public static Mesh Cage => Sweet ? SweetCage : Prop("Cage", 0.024f, c =>
        {
            c.Soft(0.006f).Paint(0.30f, 0.29f, 0.32f, 1.7f);
            for (int i = 0; i < 8; i++)
            {
                var a = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 0.40f;
                var b = Quaternion.Euler(0f, i * 45f + 45f, 0f) * Vector3.forward * 0.40f;
                c.Limb(a.x, 0f, a.z, a.x, 0.86f, a.z, 0.021f, 0.021f)
                 .Limb(a.x, 0.03f, a.z, b.x, 0.03f, b.z, 0.026f, 0.026f).Limb(a.x, 0.86f, a.z, b.x, 0.86f, b.z, 0.026f, 0.026f)
                 .Limb(a.x, 0.86f, a.z, 0f, 1.04f, 0f, 0.021f, 0.021f);
            }

            return c.Ball(0f, 1.05f, 0f, 0.05f).Paint(0.62f, 0.45f, 0.18f, 1.7f).Box(0f, 0.42f, 0.40f, 0.055f, 0.065f, 0.035f, 0.012f);
        });

        /// <summary>A post with irons on it, in the corner of every tile of a prison.</summary>
        public static Mesh Shackles => Sweet ? SweetShackles : Prop("Shackles", 0.02f, c => c.Soft(0.008f)
            .Paint(0.26f, 0.23f, 0.23f, 0.35f).Box(0f, 0.26f, 0f, 0.055f, 0.26f, 0.055f, 0.015f).Box(0f, 0.53f, 0f, 0.075f, 0.03f, 0.075f, 0.012f)
            .Paint(0.45f, 0.44f, 0.48f, 1.7f).Balls(0.075f, 0.43f, 0.05f, 0.03f, 0.03f, 0.03f).Limbs(0.075f, 0.43f, 0.05f, 0.10f, 0.20f, 0.08f, 0.017f, 0.017f)
            .Balls(0.10f, 0.17f, 0.08f, 0.045f, 0.028f, 0.045f));

        public static Mesh Banner => Sweet ? SweetBanner : Prop("Banner", 0.02f, c => c.Soft(0.008f)
            .Paint(0.24f, 0.22f, 0.24f, 0.4f).Ball(0f, 0.02f, 0f, 0.12f, 0.05f, 0.12f)
            .Paint(0.33f, 0.20f, 0.10f, 0.3f).Limb(0f, 0.03f, 0f, 0f, 0.92f, 0f, 0.020f, 0.016f).Limb(-0.17f, 0.84f, 0.02f, 0.17f, 0.84f, 0.02f, 0.014f, 0.014f)
            .Paint(0.60f, 0.05f, 0.06f, 0.2f).Box(0f, 0.63f, 0.028f, 0.150f, 0.205f, 0.012f, 0.008f).Limb(-0.085f, 0.43f, 0.028f, -0.085f, 0.34f, 0.028f, 0.062f, 0.004f).Limb(0.085f, 0.43f, 0.028f, 0.085f, 0.34f, 0.028f, 0.062f, 0.004f)
            .Soft(0.004f).Paint(0.95f, 0.72f, 0.24f, 1.6f, 0.15f).Ball(0f, 0.67f, 0.044f, 0.062f, 0.058f, 0.010f).Box(0f, 0.60f, 0.044f, 0.034f, 0.024f, 0.010f, 0.006f)
            .Limbs(0.04f, 0.71f, 0.044f, 0.10f, 0.78f, 0.044f, 0.018f, 0.004f)
            .Paint(0.10f, 0.02f, 0.02f, 0.2f).Balls(0.024f, 0.668f, 0.055f, 0.015f, 0.015f, 0.007f)
            .Paint(0.80f, 0.60f, 0.24f, 1.8f).Limb(0f, 0.92f, 0f, 0f, 1.03f, 0f, 0.026f, 0.003f).Balls(0.175f, 0.84f, 0.02f, 0.022f, 0.022f, 0.022f));

        // ---------------------------------------------------------------- doors and traps

        /// <summary>The posts stay put. The leaf sinks into the floor for those who live here.</summary>
        public static Mesh DoorFrame => Prop("DoorFrame", 0.026f, c =>
        {
            c.Soft(0.008f).Paint(0.25f, 0.22f, 0.21f, 0.35f);
            foreach (float s in new[] { -1f, 1f })
                c.Box(0.46f * s, 0.48f, 0f, 0.060f, 0.48f, 0.105f, 0.020f).Box(0.455f * s, 0.05f, 0f, 0.080f, 0.05f, 0.125f, 0.018f);
            return c.Box(0f, 0.985f, 0f, 0.52f, 0.055f, 0.105f, 0.022f)
                .Paint(0.72f, 0.52f, 0.22f, 1.7f).Box(0f, 0.985f, 0.105f, 0.060f, 0.045f, 0.014f, 0.010f).Box(0f, 0.985f, -0.105f, 0.060f, 0.045f, 0.014f, 0.010f);
        });

        public static Mesh Leaf(DefenceKind kind) => kind == DefenceKind.IronDoor
            ? Prop("IronLeaf", 0.024f, c =>
            {
                c.Soft(0.004f).Paint(0.30f, 0.32f, 0.38f, 1.7f).Box(0f, 0.465f, 0f, 0.41f, 0.465f, 0.038f, 0.010f).Paint(0.44f, 0.46f, 0.53f, 1.8f);
                for (int i = 0; i < 3; i++) c.Box(0f, 0.14f + i * 0.325f, 0f, 0.41f, 0.042f, 0.050f, 0.008f);
                for (int i = 0; i < 12; i++)
                    foreach (float s in new[] { -1f, 1f })
                        c.Ball(-0.33f + i % 4 * 0.22f, 0.14f + i / 4 * 0.325f, 0.052f * s, 0.022f, 0.022f, 0.014f);
                return c;
            })
            : Prop("WoodLeaf", 0.024f, c =>
            {
                for (int i = 0; i < 5; i++)
                {
                    float k = 0.8f + 0.4f * DetailTextures.Hash(i, 7, 12);
                    c.Soft(0.003f).Paint(0.46f * k, 0.27f * k, 0.12f * k, 0.3f).Box(-0.328f + i * 0.164f, 0.455f, 0f, 0.076f, 0.445f, 0.032f, 0.012f);
                }

                return c.Paint(0.26f, 0.25f, 0.28f, 1.6f).Box(0f, 0.22f, 0f, 0.41f, 0.036f, 0.043f, 0.008f).Box(0f, 0.70f, 0f, 0.41f, 0.036f, 0.043f, 0.008f)
                    .Paint(0.75f, 0.54f, 0.22f, 1.8f).Ball(0.24f, 0.46f, 0.046f, 0.040f, 0.040f, 0.016f).Ball(0.24f, 0.46f, -0.046f, 0.040f, 0.040f, 0.016f);
            });

        public static Mesh TrapPlate(DefenceKind kind) => kind == DefenceKind.FireTrap
            ? Prop("FirePlate", 0.024f, c =>
            {
                c.Soft(0.006f).Paint(0.20f, 0.17f, 0.17f, 0.5f).Box(0f, 0.012f, 0f, 0.36f, 0.022f, 0.36f, 0.012f)
                    .Paint(0.9f, 0.24f, 0.04f, 0.4f, 1.8f).Ball(0f, 0.022f, 0f, 0.22f, 0.018f, 0.22f).Paint(0.34f, 0.33f, 0.37f, 1.7f);
                for (int i = -2; i <= 2; i++) c.Box(i * 0.095f, 0.044f, 0f, 0.016f, 0.012f, 0.25f, 0.005f);
                return c.Box(0f, 0.044f, 0.25f, 0.25f, 0.014f, 0.020f, 0.005f).Box(0f, 0.044f, -0.25f, 0.25f, 0.014f, 0.020f, 0.005f)
                    .Box(0.25f, 0.044f, 0f, 0.020f, 0.014f, 0.25f, 0.005f).Box(-0.25f, 0.044f, 0f, 0.020f, 0.014f, 0.25f, 0.005f);
            })
            : Prop("SpikePlate", 0.024f, c =>
            {
                c.Soft(0.005f).Paint(0.30f, 0.29f, 0.32f, 1.5f).Box(0f, 0.012f, 0f, 0.36f, 0.024f, 0.36f, 0.012f).Paint(0.05f, 0.04f, 0.04f, 0.1f);
                for (int i = 0; i < 9; i++) c.Ball(-0.22f + i % 3 * 0.22f, 0.036f, -0.22f + i / 3 * 0.22f, 0.045f, 0.010f, 0.045f);
                return c.Paint(0.62f, 0.10f, 0.07f, 0.4f).Box(0f, 0.036f, 0.335f, 0.33f, 0.008f, 0.016f, 0.004f).Box(0f, 0.036f, -0.335f, 0.33f, 0.008f, 0.016f, 0.004f);
            });

        public static Mesh Spikes => Sweet ? SweetSpikes : Prop("Spikes", 0.017f, c =>
        {
            c.Soft(0.002f).Paint(0.66f, 0.68f, 0.74f, 1.85f);
            for (int i = 0; i < 9; i++)
            {
                float x = -0.22f + i % 3 * 0.22f, z = -0.22f + i / 3 * 0.22f;
                c.Limb(x, 0f, z, x, 0.42f, z, 0.030f, 0.003f);
            }

            return c;
        });

        public static Mesh IconTrap(DefenceKind kind) => Sweet ? kind == DefenceKind.FireTrap ? SweetPopcorn : SweetFeathers : kind == DefenceKind.FireTrap ? Prop("IconFire", 0.026f, c => c.Soft(0.05f)
                .Paint(0.95f, 0.30f, 0.05f, 0.4f, 1.6f).Ball(0f, -0.10f, 0f, 0.27f, 0.25f, 0.2f).Limb(0f, 0f, 0f, 0.05f, 0.46f, 0f, 0.20f, 0.01f)
                .Limb(-0.14f, -0.02f, 0f, -0.24f, 0.26f, 0f, 0.13f, 0.01f).Limb(0.15f, -0.05f, 0f, 0.26f, 0.18f, 0f, 0.12f, 0.01f)
                .Soft(0.03f).Paint(1f, 0.78f, 0.22f, 0.4f, 2.4f).Ball(0f, -0.15f, 0.16f, 0.15f, 0.15f, 0.1f).Limb(0f, -0.1f, 0.17f, 0.02f, 0.18f, 0.12f, 0.10f, 0.01f)
                .Soft(0.008f).Paint(0.34f, 0.33f, 0.37f, 1.7f).Box(0f, -0.40f, 0f, 0.36f, 0.045f, 0.2f, 0.02f))
            : Prop("IconSpikes", 0.026f, c =>
            {
                c.Soft(0.006f).Paint(0.66f, 0.68f, 0.74f, 1.85f);
                for (int i = -2; i <= 2; i++) c.Limb(i * 0.17f, -0.30f, 0.05f * (i & 1), i * 0.17f, 0.40f - 0.09f * Mathf.Abs(i), 0.05f * (i & 1), 0.075f, 0.005f);
                return c.Paint(0.36f, 0.34f, 0.38f, 1.6f).Box(0f, -0.36f, 0f, 0.45f, 0.075f, 0.16f, 0.02f)
                    .Paint(0.62f, 0.10f, 0.07f, 0.4f).Box(0f, -0.36f, 0.165f, 0.40f, 0.022f, 0.012f, 0.006f);
            });
    }
}
