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

        /// <summary>A layer nothing else in the project uses.</summary>
        const int Layer = 31;

        static readonly Dictionary<string, RenderTexture> Taken = new Dictionary<string, RenderTexture>();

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
                default: return Imp;
            }
        }

        public static Texture Gold => Shoot("gold", 28f, 0f, Models.Coins(2));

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

            var stage = new GameObject("Studio");
            stage.transform.position = new Vector3(0f, -500f, 0f);
            var material = new Material(Resources.Load<Shader>("Shaders/DKEntity"));

            var bounds = new Bounds();
            for (int i = 0; i < meshes.Length; i++)
            {
                var part = new GameObject("Part", typeof(MeshFilter), typeof(MeshRenderer)) { layer = Layer };
                part.transform.SetParent(stage.transform, false);
                part.transform.localPosition = joints[i];
                part.GetComponent<MeshFilter>().sharedMesh = meshes[i];
                var renderer = part.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (i == 0) bounds = renderer.bounds;
                else bounds.Encapsulate(renderer.bounds);
            }

            var lens = new GameObject("Lens").AddComponent<Camera>();
            lens.transform.SetParent(stage.transform, false);
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Color.clear;
            lens.cullingMask = 1 << Layer;
            lens.orthographic = true;
            lens.allowHDR = false;
            lens.nearClipPlane = 0.1f;
            lens.farClipPlane = 20f;
            lens.targetTexture = target;
            lens.enabled = false;

            var turn = Quaternion.Euler(pitch, yaw, 0f);
            // As large as the outline seen from here allows, plus a little air.
            var inverse = Quaternion.Inverse(turn);
            var half = Vector2.zero;
            for (int i = 0; i < 8; i++)
            {
                var corner = inverse * Vector3.Scale(bounds.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 1 & 2) - 1));
                half = Vector2.Max(half, new Vector2(Mathf.Abs(corner.x), Mathf.Abs(corner.y)));
            }

            lens.orthographicSize = Mathf.Max(half.x, half.y) * 0.93f * crop;
            var focus = bounds.center + Vector3.up * (bounds.extents.y * (1f - crop) * 0.8f);
            lens.transform.SetPositionAndRotation(focus - turn * Vector3.forward * 8f, turn);

            Shader.SetGlobalVector("_DKStudio", new Vector4(1f, 0f, 0f, 0f));
            lens.Render();
            Shader.SetGlobalVector("_DKStudio", Vector4.zero);

            // Not at the end of the frame: the next one to be photographed would be in the shot.
            Object.DestroyImmediate(stage);
            Object.DestroyImmediate(material);
            Taken[name] = target;
            return target;
        }
    }
}
