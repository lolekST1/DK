using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// What the shaders know about the dungeon: which tiles are solid, marked, gold and seen,
    /// what room each one is, and how much torchlight reaches it.
    ///
    /// Torchlight is baked here on the CPU, into one small texture, with walls blocking it.
    /// Forty real-time shadowed lights are not affordable in a browser; a texture lookup is,
    /// and light that stops at corners is most of what makes a tunnel look like one. Digging
    /// re-bakes only the patch around the hole.
    /// </summary>
    public class DungeonLight : MonoBehaviour
    {
        /// <summary>Tiles of scenery rock around the playable map.</summary>
        public const int Border = 8;

        /// <summary>Baked light samples along one tile.</summary>
        const int Texels = 4;

        const int MaxPoints = 8;

        struct Lamp
        {
            public Vector2 At;
            public Color Colour;
            public float Range;
        }

        struct Spark
        {
            public Vector3 At;
            public Color Colour;
            public float Range;
            public float Life;
            public float Age;
        }

        GridManager _grid;
        RoomManager _rooms;

        /// <summary>The other keeper's rooms, or null. Before <see cref="Configure"/>.</summary>
        public RoomManager Theirs;
        Exploration _fog;

        int _w, _d;
        Texture2D _map, _roomIds, _light;
        Color32[] _mapPixels, _roomPixels, _lightPixels;
        Color[] _baked;
        float[] _seen;
        bool _mapDirty, _roomsDirty, _fading;

        readonly List<Lamp> _lamps = new List<Lamp>();
        readonly List<Spark> _sparks = new List<Spark>();
        readonly Vector4[] _pointPos = new Vector4[MaxPoints];
        readonly Vector4[] _pointCol = new Vector4[MaxPoints];

        RectInt _dirtyLight;
        bool _lightDirty;

        /// <summary>Lights that are always there and move or pulse: the heart, the portal, the gate.</summary>
        public readonly List<PointGlow> Glows = new List<PointGlow>();

        public class PointGlow
        {
            public Vector3 At;
            public Color Colour;
            public float Range;
            public bool On = true;
        }

        public static float Clock { get; private set; }

        public void Configure(GridManager grid, RoomManager rooms, Exploration fog)
        {
            _grid = grid;
            _rooms = rooms;
            _fog = fog;
            _w = grid.Width + Border * 2;
            _d = grid.Depth + Border * 2;

            _map = NewTexture(_w, _d, FilterMode.Bilinear, "DK_Map");
            _roomIds = NewTexture(_w, _d, FilterMode.Point, "DK_Rooms");
            _light = NewTexture(_w * Texels, _d * Texels, FilterMode.Bilinear, "DK_Light");
            _mapPixels = new Color32[_w * _d];
            _roomPixels = new Color32[_w * _d];
            _lightPixels = new Color32[_w * _d * Texels * Texels];
            _baked = new Color[_lightPixels.Length];
            _seen = new float[_w * _d];

            for (int x = -Border; x < grid.Width + Border; x++)
            for (int z = -Border; z < grid.Depth + Border; z++)
            {
                if (fog.IsExplored(x, z)) _seen[Index(x, z)] = 1f;
                WriteMap(x, z, 0f);
                WriteRoom(x, z);
                LightLava(x, z);
            }

            _mapDirty = _roomsDirty = true;
            MarkLight(new RectInt(0, 0, _w, _d));

            grid.TileChanged += OnTileChanged;
            rooms.RoomChanged += OnRoomChanged;
            if (Theirs != null) Theirs.RoomChanged += OnRoomChanged;
            fog.Revealed += OnRevealed;
            fog.FalseMarkChanged += (x, z) => WriteMap(x, z, 0f);

            Shader.SetGlobalVector("_DKMapSize", new Vector4(_w, _d, Border, 0f));
            Shader.SetGlobalTexture("_DKMap", _map);
            Shader.SetGlobalTexture("_DKRooms", _roomIds);
            Shader.SetGlobalTexture("_DKLight", _light);
            Shader.SetGlobalTexture("_DKDetail", DetailTextures.Detail);
            Shader.SetGlobalTexture("_DKDetailN", DetailTextures.Slope);
            SetHover(default, 0f, false, Color.clear);
            LateUpdate();
        }

        void OnDestroy()
        {
            // Textures made at runtime outlive the scene unless somebody says otherwise.
            Destroy(_map);
            Destroy(_roomIds);
            Destroy(_light);
        }

        static Texture2D NewTexture(int w, int h, FilterMode filter, string name) =>
            new Texture2D(w, h, TextureFormat.RGBA32, false, true)
            {
                name = name,
                filterMode = filter,
                wrapMode = TextureWrapMode.Clamp,
            };

        int Index(int x, int z) => (z + Border) * _w + x + Border;

        /// <summary>Rock as far as anybody can tell: solid, or not seen yet.</summary>
        public bool LooksSolid(int x, int z) => !_grid.IsOpen(x, z) || !_fog.IsExplored(x, z);

        public bool IsKnown(int x, int z) => _fog.IsExplored(x, z);

        // ---------------------------------------------------------------- map textures

        void WriteMap(int x, int z, float progress)
        {
            int i = Index(x, z);
            bool known = _fog.IsExplored(x, z);
            bool marked = _fog.LooksMarked(x, z);
            _mapPixels[i] = new Color32(
                (byte)(LooksSolid(x, z) ? 255 : 0),
                (byte)(marked ? 128 + progress * 127f : 0f),
                (byte)(known && _grid.GetTileState(x, z) == TileState.GoldSeam ? 255 : 0),
                (byte)(_seen[i] * 255f));
            _mapDirty = true;
        }

        void WriteRoom(int x, int z)
        {
            _roomPixels[Index(x, z)] = new Color32(_fog.IsExplored(x, z) ? Ground(x, z) : (byte)0, 0, 0, 255);
            _roomsDirty = true;
        }

        /// <summary>The room, or for ground no room goes on a number of its own that the shaders know.</summary>
        byte Ground(int x, int z)
        {
            switch (_grid.GetTileState(x, z))
            {
                case TileState.Water: return 20;
                case TileState.Lava: return 21;
                case TileState.Granite: return 22;
                default:
                    var room = _rooms.GetRoom(x, z);
                    return (byte)(room == RoomType.None && Theirs != null ? Theirs.GetRoom(x, z) : room);
            }
        }

        /// <summary>Lava is its own torch, once somebody has seen it.</summary>
        void LightLava(int x, int z)
        {
            if (_grid.GetTileState(x, z) == TileState.Lava && _fog.IsExplored(x, z) && (x + z) % 2 == 0)
                AddLamp(new Vector3(x + 0.5f, 0f, z + 0.5f), Lang.Sweet ? new Color(0.5f, 0.3f, 0.2f) : new Color(1.9f, 0.52f, 0.09f), 3.4f);
        }

        /// <summary>Opens the cracks in a tile as an imp works through it, 0 to 1.</summary>
        public void SetDigProgress(Vector2Int cell, float progress)
        {
            if (_grid.InBounds(cell.x, cell.y)) WriteMap(cell.x, cell.y, progress);
        }

        public void SetHover(Vector3 centre, float halfExtent, bool circle, Color colour)
        {
            Shader.SetGlobalVector("_DKHover",
                new Vector4(centre.x, centre.z, halfExtent, halfExtent <= 0f ? 0f : circle ? 2f : 1f));
            Shader.SetGlobalColor("_DKHoverColor", colour);
        }

        void OnTileChanged(int x, int z)
        {
            WriteMap(x, z, 0f);
            WriteRoom(x, z);
            MarkLight(Around(x, z));
        }

        void OnRoomChanged(int x, int z) => WriteRoom(x, z);

        void OnRevealed(int x, int z)
        {
            WriteMap(x, z, 0f);
            WriteRoom(x, z);
            _fading = true;
            LightLava(x, z);
            if (_grid.IsOpen(x, z)) MarkLight(Around(x, z));
        }

        // ---------------------------------------------------------------- lights

        const int BakeReach = 6;

        static RectInt Around(int x, int z) =>
            new RectInt(x + Border - BakeReach, z + Border - BakeReach, BakeReach * 2 + 1, BakeReach * 2 + 1);

        void MarkLight(RectInt tiles)
        {
            if (_lightDirty)
            {
                var min = Vector2Int.Min(_dirtyLight.min, tiles.min);
                var max = Vector2Int.Max(_dirtyLight.max, tiles.max);
                tiles = new RectInt(min, max - min);
            }

            _dirtyLight = tiles;
            _dirtyLight.ClampToBounds(new RectInt(0, 0, _w, _d));
            _lightDirty = true;
        }

        public void AddLamp(Vector3 at, Color colour, float range)
        {
            _lamps.Add(new Lamp { At = new Vector2(at.x, at.z), Colour = colour, Range = Mathf.Min(range, BakeReach) });
            MarkLight(Around(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.z)));
        }

        public void RemoveLamp(Vector3 at)
        {
            _lamps.RemoveAll(l => (l.At - new Vector2(at.x, at.z)).sqrMagnitude < 0.01f);
            MarkLight(Around(Mathf.FloorToInt(at.x), Mathf.FloorToInt(at.z)));
        }

        /// <summary>A light that is only there for a moment: a spell, a blow, a coin landing.</summary>
        public void Flash(Vector3 at, Color colour, float range, float life)
        {
            // ponytail: oldest goes first when there are more flashes than slots.
            if (_sparks.Count >= MaxPoints) _sparks.RemoveAt(0);
            _sparks.Add(new Spark { At = at, Colour = colour, Range = range, Life = life });
        }

        void Bake(RectInt tiles)
        {
            int x0 = tiles.xMin * Texels, x1 = tiles.xMax * Texels;
            int z0 = tiles.yMin * Texels, z1 = tiles.yMax * Texels;
            int stride = _w * Texels;

            for (int z = z0; z < z1; z++)
            for (int x = x0; x < x1; x++)
                _baked[z * stride + x] = Color.clear;

            foreach (var lamp in _lamps)
            {
                float lx = (lamp.At.x + Border) * Texels, lz = (lamp.At.y + Border) * Texels;
                float reach = lamp.Range * Texels;
                int fx = Mathf.Max(x0, Mathf.FloorToInt(lx - reach)), tx = Mathf.Min(x1, Mathf.CeilToInt(lx + reach));
                int fz = Mathf.Max(z0, Mathf.FloorToInt(lz - reach)), tz = Mathf.Min(z1, Mathf.CeilToInt(lz + reach));

                for (int z = fz; z < tz; z++)
                for (int x = fx; x < tx; x++)
                {
                    float dx = (x + 0.5f - lx) / Texels, dz = (z + 0.5f - lz) / Texels;
                    float d2 = dx * dx + dz * dz;
                    float k = 1f - d2 / (lamp.Range * lamp.Range);
                    if (k <= 0f) continue;

                    float light = k * k / (0.35f + d2 * 0.55f) * Through(lamp.At, dx, dz, Mathf.Sqrt(d2));
                    if (light < 0.002f) continue;

                    int i = z * stride + x;
                    var c = _baked[i];
                    c.r += lamp.Colour.r * light;
                    c.g += lamp.Colour.g * light;
                    c.b += lamp.Colour.b * light;
                    _baked[i] = c;
                }
            }

            for (int z = z0; z < z1; z++)
            for (int x = x0; x < x1; x++)
            {
                int i = z * stride + x;
                var c = _baked[i];
                _lightPixels[i] = new Color32(Encode(c.r), Encode(c.g), Encode(c.b), (byte)(Openness(x, z) * 255f));
            }

            _light.SetPixels32(_lightPixels);
            _light.Apply(false);
        }

        static byte Encode(float v) => (byte)(Mathf.Sqrt(Mathf.Min(v, 4f) * 0.25f) * 255f);

        /// <summary>
        /// What is left of the light after the rock between here and the lamp. It fades through
        /// stone rather than stopping dead, which gives soft shadow edges and lets a torch
        /// spill a little onto the top of its own wall.
        /// </summary>
        float Through(Vector2 from, float dx, float dz, float distance)
        {
            const float Step = 0.22f;
            int steps = (int)(distance / Step);
            if (steps == 0) return 1f;

            float ix = dx / steps, iz = dz / steps;
            float x = from.x, z = from.y;
            int blocked = 0;

            for (int i = 0; i < steps; i++)
            {
                x += ix;
                z += iz;
                if (_mapPixels[Index(Mathf.FloorToInt(x), Mathf.FloorToInt(z))].r > 0) blocked++;
                if (blocked > 9) return 0f;
            }

            return Mathf.Exp(-blocked * Step * 2.6f);
        }

        /// <summary>1 in the open, falling towards the foot of a wall.</summary>
        float Openness(int tx, int tz)
        {
            float x = (tx + 0.5f) / Texels, z = (tz + 0.5f) / Texels;
            int solid = 0;

            for (int i = -1; i <= 1; i++)
            for (int j = -1; j <= 1; j++)
            {
                int cx = Mathf.Clamp((int)(x + i * 0.42f), 0, _w - 1);
                int cz = Mathf.Clamp((int)(z + j * 0.42f), 0, _d - 1);
                if (_mapPixels[cz * _w + cx].r > 0) solid++;
            }

            return 1f - solid / 9f * 0.95f;
        }

        // ---------------------------------------------------------------- every frame

        void LateUpdate()
        {
            Clock += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            Shader.SetGlobalFloat("_DKClock", Clock);

            if (_fading) FadeIn();

            if (_lightDirty)
            {
                Bake(_dirtyLight);
                _lightDirty = false;
            }

            if (_mapDirty)
            {
                _map.SetPixels32(_mapPixels);
                _map.Apply(false);
                _mapDirty = false;
            }

            if (_roomsDirty)
            {
                _roomIds.SetPixels32(_roomPixels);
                _roomIds.Apply(false);
                _roomsDirty = false;
            }

            UploadPoints();
        }

        /// <summary>Newly seen tiles come out of the dark instead of switching on.</summary>
        void FadeIn()
        {
            _fading = false;
            float step = Time.unscaledDeltaTime * 1.8f;

            for (int x = 0; x < _grid.Width; x++)
            for (int z = 0; z < _grid.Depth; z++)
            {
                int i = Index(x, z);
                if (_seen[i] >= 1f || !_fog.IsExplored(x, z)) continue;

                _seen[i] = Mathf.Min(1f, _seen[i] + step);
                _mapPixels[i].a = (byte)(_seen[i] * 255f);
                _mapDirty = _fading = true;
            }
        }

        void UploadPoints()
        {
            int n = 0;

            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                var s = _sparks[i];
                s.Age += Time.unscaledDeltaTime;
                _sparks[i] = s;
                if (s.Age >= s.Life) _sparks.RemoveAt(i);
                else if (n < MaxPoints) Put(ref n, s.At, s.Colour * (1f - s.Age / s.Life), s.Range);
            }

            for (int i = 0; i < Glows.Count && n < MaxPoints; i++)
                if (Glows[i].On) Put(ref n, Glows[i].At, Glows[i].Colour, Glows[i].Range);

            for (int i = n; i < MaxPoints; i++) _pointPos[i] = Vector4.zero;

            Shader.SetGlobalVectorArray("_DKPointPos", _pointPos);
            Shader.SetGlobalVectorArray("_DKPointCol", _pointCol);
        }

        void Put(ref int n, Vector3 at, Color colour, float range)
        {
            _pointPos[n] = new Vector4(at.x, at.y, at.z, range);
            _pointCol[n] = colour;
            n++;
        }
    }
}
