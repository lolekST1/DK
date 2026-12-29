using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    public enum ModelKind
    {
        Imp,
        Beetle,
        Fly,
        Troll,
        Scribe,
        Tinker,
        Bones,
        Drake,
        Wraith,
        Knight,
        Thief,
        Lord,
        Archer,
        Priest,
        Wizard,
        Sapper,
        Breaker,
        Huntress,
        Paymaster,
    }

    /// <summary>
    /// Every figure and prop in the dungeon, described in clay. One tile is one unit, figures
    /// face +z, and each limb is its own mesh hanging from its joint so <see cref="ActorView"/>
    /// can swing it. Meshes are made once and kept across restarts.
    /// </summary>
    public static partial class Models
    {
        public struct Part
        {
            public Mesh Mesh;
            public Vector3 Joint;
        }

        /// <summary>Parts in a fixed order: body, head, left arm, right arm, left leg, right leg.</summary>
        public class Figure
        {
            public Part Body, Head, ArmL, ArmR, LegL, LegR;
            public float Height;
            public float Scale = 1f;
        }

        static readonly Dictionary<ModelKind, Figure> Figures = new Dictionary<ModelKind, Figure>();
        static readonly Dictionary<string, Mesh> Props = new Dictionary<string, Mesh>();

        /// <summary>Before anything is shown in another look. What is still on the screen must be gone by then.</summary>
        public static void Forget()
        {
            foreach (var mesh in Props.Values) UnityEngine.Object.Destroy(mesh);
            foreach (var figure in Figures.Values)
                foreach (var part in new[] { figure.Body, figure.Head, figure.ArmL, figure.ArmR, figure.LegL, figure.LegR })
                    if (part.Mesh != null) UnityEngine.Object.Destroy(part.Mesh);

            Props.Clear();
            Figures.Clear();
        }

        public static Figure Get(ModelKind kind)
        {
            if (!Figures.TryGetValue(kind, out var figure)) Figures[kind] = figure = Sweet ? Sugared(kind) : Build(kind);
            return figure;
        }

        static Mesh Prop(string name, float cell, Func<Sculpt, Sculpt> shape)
        {
            if (!Props.TryGetValue(name, out var mesh)) Props[name] = mesh = shape(new Sculpt()).Bake(name, cell);
            return mesh;
        }

        static Part P(string name, float cell, float x, float y, float z, Sculpt clay) =>
            new Part { Mesh = clay.Bake(name, cell), Joint = new Vector3(x, y, z) };

        static Figure Build(ModelKind kind)
        {
            switch (kind)
            {
                case ModelKind.Beetle: return Beetle();
                case ModelKind.Fly: return Fly();
                case ModelKind.Troll: return Troll();
                case ModelKind.Knight: return Knight();
                case ModelKind.Thief: return Thief();
                case ModelKind.Lord: return Lord();
                case ModelKind.Scribe: return Scribe();
                case ModelKind.Tinker: return Tinker();
                case ModelKind.Bones: return Bones();
                case ModelKind.Drake: return Drake();
                case ModelKind.Wraith: return Wraith();
                case ModelKind.Archer: return Archer();
                case ModelKind.Priest: return Priest();
                case ModelKind.Wizard: return Wizard();
                case ModelKind.Sapper: return Sapper();
                case ModelKind.Breaker: return Breaker();
                case ModelKind.Huntress: return Huntress();
                case ModelKind.Paymaster: return Paymaster();
                default: return Imp();
            }
        }

        // ---------------------------------------------------------------- the dungeon's own

        static Figure Imp() => new Figure
        {
            Height = 0.62f,
            Body = P("ImpBody", 0.017f, 0f, 0.19f, 0f, new Sculpt().Soft(0.05f)
                .Paint(0.62f, 0.25f, 0.16f).Limb(0f, 0.02f, 0f, 0f, 0.15f, 0.01f, 0.088f, 0.078f).Limb(0f, 0.15f, 0.01f, 0f, 0.24f, 0.015f, 0.055f, 0.045f).Balls(0.075f, 0.145f, 0f, 0.04f, 0.04f, 0.04f)
                .Paint(0.80f, 0.45f, 0.28f).Ball(0f, 0.045f, 0.045f, 0.075f, 0.075f, 0.065f)
                .Soft(0.02f).Paint(0.23f, 0.14f, 0.08f, 0.15f).Box(0f, -0.015f, 0f, 0.085f, 0.035f, 0.078f, 0.02f)
                .Box(0f, -0.06f, 0.065f, 0.04f, 0.045f, 0.012f, 0.008f)
                .Paint(0.75f, 0.52f, 0.18f, 1.7f).Box(0f, 0.012f, 0.085f, 0.02f, 0.016f, 0.008f)),
            Head = P("ImpHead", 0.0155f, 0f, 0.42f, 0.02f, new Sculpt().Soft(0.045f)
                .Paint(0.66f, 0.28f, 0.17f, 0.4f).Ball(0f, 0.06f, 0.01f, 0.105f, 0.10f, 0.105f)
                .Ball(0f, 0.015f, 0.055f, 0.072f, 0.05f, 0.065f)
                .Limb(0f, 0.055f, 0.10f, 0f, 0.025f, 0.165f, 0.026f, 0.017f)
                .Soft(0.02f).Limbs(0.085f, 0.075f, -0.01f, 0.235f, 0.125f, -0.05f, 0.042f, 0.006f)
                .Paint(0.85f, 0.45f, 0.32f).Limbs(0.10f, 0.08f, 0.018f, 0.19f, 0.112f, -0.018f, 0.022f, 0.004f)
                .Soft(0.01f).Paint(0.86f, 0.80f, 0.62f, 0.6f).Limbs(0.05f, 0.14f, 0.02f, 0.075f, 0.225f, -0.01f, 0.026f, 0.009f)
                .Paint(0.10f, 0.03f, 0.03f).Ball(0f, -0.008f, 0.112f, 0.045f, 0.009f, 0.02f)
                .Paint(1f, 0.80f, 0.16f, 0.9f, 4.5f).Balls(0.045f, 0.078f, 0.098f, 0.029f, 0.025f, 0.024f)),
            ArmL = P("ImpArmL", 0.015f, -0.082f, 0.335f, 0f, new Sculpt().Soft(0.03f)
                .Paint(0.62f, 0.25f, 0.16f).Limb(0f, 0f, 0f, -0.025f, -0.10f, 0.01f, 0.033f, 0.026f)
                .Limb(-0.025f, -0.10f, 0.01f, -0.015f, -0.185f, 0.045f, 0.027f, 0.024f)
                .Paint(0.80f, 0.45f, 0.28f).Ball(-0.012f, -0.205f, 0.055f, 0.033f)),
            ArmR = P("ImpArmR", 0.015f, 0.082f, 0.335f, 0f, new Sculpt().Soft(0.03f)
                .Paint(0.62f, 0.25f, 0.16f).Limb(0f, 0f, 0f, 0.025f, -0.10f, 0.01f, 0.033f, 0.026f)
                .Limb(0.025f, -0.10f, 0.01f, 0.015f, -0.185f, 0.045f, 0.027f, 0.024f)
                .Paint(0.80f, 0.45f, 0.28f).Ball(0.012f, -0.205f, 0.055f, 0.033f)
                .Soft(0.006f).Paint(0.38f, 0.23f, 0.11f).Limb(0.012f, -0.24f, -0.02f, 0.012f, -0.155f, 0.27f, 0.014f, 0.014f)
                .Paint(0.62f, 0.64f, 0.70f, 1.8f).Limb(0.012f, -0.15f, 0.262f, 0.012f, -0.045f, 0.205f, 0.026f, 0.006f)
                .Limb(0.012f, -0.15f, 0.262f, 0.012f, -0.285f, 0.245f, 0.026f, 0.005f)),
            LegL = P("ImpLegL", 0.015f, -0.048f, 0.17f, 0f, new Sculpt().Soft(0.025f)
                .Paint(0.62f, 0.25f, 0.16f).Limb(0f, 0f, 0f, -0.008f, -0.125f, 0f, 0.038f, 0.026f)
                .Paint(0.30f, 0.18f, 0.10f, 0.2f).Ball(-0.008f, -0.143f, 0.025f, 0.034f, 0.026f, 0.055f)),
            LegR = P("ImpLegR", 0.015f, 0.048f, 0.17f, 0f, new Sculpt().Soft(0.025f)
                .Paint(0.62f, 0.25f, 0.16f).Limb(0f, 0f, 0f, 0.008f, -0.125f, 0f, 0.038f, 0.026f)
                .Paint(0.30f, 0.18f, 0.10f, 0.2f).Ball(0.008f, -0.143f, 0.025f, 0.034f, 0.026f, 0.055f)),
        };

        static Figure Beetle()
        {
            Sculpt Legs(float side, bool odd)
            {
                var clay = new Sculpt().Soft(0.012f).Paint(0.10f, 0.075f, 0.10f, 0.8f);
                for (int i = 0; i < 3; i++)
                {
                    // Tripod gait: front and back of one side move with the middle of the other.
                    float s = (i == 1) == odd ? side : -side;
                    float z = 0.14f - i * 0.13f;
                    clay.Limb(0.08f * s, 0f, z, 0.23f * s, 0.075f, z * 1.45f, 0.024f, 0.019f)
                        .Limb(0.23f * s, 0.075f, z * 1.45f, 0.32f * s, -0.125f, z * 1.75f, 0.019f, 0.006f);
                }

                return clay;
            }

            return new Figure
            {
                Height = 0.45f,
                Body = P("BeetleBody", 0.02f, 0f, 0.17f, 0f, new Sculpt().Soft(0.03f)
                    .Paint(0.13f, 0.09f, 0.11f, 0.6f).Ball(0f, 0f, 0f, 0.15f, 0.075f, 0.24f)
                    .Paint(0.06f, 0.30f, 0.20f, 1.25f).Balls(0.068f, 0.06f, -0.055f, 0.125f, 0.115f, 0.215f)
                    .Paint(0.09f, 0.40f, 0.25f, 1.25f).Ball(0f, 0.055f, 0.13f, 0.145f, 0.10f, 0.09f)
                    .Soft(0.012f).Paint(0.72f, 0.60f, 0.22f, 1.4f)
                    .Balls(0.105f, 0.135f, -0.02f, 0.028f, 0.03f, 0.04f).Balls(0.09f, 0.115f, -0.15f, 0.024f, 0.03f, 0.036f)
                    .Paint(0.13f, 0.09f, 0.11f, 0.6f).Limb(0f, 0.13f, 0.15f, 0f, 0.225f, 0.215f, 0.028f, 0.007f)),
                Head = P("BeetleHead", 0.016f, 0f, 0.18f, 0.19f, new Sculpt().Soft(0.02f)
                    .Paint(0.12f, 0.09f, 0.11f, 0.7f).Ball(0f, 0f, 0.035f, 0.085f, 0.065f, 0.075f)
                    .Soft(0.01f).Limbs(0.035f, -0.015f, 0.09f, 0.085f, -0.005f, 0.165f, 0.022f, 0.016f)
                    .Limbs(0.085f, -0.005f, 0.165f, 0.022f, 0.0f, 0.225f, 0.016f, 0.004f)
                    .Limbs(0.03f, 0.05f, 0.06f, 0.10f, 0.135f, 0.13f, 0.008f, 0.005f)
                    .Paint(1f, 0.30f, 0.07f, 0.9f, 4f).Balls(0.055f, 0.03f, 0.075f, 0.022f, 0.022f, 0.022f)),
                LegL = P("BeetleLegA", 0.0145f, 0f, 0.13f, 0f, Legs(1f, false)),
                LegR = P("BeetleLegB", 0.0145f, 0f, 0.13f, 0f, Legs(1f, true)),
            };
        }

        static Figure Fly()
        {
            Sculpt Wing(float s) => new Sculpt().Soft(0.008f)
                .Paint(0.62f, 0.78f, 0.90f, 0.95f, 0.10f).Ball(0.19f * s, 0f, -0.045f, 0.19f, 0.010f, 0.082f)
                .Paint(0.16f, 0.16f, 0.20f).Limb(0f, 0f, 0f, 0.33f * s, 0f, -0.02f, 0.011f, 0.007f)
                .Limb(0.05f * s, 0f, -0.01f, 0.27f * s, 0f, -0.095f, 0.008f, 0.005f);

            return new Figure
            {
                Height = 0.78f,
                Body = P("FlyBody", 0.0165f, 0f, 0.48f, 0f, new Sculpt().Soft(0.025f)
                    .Paint(0.16f, 0.20f, 0.26f, 1.2f).Ball(0f, 0f, 0f, 0.085f, 0.085f, 0.10f)
                    .Paint(0.42f, 0.52f, 0.16f, 1.1f).Ball(0f, -0.035f, -0.125f, 0.077f, 0.07f, 0.085f)
                    .Paint(0.11f, 0.13f, 0.15f, 0.8f).Ball(0f, -0.07f, -0.195f, 0.065f, 0.058f, 0.06f)
                    .Paint(0.42f, 0.52f, 0.16f, 1.1f).Ball(0f, -0.11f, -0.245f, 0.045f, 0.042f, 0.045f)
                    .Soft(0.005f).Paint(0.86f, 0.80f, 0.62f, 0.7f).Limb(0f, -0.13f, -0.27f, 0f, -0.19f, -0.30f, 0.018f, 0.003f)),
                Head = P("FlyHead", 0.015f, 0f, 0.51f, 0.095f, new Sculpt().Soft(0.012f)
                    .Paint(0.16f, 0.20f, 0.26f, 0.6f).Ball(0f, 0f, 0.02f, 0.06f, 0.058f, 0.055f)
                    .Paint(0.85f, 0.07f, 0.05f, 0.95f, 1.6f).Balls(0.052f, 0.018f, 0.035f, 0.042f, 0.05f, 0.042f)
                    .Paint(0.10f, 0.08f, 0.09f).Limb(0f, -0.035f, 0.055f, 0f, -0.10f, 0.075f, 0.014f, 0.008f)
                    .Limbs(0.018f, 0.05f, 0.05f, 0.045f, 0.10f, 0.10f, 0.007f, 0.004f)),
                ArmL = P("FlyWingL", 0.0125f, -0.05f, 0.555f, -0.01f, Wing(-1f)),
                ArmR = P("FlyWingR", 0.0125f, 0.05f, 0.555f, -0.01f, Wing(1f)),
                LegL = P("FlyLegsL", 0.012f, -0.04f, 0.42f, 0.02f, new Sculpt().Soft(0.006f).Paint(0.10f, 0.08f, 0.09f, 0.6f)
                    .Limb(0f, 0f, 0.03f, -0.07f, -0.075f, 0.06f, 0.012f, 0.009f).Limb(-0.07f, -0.075f, 0.06f, -0.055f, -0.17f, 0.045f, 0.009f, 0.005f)
                    .Limb(0f, 0f, -0.03f, -0.075f, -0.08f, -0.05f, 0.012f, 0.009f).Limb(-0.075f, -0.08f, -0.05f, -0.055f, -0.18f, -0.06f, 0.009f, 0.005f)),
                LegR = P("FlyLegsR", 0.012f, 0.04f, 0.42f, 0.02f, new Sculpt().Soft(0.006f).Paint(0.10f, 0.08f, 0.09f, 0.6f)
                    .Limb(0f, 0f, 0.03f, 0.07f, -0.075f, 0.06f, 0.012f, 0.009f).Limb(0.07f, -0.075f, 0.06f, 0.055f, -0.17f, 0.045f, 0.009f, 0.005f)
                    .Limb(0f, 0f, -0.03f, 0.075f, -0.08f, -0.05f, 0.012f, 0.009f).Limb(0.075f, -0.08f, -0.05f, 0.055f, -0.18f, -0.06f, 0.009f, 0.005f)),
            };
        }

        static Figure Troll() => new Figure
        {
            Height = 0.92f,
            Body = P("TrollBody", 0.025f, 0f, 0.27f, 0f, new Sculpt().Soft(0.08f)
                .Paint(0.30f, 0.40f, 0.20f).Limb(0f, 0.05f, 0f, 0f, 0.27f, -0.015f, 0.15f, 0.17f)
                .Balls(0.14f, 0.31f, -0.01f, 0.10f, 0.085f, 0.095f)
                .Paint(0.47f, 0.52f, 0.30f).Ball(0f, 0.10f, 0.08f, 0.125f, 0.13f, 0.095f)
                .Soft(0.02f).Paint(0.25f, 0.15f, 0.09f, 0.2f).Box(0f, -0.045f, 0f, 0.15f, 0.06f, 0.14f, 0.045f)
                .Paint(0.42f, 0.40f, 0.42f, 1.6f).Balls(0.165f, 0.375f, -0.01f, 0.065f, 0.045f, 0.07f)
                .Paint(0.80f, 0.74f, 0.58f, 0.6f).Limbs(0.17f, 0.40f, -0.01f, 0.20f, 0.485f, -0.02f, 0.022f, 0.003f)
                .Limb(0f, 0.36f, -0.13f, 0f, 0.42f, -0.21f, 0.028f, 0.004f).Limb(0f, 0.22f, -0.165f, 0f, 0.26f, -0.25f, 0.028f, 0.004f)),
            Head = P("TrollHead", 0.02f, 0f, 0.61f, 0.08f, new Sculpt().Soft(0.045f)
                .Paint(0.33f, 0.44f, 0.22f, 0.35f).Ball(0f, 0.05f, 0.015f, 0.10f, 0.095f, 0.105f)
                .Ball(0f, 0f, 0.065f, 0.10f, 0.055f, 0.075f).Limb(-0.07f, 0.085f, 0.09f, 0.07f, 0.085f, 0.09f, 0.026f, 0.026f)
                .Soft(0.02f).Ball(0f, 0.04f, 0.125f, 0.032f, 0.032f, 0.034f)
                .Limbs(0.09f, 0.06f, 0f, 0.165f, 0.105f, -0.035f, 0.032f, 0.007f)
                .Soft(0.006f).Paint(0.90f, 0.85f, 0.66f, 0.7f).Limbs(0.055f, -0.01f, 0.125f, 0.072f, 0.065f, 0.15f, 0.018f, 0.004f)
                .Paint(1f, 0.62f, 0.10f, 0.9f, 4f).Balls(0.043f, 0.062f, 0.115f, 0.016f, 0.013f, 0.014f)
                .Paint(0.12f, 0.09f, 0.08f, 0.2f).Limb(0f, 0.14f, 0.03f, 0f, 0.13f, -0.075f, 0.022f, 0.022f)),
            ArmL = P("TrollArmL", 0.021f, -0.215f, 0.57f, 0f, new Sculpt().Soft(0.045f)
                .Paint(0.30f, 0.40f, 0.20f).Limb(0f, 0f, 0f, -0.045f, -0.16f, 0f, 0.066f, 0.056f)
                .Limb(-0.045f, -0.16f, 0f, -0.02f, -0.33f, 0.055f, 0.058f, 0.05f).Ball(-0.015f, -0.37f, 0.07f, 0.06f)
                .Soft(0.01f).Paint(0.42f, 0.40f, 0.42f, 1.6f).Limb(-0.032f, -0.265f, 0.03f, -0.026f, -0.305f, 0.045f, 0.062f, 0.062f)),
            ArmR = P("TrollArmR", 0.021f, 0.215f, 0.57f, 0f, new Sculpt().Soft(0.045f)
                .Paint(0.30f, 0.40f, 0.20f).Limb(0f, 0f, 0f, 0.045f, -0.16f, 0f, 0.066f, 0.056f)
                .Limb(0.045f, -0.16f, 0f, 0.02f, -0.33f, 0.055f, 0.058f, 0.05f).Ball(0.015f, -0.37f, 0.07f, 0.06f)
                .Soft(0.012f).Paint(0.32f, 0.20f, 0.11f).Limb(0.015f, -0.40f, -0.05f, 0.015f, -0.28f, 0.40f, 0.024f, 0.065f)
                .Paint(0.55f, 0.55f, 0.60f, 1.8f).Limb(0.015f, -0.30f, 0.33f, 0.015f, -0.175f, 0.32f, 0.028f, 0.003f)
                .Limb(0.015f, -0.30f, 0.33f, 0.015f, -0.415f, 0.375f, 0.028f, 0.003f)
                .Limb(0.015f, -0.29f, 0.36f, 0.13f, -0.29f, 0.37f, 0.028f, 0.003f).Limb(0.015f, -0.29f, 0.36f, -0.10f, -0.29f, 0.37f, 0.028f, 0.003f)),
            LegL = P("TrollLegL", 0.021f, -0.09f, 0.25f, 0f, new Sculpt().Soft(0.035f)
                .Paint(0.30f, 0.40f, 0.20f).Limb(0f, 0f, 0f, -0.012f, -0.18f, 0f, 0.075f, 0.06f)
                .Paint(0.24f, 0.30f, 0.16f).Ball(-0.012f, -0.205f, 0.035f, 0.068f, 0.045f, 0.09f)),
            LegR = P("TrollLegR", 0.021f, 0.09f, 0.25f, 0f, new Sculpt().Soft(0.035f)
                .Paint(0.30f, 0.40f, 0.20f).Limb(0f, 0f, 0f, 0.012f, -0.18f, 0f, 0.075f, 0.06f)
                .Paint(0.24f, 0.30f, 0.16f).Ball(0.012f, -0.205f, 0.035f, 0.068f, 0.045f, 0.09f)),
        };

        // ---------------------------------------------------------------- uninvited

        static Sculpt Sword(Sculpt clay, float x, float y, float z, float length, float width) => clay.Soft(0.004f)
            .Paint(0.28f, 0.15f, 0.08f).Limb(x, y, z - 0.07f, x, y, z + 0.035f, 0.016f, 0.016f)
            .Paint(0.85f, 0.62f, 0.22f, 1.8f).Box(x, y, z + 0.045f, 0.012f, 0.062f, 0.013f, 0.006f).Ball(x, y, z - 0.08f, 0.022f)
            .Paint(0.78f, 0.82f, 0.90f, 1.95f).Box(x, y, z + 0.05f + length * 0.5f, 0.011f, width, length * 0.5f, 0.007f)
            .Limb(x, y, z + 0.05f + length, x, y, z + 0.09f + length, width * 0.7f, 0.004f);

        static Figure Knight() => new Figure
        {
            Height = 0.88f,
            Body = P("KnightBody", 0.02f, 0f, 0.30f, 0f, new Sculpt().Soft(0.03f)
                .Paint(0.60f, 0.64f, 0.72f, 1.8f).Limb(0f, 0.06f, 0f, 0f, 0.21f, 0f, 0.105f, 0.135f)
                .Soft(0.012f).Balls(0.145f, 0.265f, 0f, 0.075f, 0.062f, 0.072f)
                .Paint(0.10f, 0.24f, 0.62f, 0.35f).Box(0f, 0.08f, 0f, 0.125f, 0.115f, 0.112f, 0.05f)
                .Box(0f, -0.05f, 0f, 0.12f, 0.055f, 0.105f, 0.03f)
                .Paint(0.88f, 0.68f, 0.24f, 1.7f).Box(0f, 0.09f, 0.112f, 0.014f, 0.07f, 0.007f, 0.004f).Box(0f, 0.115f, 0.112f, 0.045f, 0.014f, 0.007f, 0.004f)
                .Paint(0.24f, 0.14f, 0.08f).Box(0f, 0.005f, 0f, 0.13f, 0.02f, 0.118f, 0.015f)),
            Head = P("KnightHead", 0.017f, 0f, 0.60f, 0f, new Sculpt().Soft(0.015f)
                .Paint(0.66f, 0.70f, 0.78f, 1.85f).Ball(0f, 0.085f, 0f, 0.092f, 0.105f, 0.10f).Limb(0f, 0.03f, 0f, 0f, 0.09f, 0f, 0.084f, 0.092f)
                .Limb(0f, 0.045f, 0.085f, 0f, 0.115f, 0.10f, 0.012f, 0.014f)
                .Paint(0.02f, 0.02f, 0.03f, 0.1f).Box(0f, 0.092f, 0.088f, 0.066f, 0.0115f, 0.02f, 0.004f)
                .Paint(0.80f, 0.07f, 0.07f, 0.2f).Soft(0.03f).Limb(0f, 0.195f, 0.03f, 0f, 0.255f, -0.055f, 0.022f, 0.042f)
                .Limb(0f, 0.255f, -0.055f, 0f, 0.13f, -0.165f, 0.042f, 0.012f)),
            ArmL = P("KnightArmL", 0.018f, -0.155f, 0.55f, 0f, new Sculpt().Soft(0.015f)
                .Paint(0.52f, 0.56f, 0.64f, 1.75f).Limb(0f, 0f, 0f, -0.03f, -0.125f, 0.01f, 0.042f, 0.036f)
                .Limb(-0.03f, -0.125f, 0.01f, -0.02f, -0.20f, 0.09f, 0.038f, 0.034f)
                .Paint(0.10f, 0.24f, 0.62f, 0.5f).Box(-0.055f, -0.19f, 0.105f, 0.017f, 0.135f, 0.10f, 0.045f, 0f, -14f)
                .Paint(0.88f, 0.68f, 0.24f, 1.7f).Ball(-0.075f, -0.19f, 0.105f, 0.022f, 0.04f, 0.04f)),
            ArmR = P("KnightArmR", 0.018f, 0.155f, 0.55f, 0f, Sword(new Sculpt().Soft(0.015f)
                .Paint(0.52f, 0.56f, 0.64f, 1.75f).Limb(0f, 0f, 0f, 0.03f, -0.125f, 0.01f, 0.042f, 0.036f)
                .Limb(0.03f, -0.125f, 0.01f, 0.02f, -0.22f, 0.07f, 0.038f, 0.034f).Ball(0.02f, -0.235f, 0.085f, 0.042f),
                0.02f, -0.235f, 0.10f, 0.36f, 0.027f)),
            LegL = P("KnightLegL", 0.018f, -0.065f, 0.28f, 0f, new Sculpt().Soft(0.012f)
                .Paint(0.52f, 0.56f, 0.64f, 1.75f).Limb(0f, 0f, 0f, 0f, -0.11f, 0.008f, 0.056f, 0.046f)
                .Ball(0f, -0.125f, 0.03f, 0.042f).Limb(0f, -0.14f, 0f, 0f, -0.225f, 0f, 0.045f, 0.04f).Ball(0f, -0.245f, 0.03f, 0.046f, 0.032f, 0.075f)),
            LegR = P("KnightLegR", 0.018f, 0.065f, 0.28f, 0f, new Sculpt().Soft(0.012f)
                .Paint(0.52f, 0.56f, 0.64f, 1.75f).Limb(0f, 0f, 0f, 0f, -0.11f, 0.008f, 0.056f, 0.046f)
                .Ball(0f, -0.125f, 0.03f, 0.042f).Limb(0f, -0.14f, 0f, 0f, -0.225f, 0f, 0.045f, 0.04f).Ball(0f, -0.245f, 0.03f, 0.046f, 0.032f, 0.075f)),
        };

        static Figure Thief() => new Figure
        {
            Height = 0.78f,
            Body = P("ThiefBody", 0.019f, 0f, 0.27f, 0f, new Sculpt().Soft(0.04f)
                .Paint(0.24f, 0.18f, 0.34f, 0.2f).Limb(0f, 0.02f, 0f, 0f, 0.20f, 0.01f, 0.095f, 0.09f)
                .Limb(0f, 0.20f, -0.04f, 0f, -0.10f, -0.10f, 0.07f, 0.085f)
                .Soft(0.012f).Paint(0.34f, 0.20f, 0.10f, 0.3f).Box(0f, 0.01f, 0f, 0.105f, 0.018f, 0.105f, 0.012f)
                .Limb(-0.08f, 0.21f, 0.05f, 0.08f, 0.02f, 0.085f, 0.015f, 0.015f)
                .Paint(0.80f, 0.62f, 0.22f, 1.7f).Ball(0.02f, 0.01f, 0.105f, 0.02f)
                .Paint(0.52f, 0.40f, 0.22f, 0.2f).Soft(0.02f).Ball(-0.05f, 0.09f, -0.17f, 0.085f, 0.095f, 0.075f).Ball(-0.05f, 0.19f, -0.155f, 0.03f)),
            Head = P("ThiefHead", 0.016f, 0f, 0.52f, 0.01f, new Sculpt().Soft(0.035f)
                .Paint(0.28f, 0.21f, 0.40f, 0.2f).Ball(0f, 0.065f, -0.01f, 0.088f, 0.098f, 0.092f).Limb(0f, 0.12f, -0.05f, 0f, 0.10f, -0.15f, 0.055f, 0.012f)
                .Soft(0.01f).Paint(0.05f, 0.035f, 0.06f, 0.1f).Ball(0f, 0.055f, 0.055f, 0.055f, 0.062f, 0.04f)
                .Paint(0.72f, 0.50f, 0.36f).Ball(0f, 0.035f, 0.075f, 0.034f, 0.035f, 0.026f)
                .Paint(0.90f, 1f, 0.75f, 0.8f, 2.2f).Balls(0.021f, 0.066f, 0.088f, 0.0105f, 0.0085f, 0.01f)),
            ArmL = P("ThiefArmL", 0.016f, -0.10f, 0.46f, 0f, new Sculpt().Soft(0.02f)
                .Paint(0.24f, 0.18f, 0.34f, 0.2f).Limb(0f, 0f, 0f, -0.03f, -0.11f, 0.01f, 0.034f, 0.028f)
                .Limb(-0.03f, -0.11f, 0.01f, -0.015f, -0.20f, 0.06f, 0.028f, 0.024f).Paint(0.72f, 0.50f, 0.36f).Ball(-0.012f, -0.215f, 0.07f, 0.027f)),
            ArmR = P("ThiefArmR", 0.016f, 0.10f, 0.46f, 0f, Sword(new Sculpt().Soft(0.02f)
                .Paint(0.24f, 0.18f, 0.34f, 0.2f).Limb(0f, 0f, 0f, 0.03f, -0.11f, 0.01f, 0.034f, 0.028f)
                .Limb(0.03f, -0.11f, 0.01f, 0.015f, -0.20f, 0.06f, 0.028f, 0.024f).Paint(0.72f, 0.50f, 0.36f).Ball(0.012f, -0.215f, 0.07f, 0.027f),
                0.012f, -0.215f, 0.085f, 0.12f, 0.016f)),
            LegL = P("ThiefLegL", 0.016f, -0.048f, 0.25f, 0f, new Sculpt().Soft(0.02f)
                .Paint(0.19f, 0.15f, 0.20f, 0.2f).Limb(0f, 0f, 0f, 0f, -0.19f, 0f, 0.045f, 0.03f).Paint(0.26f, 0.15f, 0.08f, 0.3f).Ball(0f, -0.217f, 0.025f, 0.035f, 0.03f, 0.065f)),
            LegR = P("ThiefLegR", 0.016f, 0.048f, 0.25f, 0f, new Sculpt().Soft(0.02f)
                .Paint(0.19f, 0.15f, 0.20f, 0.2f).Limb(0f, 0f, 0f, 0f, -0.19f, 0f, 0.045f, 0.03f).Paint(0.26f, 0.15f, 0.08f, 0.3f).Ball(0f, -0.217f, 0.025f, 0.035f, 0.03f, 0.065f)),
        };

        static Figure Lord() => new Figure
        {
            Height = 1.22f,
            Scale = 1.28f,
            Body = P("LordBody", 0.021f, 0f, 0.31f, 0f, new Sculpt().Soft(0.03f)
                .Paint(0.92f, 0.72f, 0.28f, 1.85f).Limb(0f, 0.06f, 0f, 0f, 0.23f, 0f, 0.115f, 0.15f)
                .Soft(0.01f).Balls(0.165f, 0.285f, 0f, 0.09f, 0.07f, 0.08f)
                .Paint(0.90f, 0.90f, 0.95f, 1.85f).Ball(0f, 0.16f, 0.075f, 0.095f, 0.085f, 0.075f)
                .Paint(0.55f, 0.04f, 0.05f, 0.25f).Box(0f, -0.055f, 0f, 0.13f, 0.065f, 0.115f, 0.03f)
                .Soft(0.03f).Limb(-0.08f, 0.25f, -0.13f, -0.12f, -0.23f, -0.24f, 0.055f, 0.035f).Limb(0.08f, 0.25f, -0.13f, 0.12f, -0.23f, -0.24f, 0.055f, 0.035f)
                .Limb(0f, 0.25f, -0.14f, 0f, -0.25f, -0.27f, 0.06f, 0.045f)
                .Paint(0.92f, 0.90f, 0.86f, 0.1f).Limb(-0.13f, 0.27f, -0.07f, 0.13f, 0.27f, -0.07f, 0.055f, 0.055f)
                .Soft(0.005f).Paint(0.35f, 0.65f, 1f, 0.9f, 2.5f).Ball(0f, 0.18f, 0.15f, 0.022f)),
            Head = P("LordHead", 0.017f, 0f, 0.63f, 0f, new Sculpt().Soft(0.012f)
                .Paint(0.80f, 0.58f, 0.44f).Ball(0f, 0.08f, 0f, 0.078f, 0.092f, 0.085f)
                .Paint(0.88f, 0.86f, 0.82f, 0.2f).Soft(0.03f).Ball(0f, 0.025f, 0.055f, 0.066f, 0.06f, 0.05f).Limb(0f, 0f, 0.075f, 0f, -0.075f, 0.09f, 0.04f, 0.012f)
                .Ball(0f, 0.09f, -0.05f, 0.09f, 0.095f, 0.065f)
                .Soft(0.004f).Paint(0.98f, 0.76f, 0.26f, 1.95f).Limb(-0.055f, 0.145f, 0.045f, 0.055f, 0.145f, 0.045f, 0.026f, 0.026f).Limb(-0.07f, 0.145f, 0.03f, -0.065f, 0.145f, -0.065f, 0.026f, 0.026f)
                .Limb(0.07f, 0.145f, 0.03f, 0.065f, 0.145f, -0.065f, 0.026f, 0.026f).Limb(-0.055f, 0.145f, -0.075f, 0.055f, 0.145f, -0.075f, 0.026f, 0.026f)
                .Limb(0f, 0.15f, 0.06f, 0f, 0.245f, 0.072f, 0.022f, 0.004f).Limbs(0.065f, 0.15f, 0.045f, 0.082f, 0.225f, 0.055f, 0.02f, 0.004f)
                .Limbs(0.078f, 0.15f, -0.03f, 0.10f, 0.225f, -0.035f, 0.02f, 0.004f).Limb(0f, 0.15f, -0.085f, 0f, 0.235f, -0.10f, 0.022f, 0.004f)
                .Paint(0.9f, 0.1f, 0.1f, 0.9f, 2f).Ball(0f, 0.15f, 0.078f, 0.014f)
                .Paint(0.10f, 0.20f, 0.55f, 0.9f, 1f).Balls(0.03f, 0.088f, 0.08f, 0.011f, 0.009f, 0.01f)),
            ArmL = P("LordArmL", 0.018f, -0.175f, 0.58f, 0f, new Sculpt().Soft(0.015f)
                .Paint(0.92f, 0.72f, 0.28f, 1.8f).Limb(0f, 0f, 0f, -0.035f, -0.135f, 0.01f, 0.048f, 0.04f)
                .Limb(-0.035f, -0.135f, 0.01f, -0.02f, -0.235f, 0.06f, 0.044f, 0.04f).Paint(0.70f, 0.72f, 0.78f, 1.8f).Ball(-0.018f, -0.26f, 0.07f, 0.045f)),
            ArmR = P("LordArmR", 0.018f, 0.175f, 0.58f, 0f, Sword(new Sculpt().Soft(0.015f)
                .Paint(0.92f, 0.72f, 0.28f, 1.8f).Limb(0f, 0f, 0f, 0.035f, -0.135f, 0.01f, 0.048f, 0.04f)
                .Limb(0.035f, -0.135f, 0.01f, 0.02f, -0.235f, 0.06f, 0.044f, 0.04f).Paint(0.70f, 0.72f, 0.78f, 1.8f).Ball(0.018f, -0.26f, 0.07f, 0.045f),
                0.018f, -0.26f, 0.09f, 0.52f, 0.038f)),
            LegL = P("LordLegL", 0.018f, -0.072f, 0.29f, 0f, new Sculpt().Soft(0.012f)
                .Paint(0.92f, 0.72f, 0.28f, 1.8f).Limb(0f, 0f, 0f, 0f, -0.12f, 0.008f, 0.062f, 0.05f)
                .Ball(0f, -0.13f, 0.035f, 0.046f).Limb(0f, -0.14f, 0f, 0f, -0.235f, 0f, 0.05f, 0.045f).Ball(0f, -0.255f, 0.03f, 0.05f, 0.034f, 0.082f)),
            LegR = P("LordLegR", 0.018f, 0.072f, 0.29f, 0f, new Sculpt().Soft(0.012f)
                .Paint(0.92f, 0.72f, 0.28f, 1.8f).Limb(0f, 0f, 0f, 0f, -0.12f, 0.008f, 0.062f, 0.05f)
                .Ball(0f, -0.13f, 0.035f, 0.046f).Limb(0f, -0.14f, 0f, 0f, -0.235f, 0f, 0.05f, 0.045f).Ball(0f, -0.255f, 0.03f, 0.05f, 0.034f, 0.082f)),
        };

        // ---------------------------------------------------------------- the keeper's hand

        /// <summary>Palm down, fingers towards +z. The fingers curl round their own knuckle.</summary>
        public static Mesh HandPalm => Sweet ? SweetHandPalm : Prop("HandPalm", 0.024f, c => c.Soft(0.05f)
            .Paint(0.74f, 0.47f, 0.34f, 0.40f).Box(0f, 0f, 0f, 0.15f, 0.055f, 0.16f, 0.05f)
            .Limb(0f, 0.005f, -0.14f, 0f, 0.02f, -0.36f, 0.085f, 0.085f)
            .Balls(0.115f, 0.035f, 0.13f, 0.045f, 0.045f, 0.045f).Balls(0.04f, 0.045f, 0.15f, 0.045f, 0.045f, 0.045f)
            .Soft(0.01f).Paint(0.16f, 0.13f, 0.15f, 1.5f).Box(0f, 0.025f, -0.34f, 0.115f, 0.090f, 0.115f, 0.05f)
            .Paint(0.80f, 0.60f, 0.22f, 1.8f).Box(0f, 0.025f, -0.25f, 0.125f, 0.100f, 0.016f, 0.015f).Box(0f, 0.025f, -0.42f, 0.125f, 0.100f, 0.016f, 0.015f)
            .Paint(0.95f, 0.12f, 0.05f, 0.9f, 2.4f).Ball(0f, 0.115f, -0.335f, 0.04f, 0.025f, 0.045f)
            .Paint(0.72f, 0.70f, 0.74f, 1.7f).Limbs(0.11f, 0.03f, -0.34f, 0.20f, 0.06f, -0.38f, 0.026f, 0.004f));

        public static Mesh HandFinger => Sweet ? SweetHandFinger : Prop("HandFinger", 0.0175f, c => c.Soft(0.02f)
            .Paint(0.74f, 0.47f, 0.34f, 0.40f).Limb(0f, 0f, 0f, 0f, 0.02f, 0.12f, 0.042f, 0.036f)
            .Limb(0f, 0.02f, 0.12f, 0f, -0.005f, 0.245f, 0.034f, 0.024f)
            .Paint(0.82f, 0.50f, 0.36f, 0.40f).Ball(0f, 0.03f, 0.12f, 0.036f, 0.03f, 0.036f)
            .Soft(0.006f).Paint(0.13f, 0.10f, 0.10f, 0.95f).Limb(0f, 0.002f, 0.245f, 0f, -0.045f, 0.39f, 0.023f, 0.003f));

        // ---------------------------------------------------------------- props

        public static Mesh Torch => Prop("Torch", 0.013f, c => c.Soft(0.006f)
            .Paint(0.24f, 0.24f, 0.28f, 1.5f).Box(0f, 0f, 0.012f, 0.032f, 0.07f, 0.012f, 0.006f)
            .Limb(0f, -0.04f, 0.02f, 0f, 0.01f, 0.115f, 0.013f, 0.013f).Limb(0f, 0.0f, 0.115f, 0f, 0.035f, 0.115f, 0.042f, 0.046f)
            .Paint(0.33f, 0.19f, 0.09f).Limb(0f, -0.10f, 0.105f, 0f, 0.05f, 0.117f, 0.018f, 0.026f)
            .Paint(0.9f, 0.32f, 0.06f, 0.1f, 2.2f).Ball(0f, 0.065f, 0.118f, 0.032f, 0.022f, 0.032f));

        public static Mesh HeartFlesh => Sweet ? SweetHeartFlesh : Prop("HeartFlesh", 0.034f, c => c.Soft(0.12f)
            .Paint(0.50f, 0.03f, 0.05f, 0.62f, 0.05f).Ball(0.12f, 0.12f, 0f, 0.30f, 0.32f, 0.27f).Ball(-0.15f, 0.09f, 0.02f, 0.27f, 0.29f, 0.25f)
            .Limb(0f, 0f, 0f, 0.05f, -0.42f, 0.03f, 0.25f, 0.05f)
            .Soft(0.05f).Paint(0.42f, 0.03f, 0.06f, 0.8f).Limb(0.05f, 0.32f, -0.02f, 0.16f, 0.56f, -0.05f, 0.095f, 0.075f)
            .Limb(-0.08f, 0.32f, 0f, -0.17f, 0.52f, 0.06f, 0.08f, 0.06f).Limb(0.16f, 0.52f, -0.05f, 0.32f, 0.56f, -0.10f, 0.07f, 0.05f)
            .Soft(0.02f).Paint(1f, 0.10f, 0.03f, 0.9f, 2.6f).Limb(0.05f, 0.30f, 0.24f, 0.12f, 0.02f, 0.285f, 0.018f, 0.014f)
            .Limb(0.12f, 0.02f, 0.285f, 0.04f, -0.22f, 0.21f, 0.014f, 0.009f).Limb(0.10f, 0.08f, 0.285f, 0.31f, -0.03f, 0.17f, 0.013f, 0.007f)
            .Limb(-0.16f, 0.30f, 0.19f, -0.23f, 0.02f, 0.225f, 0.017f, 0.012f).Limb(-0.23f, 0.02f, 0.225f, -0.10f, -0.20f, 0.185f, 0.012f, 0.007f)
            .Limb(-0.14f, 0.28f, -0.19f, -0.18f, -0.04f, -0.22f, 0.017f, 0.012f).Limb(0.20f, 0.28f, -0.19f, 0.22f, -0.08f, -0.19f, 0.017f, 0.010f));

        public static Mesh HeartThrone => Sweet ? SweetHeartThrone : Prop("HeartThrone", 0.04f, c =>
        {
            c.Soft(0.03f).Paint(0.20f, 0.17f, 0.19f, 0.5f).Ball(0f, 0.02f, 0f, 0.66f, 0.11f, 0.66f)
                .Ball(0f, 0.13f, 0f, 0.46f, 0.13f, 0.46f).Ball(0f, 0.27f, 0f, 0.27f, 0.12f, 0.27f);
            for (int i = 0; i < 6; i++)
            {
                var d = Quaternion.Euler(0f, i * 60f + 30f, 0f) * Vector3.forward;
                c.Soft(0.03f).Paint(0.17f, 0.14f, 0.17f, 0.7f)
                    .Limb(d.x * 0.50f, 0.05f, d.z * 0.50f, d.x * 0.66f, 0.50f, d.z * 0.66f, 0.10f, 0.06f)
                    .Limb(d.x * 0.66f, 0.50f, d.z * 0.66f, d.x * 0.45f, 0.95f, d.z * 0.45f, 0.06f, 0.008f)
                    .Soft(0.01f).Paint(0.85f, 0.60f, 0.20f, 1.8f).Limb(d.x * 0.645f, 0.44f, d.z * 0.645f, d.x * 0.66f, 0.50f, d.z * 0.66f, 0.078f, 0.075f);
            }

            return c;
        });

        public static Mesh PortalRing => Prop("PortalRing", 0.045f, c =>
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30f;
                var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                c.Soft(0.015f).Paint(0.24f, 0.21f, 0.30f, 0.4f)
                    .Box(d.x * 0.98f, 0.10f, d.z * 0.98f, 0.225f, 0.13f + 0.03f * (i % 2), 0.13f, 0.045f, 0f, a);
                if (i % 3 != 0) continue;

                c.Soft(0.04f).Paint(0.17f, 0.14f, 0.22f, 0.6f)
                    .Limb(d.x * 1.15f, 0f, d.z * 1.15f, d.x * 1.28f, 0.75f, d.z * 1.28f, 0.17f, 0.10f)
                    .Limb(d.x * 1.28f, 0.75f, d.z * 1.28f, d.x * 0.88f, 1.40f, d.z * 0.88f, 0.10f, 0.012f)
                    .Soft(0.01f).Paint(0.62f, 0.22f, 1f, 0.9f, 3.5f).Ball(d.x * 1.13f, 0.62f, d.z * 1.13f, 0.055f, 0.085f, 0.055f);
            }

            return c;
        });

        public static Mesh GateArch => Prop("GateArch", 0.045f, c =>
        {
            c.Soft(0.015f).Paint(0.62f, 0.62f, 0.66f, 0.4f);
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++)
                    c.Box(s * 0.78f, 0.15f + i * 0.30f, 0f, 0.19f - 0.015f * (i % 2), 0.142f, 0.20f - 0.02f * (i % 2), 0.03f);

            for (int i = 0; i < 7; i++)
            {
                float a = -90f + i * 30f;
                var d = Quaternion.Euler(0f, 0f, -a) * Vector3.up;
                c.Box(d.x * 0.76f, 1.22f + d.y * 0.62f, 0f, 0.18f, 0.16f, 0.17f, 0.03f, 0f, 0f, -a);
            }

            return c.Soft(0.01f).Paint(0.95f, 0.74f, 0.28f, 1.85f).Box(0f, 1.90f, 0.14f, 0.12f, 0.16f, 0.06f, 0.02f)
                .Limb(-0.78f, 1.24f, 0f, -0.78f, 1.27f, 0f, 0.235f, 0.235f).Limb(0.78f, 1.24f, 0f, 0.78f, 1.27f, 0f, 0.235f, 0.235f)
                .Paint(0.45f, 0.70f, 1f, 0.9f, 3f).Ball(0f, 1.90f, 0.20f, 0.05f, 0.07f, 0.03f);
        });

        public static Mesh Nest => Sweet ? SweetNest : Prop("Nest", 0.026f, c =>
        {
            c.Soft(0.03f).Paint(0.46f, 0.32f, 0.13f, 0.1f).Ball(0f, 0f, 0f, 0.30f, 0.055f, 0.30f);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 137.5f, r = 0.29f + 0.05f * DetailTextures.Hash(i, 1, 4);
                var d = Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                var t = Quaternion.Euler(0f, a + 65f + 50f * DetailTextures.Hash(i, 2, 4), 0f) * Vector3.forward * 0.17f;
                float h = 0.035f + 0.075f * DetailTextures.Hash(i, 3, 4);
                float k = 0.75f + 0.5f * DetailTextures.Hash(i, 4, 4);
                c.Soft(0.006f).Paint(0.60f * k, 0.42f * k, 0.17f * k, 0.15f)
                    .Limb(d.x - t.x, h, d.z - t.z, d.x + t.x, h + 0.03f, d.z + t.z, 0.021f, 0.013f);
            }

            return c.Soft(0.01f).Paint(0.86f, 0.80f, 0.66f, 0.5f).Ball(0.24f, 0.13f, 0.20f, 0.062f, 0.058f, 0.068f).Box(0.255f, 0.085f, 0.235f, 0.034f, 0.025f, 0.03f, 0.012f)
                .Paint(0.05f, 0.03f, 0.03f, 0.1f).Ball(0.236f, 0.132f, 0.262f, 0.014f).Ball(0.283f, 0.128f, 0.248f, 0.014f)
                .Paint(0.80f, 0.74f, 0.60f, 0.4f).Limb(-0.30f, 0.09f, 0.10f, -0.20f, 0.11f, 0.26f, 0.016f, 0.016f).Ball(-0.305f, 0.09f, 0.09f, 0.026f).Ball(-0.193f, 0.112f, 0.27f, 0.026f);
        });

        public static Mesh Dummy => Sweet ? SweetDummy : Prop("Dummy", 0.022f, c => c.Soft(0.01f)
            .Paint(0.36f, 0.21f, 0.10f).Limb(0f, 0f, 0f, 0f, 0.62f, 0f, 0.035f, 0.03f).Limb(-0.26f, 0.44f, 0f, 0.26f, 0.44f, 0f, 0.025f, 0.025f)
            .Box(0f, 0.025f, 0f, 0.17f, 0.025f, 0.035f, 0.01f).Box(0f, 0.025f, 0f, 0.035f, 0.025f, 0.17f, 0.01f)
            .Soft(0.03f).Paint(0.62f, 0.46f, 0.22f, 0.1f).Limb(0f, 0.26f, 0f, 0f, 0.46f, 0f, 0.105f, 0.125f).Ball(0f, 0.68f, 0f, 0.085f, 0.09f, 0.085f)
            .Soft(0.006f).Paint(0.30f, 0.17f, 0.08f, 0.3f).Limb(-0.10f, 0.33f, 0.0f, 0.10f, 0.33f, 0f, 0.055f, 0.055f)
            .Paint(0.72f, 0.09f, 0.07f, 0.3f).Ball(0f, 0.40f, 0.115f, 0.062f, 0.062f, 0.02f)
            .Paint(0.90f, 0.85f, 0.72f, 0.3f).Ball(0f, 0.40f, 0.128f, 0.036f, 0.036f, 0.014f)
            .Paint(0.72f, 0.09f, 0.07f, 0.3f).Ball(0f, 0.40f, 0.138f, 0.015f, 0.015f, 0.01f)
            .Paint(0.45f, 0.45f, 0.50f, 1.7f).Ball(0f, 0.745f, 0f, 0.095f, 0.06f, 0.095f));

        /// <summary>The sack an imp shoulders when it is carrying gold.</summary>
        public static Mesh Sack => Prop("Sack", 0.018f, c => c.Soft(0.03f)
            .Paint(0.45f, 0.32f, 0.17f, 0.15f).Ball(0f, 0f, 0f, 0.105f, 0.10f, 0.095f).Ball(0f, 0.095f, 0f, 0.05f, 0.03f, 0.05f)
            .Soft(0.004f).Paint(1f, 0.72f, 0.20f, 1.8f, 0.10f).Ball(0.015f, 0.115f, 0.01f, 0.03f, 0.018f, 0.03f).Ball(-0.025f, 0.11f, -0.01f, 0.026f, 0.018f, 0.026f)
            .Ball(0f, 0.115f, -0.025f, 0.024f, 0.018f, 0.024f));

        // ---------------------------------------------------------------- pictures for the HUD

        public static Mesh IconPick => Sweet ? SweetIconPick : Prop("IconPick", 0.03f, c => c.Soft(0.01f)
            .Paint(0.46f, 0.27f, 0.12f).Limb(-0.42f, -0.46f, 0f, 0.26f, 0.28f, 0f, 0.055f, 0.055f)
            .Paint(0.68f, 0.71f, 0.78f, 1.9f).Limb(0.22f, 0.26f, 0f, -0.34f, 0.42f, 0f, 0.10f, 0.012f).Limb(0.22f, 0.26f, 0f, 0.44f, -0.28f, 0f, 0.10f, 0.012f)
            .Paint(0.90f, 0.66f, 0.24f, 1.8f).Limb(0.17f, 0.18f, 0f, 0.21f, 0.225f, 0f, 0.082f, 0.082f));

        public static Mesh IconBolt => Sweet ? SweetIconBolt : Prop("IconBolt", 0.028f, c => c.Soft(0.01f)
            .Paint(0.55f, 0.80f, 1f, 0.8f, 1.3f).Limb(0.20f, 0.50f, 0f, -0.16f, 0.02f, 0f, 0.055f, 0.105f)
            .Limb(-0.16f, 0.02f, 0f, 0.17f, 0.06f, 0f, 0.09f, 0.09f).Limb(0.17f, 0.06f, 0f, -0.14f, -0.52f, 0f, 0.105f, 0.008f));

        public static Mesh IconHeal => Sweet ? SweetIconHeal : Prop("IconHeal", 0.03f, c => c.Soft(0.05f)
            .Paint(0.16f, 0.72f, 0.30f, 0.9f, 0.45f).Ball(0f, -0.10f, 0f, 0.32f, 0.31f, 0.26f)
            .Soft(0.02f).Paint(0.70f, 0.85f, 0.86f, 0.95f, 0.1f).Limb(0f, 0.14f, 0f, 0f, 0.34f, 0f, 0.12f, 0.10f).Limb(0f, 0.32f, 0f, 0f, 0.35f, 0f, 0.15f, 0.15f)
            .Paint(0.46f, 0.27f, 0.12f).Limb(0f, 0.38f, 0f, 0f, 0.48f, 0f, 0.085f, 0.095f)
            .Soft(0.005f).Paint(0.90f, 1f, 0.90f, 0.5f, 1.6f).Box(0f, -0.09f, 0.255f, 0.045f, 0.15f, 0.03f, 0.015f).Box(0f, -0.09f, 0.255f, 0.15f, 0.045f, 0.03f, 0.015f));

        public static Mesh IconSell => Prop("IconSell", 0.03f, c => c.Soft(0.01f)
            .Paint(0.46f, 0.27f, 0.12f).Limb(-0.40f, -0.44f, 0f, 0.12f, 0.16f, 0f, 0.055f, 0.055f)
            .Paint(0.50f, 0.50f, 0.56f, 1.85f).Box(0.17f, 0.22f, 0f, 0.27f, 0.135f, 0.125f, 0.03f, 0f, 0f, -48f)
            .Paint(1f, 0.74f, 0.22f, 1.9f, 0.1f).Ball(0.26f, -0.30f, 0.05f, 0.17f, 0.17f, 0.045f).Ball(0.02f, -0.40f, 0.10f, 0.12f, 0.12f, 0.04f));

        // ---------------------------------------------------------------- coins

        /// <summary>A heap of loose coins. Three sizes; the amount picks one.</summary>
        public static Mesh Coins(int stage)
        {
            string name = "Coins" + stage;
            if (Props.TryGetValue(name, out var mesh)) return mesh;
            if (Sweet) return SweetHeap(name, stage);

            int count = stage == 0 ? 16 : stage == 1 ? 55 : 130;
            float radius = stage == 0 ? 0.17f : stage == 1 ? 0.31f : 0.42f;
            float height = stage == 0 ? 0.05f : stage == 1 ? 0.17f : 0.36f;

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var colours = new List<Color>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            // A mound underneath, so the pile is not see-through between the coins.
            var mound = new Sculpt().Paint(0.80f, 0.52f, 0.13f, 1.7f).Ball(0f, -0.02f, 0f, radius * 0.92f, height, radius * 0.92f)
                                    .Bake("mound", 0.04f);
            vertices.AddRange(mound.vertices);
            normals.AddRange(mound.normals);
            colours.AddRange(mound.colors);
            uvs.AddRange(mound.uv);
            triangles.AddRange(mound.triangles);
            UnityEngine.Object.Destroy(mound);

            for (int i = 0; i < count; i++)
            {
                float a = i * 2.39996f, r = Mathf.Sqrt((i + 0.5f) / count) * radius * (0.94f + 0.2f * DetailTextures.Hash(i, 5, 9));
                float k = Mathf.Clamp01(1f - r * r / (radius * radius));
                var at = new Vector3(Mathf.Cos(a) * r, Mathf.Sqrt(k) * height * 0.94f + 0.008f, Mathf.Sin(a) * r);
                float slope = 58f * (r / radius) * Mathf.Min(1f, height * 4f);
                var turn = Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f)
                         * Quaternion.Euler(DetailTextures.Hash(i, 1, 9) * 46f - 23f, 0f, -slope + DetailTextures.Hash(i, 2, 9) * 46f - 23f);
                float shade = 0.82f + 0.35f * DetailTextures.Hash(i, 3, 9);
                bool gem = stage > 0 && i % 23 == 7;
                AddCoin(vertices, normals, colours, uvs, triangles, at, turn, gem ? 0.03f : 0.043f, gem ? 0.035f : 0.011f,
                        gem ? (i % 2 == 0 ? new Color(0.75f, 0.03f, 0.08f) : new Color(0.05f, 0.35f, 0.70f))
                            : new Color(1f * shade, 0.56f * shade, 0.10f * shade),
                        gem ? new Vector2(0.95f, 0.5f) : new Vector2(1.85f, 0.03f));
            }

            mesh = new Mesh { name = name, hideFlags = HideFlags.DontUnloadUnusedAsset };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colours);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return Props[name] = mesh;
        }

        static void AddCoin(List<Vector3> vertices, List<Vector3> normals, List<Color> colours, List<Vector2> uvs,
                            List<int> triangles, Vector3 at, Quaternion turn, float r, float thick, Color colour, Vector2 uv)
        {
            const int Sides = 8;
            int first = vertices.Count;
            var up = turn * Vector3.up;

            void Add(Vector3 p, Vector3 n)
            {
                vertices.Add(p);
                normals.Add(n);
                colours.Add(colour);
                uvs.Add(uv);
            }

            Add(at + up * thick, up);
            for (int i = 0; i < Sides; i++)
            {
                float a = i * Mathf.PI * 2f / Sides;
                var d = turn * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Add(at + d * r + up * thick, up);
                Add(at + d * r + up * thick, d);
                Add(at + d * r, d);
            }

            for (int i = 0; i < Sides; i++)
            {
                int a = first + 1 + i * 3, b = first + 1 + (i + 1) % Sides * 3;
                triangles.Add(first); triangles.Add(b); triangles.Add(a);
                triangles.Add(a + 1); triangles.Add(b + 1); triangles.Add(a + 2);
                triangles.Add(b + 1); triangles.Add(b + 2); triangles.Add(a + 2);
            }
        }
    }
}
