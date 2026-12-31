using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DK
{
    /// <summary>
    /// Photographs the game's own models for the interface, so there is no second set of
    /// artwork to keep in step with the first.
    /// </summary>
    public static class Icons
    {
        const int Size = 160;

        static readonly Dictionary<string, RenderTexture> Taken = new Dictionary<string, RenderTexture>();

        /// <summary>See <see cref="Models.Forget"/>.</summary>
        public static void Forget()
        {
            foreach (var picture in Taken.Values)
            {
                picture.Release();
                Object.Destroy(picture);
            }

            Taken.Clear();
        }

        public static Texture Of(PlayerTool tool)
        {
            switch (tool)
            {
                case PlayerTool.Dig: return Shoot("dig", 0f, 0f, Models.IconPick);
                case PlayerTool.BuildTreasury: return Gold;
                case PlayerTool.BuildLair: return Shoot("lair", 42f, 25f, Models.Nest);
                case PlayerTool.BuildTrainingRoom: return Shoot("train", 8f, 195f, Models.Dummy);
                case PlayerTool.Sell: return Shoot("sell", 0f, 0f, Models.IconSell);
                case PlayerTool.Lightning: return Shoot("bolt", 0f, 0f, Models.IconBolt);
                case PlayerTool.Heal: return Shoot("heal", 0f, 0f, Models.IconHeal);
                case PlayerTool.Rally: return Shoot("rally", 8f, 200f, Models.Banner);
                case PlayerTool.BuildHatchery: return Shoot("grub", 52f, 20f, Models.Grub);
                case PlayerTool.BuildLibrary: return Shoot("library", 24f, 200f, Models.Lectern);
                case PlayerTool.BuildWorkshop: return Shoot("workshop", 18f, 205f, Models.Anvil);
                case PlayerTool.BuildGuardPost: return Shoot("guard", 6f, 196f, Models.IconGuard);
                case PlayerTool.BuildBridge: return Shoot("bridge", 40f, 30f, Models.IconBridge);
                case PlayerTool.BuildPrison: return Shoot("prison", 16f, 205f, Models.Cage);
                case PlayerTool.Possess: return Shoot("possess", 0f, 0f, Models.IconEye);
                case PlayerTool.WoodDoor: return Shoot("wood", 8f, 200f, Models.Leaf(DefenceKind.WoodDoor));
                case PlayerTool.IronDoor: return Shoot("iron", 8f, 200f, Models.Leaf(DefenceKind.IronDoor));
                case PlayerTool.SpikeTrap: return Shoot("spikes", 0f, 0f, Models.IconTrap(DefenceKind.SpikeTrap));
                case PlayerTool.FireTrap: return Shoot("fire", 0f, 0f, Models.IconTrap(DefenceKind.FireTrap));
                default: return Imp;
            }
        }

        public static Texture Of(Ornament ornament) =>
            Shoot("ornament " + ornament, ornament == Ornament.Fountain ? 24f : 10f, 200f, Models.Of(ornament));

        public static Texture Gold => Shoot("gold", 28f, 0f, Models.Coins(2));

        public static Texture Crate => Shoot("crate", 24f, 215f, Models.Crate);

        public static Texture Book => Of(PlayerTool.BuildLibrary);

        public static Texture Heart => Shoot("heart", 4f, 180f, Models.HeartFlesh);

        public static Texture Imp => Of(ModelKind.Imp);

        public static Texture Of(ModelKind kind)
        {
            string name = kind.ToString();
            if (Taken.TryGetValue(name, out var taken) && taken != null && taken.IsCreated()) return taken;

            // Head and shoulders, except for the ones that are nothing but body.
            var figure = Models.Get(kind);
            var meshes = new List<Mesh>();
            var joints = new List<Vector3>();
            foreach (var part in new[] { figure.Body, figure.Head, figure.ArmL, figure.ArmR, figure.LegL, figure.LegR })
            {
                if (part.Mesh == null) continue;
                meshes.Add(part.Mesh);
                joints.Add(part.Joint);
            }

            return Shoot(name, 14f, 205f, meshes.ToArray(), joints.ToArray(), kind == ModelKind.Imp ? 0.62f : 0.86f);
        }

        static Texture Shoot(string name, float pitch, float yaw, Mesh mesh) =>
            Shoot(name, pitch, yaw, new[] { mesh }, new[] { Vector3.zero }, 1f);

        static Texture Shoot(string name, float pitch, float yaw, Mesh[] meshes, Vector3[] joints, float crop)
        {
            if (Taken.TryGetValue(name, out var taken) && taken != null && taken.IsCreated()) return taken;

            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32)
            {
                name = "Icon " + name,
                antiAliasing = 4,
                hideFlags = HideFlags.DontUnloadUnusedAsset,
            };

            var material = new Material(Resources.Load<Shader>("Shaders/DKEntity"));
            material.EnableKeyword("DK_STUDIO");
            var turn = Quaternion.Euler(pitch, yaw, 0f);

            // As large as the outline seen from here allows, plus a little air.
            var inverse = Quaternion.Inverse(turn);
            Vector2 low = Vector2.one * 99f, high = Vector2.one * -99f;
            for (int i = 0; i < meshes.Length; i++)
                foreach (var vertex in meshes[i].vertices)
                {
                    Vector2 seen = inverse * (vertex + joints[i]);
                    low = Vector2.Min(low, seen);
                    high = Vector2.Max(high, seen);
                }

            // A crop keeps the top of the figure and lets its feet go.
            var half = (high - low) * 0.5f * crop;
            float reach = Mathf.Max(half.x, half.y) * 1.06f;
            var focus = turn * new Vector3((low.x + high.x) * 0.5f, high.y - half.y, 0f);
            var eye = focus - turn * Vector3.forward * 8f;
            var view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(eye, turn, Vector3.one).inverse;

            // Drawn straight into the picture. A second camera would need the pipeline to be
            // up already, and this runs before the first frame.
            var draw = new CommandBuffer { name = "Icon" };
            draw.SetRenderTarget(target);
            draw.ClearRenderTarget(true, true, Color.clear);
            draw.SetViewProjectionMatrices(view, Matrix4x4.Ortho(-reach, reach, -reach, reach, 0.1f, 20f));
            draw.SetGlobalVector("_WorldSpaceCameraPos", eye);
            for (int i = 0; i < meshes.Length; i++)
                draw.DrawMesh(meshes[i], Matrix4x4.Translate(joints[i]), material, 0, 0);
            Graphics.ExecuteCommandBuffer(draw);
            draw.Release();
            Object.Destroy(material);
            Taken[name] = target;
            return target;
        }
    }
}
