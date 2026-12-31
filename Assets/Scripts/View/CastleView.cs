using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>What makes a ring of granite a castle: battlements, colours over the gate and a bell. See <see cref="Fortress"/>.</summary>
    public class CastleView : MonoBehaviour
    {
        /// <summary>The bell that comes home from an outing is a small one.</summary>
        const float BellSize = 2.4f;

        GridManager _grid;
        Exploration _fog;
        DungeonLight _light;
        Material _material;
        Transform _bell;
        float _swing;
        readonly Dictionary<Vector2Int, GameObject> _unseen = new Dictionary<Vector2Int, GameObject>();

        public void Configure(Dungeon game, DungeonLight light, Soundscape sound)
        {
            _grid = game.Grid;
            _fog = game.Fog;
            _light = light;
            _material = new Material(Resources.Load<Shader>("Shaders/DKEntity"));

            var plan = game.State.Fortress;
            for (int a = -Fortress.Wall; a <= Fortress.Wall; a++)
            for (int c = -Fortress.Wall; c <= Fortress.Wall; c++)
            {
                var cell = plan.At(a, c);
                if (_grid.GetTileState(cell.x, cell.y) != TileState.Granite) continue;

                bool byTheGate = a == -Fortress.Wall && Mathf.Abs(c) == 2;
                Put(Models.Battlement, cell, _grid.CellToWorld(cell) + Vector3.up * 0.92f, 0f, 1f);
                if (byTheGate) Put(Models.CastleBanner, cell, _grid.CellToWorld(cell) + Vector3.up * 0.95f, 195f, 1f);
            }

            _bell = Put(Models.Of(Ornament.Bell), game.Fortress.Bell.Cell, _grid.CellToWorld(game.Fortress.Bell.Cell), 195f, BellSize).transform;
            _light.AddLamp(_bell.position, Sweet ? new Color(1.6f, 1.1f, 0.9f) : new Color(1.4f, 0.95f, 0.35f), 5f);
            _light.AddLamp(_grid.CellToWorld(plan.At(-4, 2)), new Color(0.55f, 0.8f, 1.5f), 5f);

            game.Fortress.Bell.Damaged += (_, _) =>
            {
                _swing = 1f;
                sound.Play(Sfx.Bell, _bell.position, 0.9f);
            };
            _fog.Revealed += Show;
            foreach (var cell in new List<Vector2Int>(_unseen.Keys)) Show(cell.x, cell.y);
        }

        void OnDestroy()
        {
            if (_fog != null) _fog.Revealed -= Show;
            Destroy(_material);
        }

        GameObject Put(Mesh mesh, Vector2Int cell, Vector3 at, float yaw, float scale)
        {
            // Everything over one tile hangs together, and comes out of the dark together.
            if (!_unseen.TryGetValue(cell, out var tile))
            {
                _unseen[cell] = tile = new GameObject("Castle");
                tile.transform.SetParent(transform, false);
                tile.SetActive(false);
            }

            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(tile.transform, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = _material;
            return go;
        }

        void Show(int x, int z)
        {
            var cell = new Vector2Int(x, z);
            if (!_fog.IsExplored(cell) || !_unseen.TryGetValue(cell, out var tile)) return;

            tile.SetActive(true);
            _unseen.Remove(cell);
        }

        void Update()
        {
            if (_swing <= 0f) return;

            _swing = Mathf.Max(0f, _swing - Time.deltaTime * 0.7f);
            _bell.localRotation = Quaternion.Euler(0f, 195f, Mathf.Sin(DungeonLight.Clock * 9f) * 7f * _swing);
        }
    }

    public static partial class Models
    {
        /// <summary>Four merlons, one to a corner, so that a row of tiles makes a row of them.</summary>
        public static Mesh Battlement => Sweet ? Gingerbread : Prop("Battlement", 0.034f, c =>
        {
            c.Soft(0.01f).Paint(0.40f, 0.41f, 0.46f, 0.3f);
            for (int i = 0; i < 4; i++) c.Box(i % 2 == 0 ? 0.25f : -0.25f, 0.14f, i < 2 ? 0.25f : -0.25f, 0.14f, 0.20f, 0.14f, 0.025f);
            return c;
        });

        /// <summary>Blue, with the bell on it, so that nobody takes it for one of ours.</summary>
        public static Mesh CastleBanner => Sweet ? SweetBanner : Prop("CastleBanner", 0.02f, c => c.Soft(0.008f)
            .Paint(0.33f, 0.20f, 0.10f, 0.3f).Limb(0f, 0.03f, 0f, 0f, 0.92f, 0f, 0.020f, 0.016f).Limb(-0.17f, 0.84f, 0.02f, 0.17f, 0.84f, 0.02f, 0.014f, 0.014f)
            .Paint(0.10f, 0.24f, 0.62f, 0.2f).Box(0f, 0.60f, 0.028f, 0.150f, 0.235f, 0.012f, 0.008f)
            .Soft(0.004f).Paint(0.95f, 0.72f, 0.24f, 1.6f, 0.15f).Ball(0f, 0.66f, 0.044f, 0.052f, 0.062f, 0.010f).Box(0f, 0.60f, 0.044f, 0.078f, 0.016f, 0.010f, 0.006f).Ball(0f, 0.57f, 0.044f, 0.020f, 0.020f, 0.010f)
            .Paint(0.80f, 0.60f, 0.24f, 1.8f).Limb(0f, 0.92f, 0f, 0f, 1.03f, 0f, 0.026f, 0.003f));

        /// <summary>The same in gingerbread, with icing where the snow would lie and a sweet on each.</summary>
        static Mesh Gingerbread => Prop("Gingerbread", 0.034f, c =>
        {
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? 0.25f : -0.25f, z = i < 2 ? 0.25f : -0.25f;
                c.Soft(0.02f).Ice(0.66f, 0.36f, 0.16f, 0.3f).Box(x, 0.14f, z, 0.15f, 0.20f, 0.15f, 0.04f)
                    .Ice(1f, 0.97f, 0.94f, 0.8f).Box(x, 0.34f, z, 0.16f, 0.045f, 0.16f, 0.04f);
                c.Soft(0.005f);
                if (i % 3 == 0) c.Ice(0.95f, 0.22f, 0.32f, 1.6f);
                else c.Ice(0.35f, 0.78f, 0.42f, 1.6f);
                c.Ball(x, 0.42f, z, 0.075f);
            }

            return c;
        });
    }
}
