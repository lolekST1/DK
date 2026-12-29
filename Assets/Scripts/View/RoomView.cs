using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// Everything standing on the floor that does not walk: the heart, the portal, the gate,
    /// nests, dummies, heaps of gold, and the torches that light all of it.
    /// </summary>
    public class RoomView : MonoBehaviour
    {
        /// <summary>Closest two torches may hang, in tiles.</summary>
        const float TorchSpacing = 2.9f;

        static readonly Color TorchLight = new Color(3.1f, 1.45f, 0.48f);

        class Torch
        {
            public Vector3 At;
            public Vector2Int Wall;
            public GameObject Go;
        }

        /// <summary>Before <see cref="Configure"/>: whether there are torches, and what stands round the throne.</summary>
        public MapPlan Plan = new MapPlan();

        /// <summary>Before <see cref="Configure"/>: another keeper's things. They come without torches and loose gold, which are the map's, and nobody sees them before the place is found.</summary>
        public bool Foreign;

        /// <summary>What everything of the other keeper's has a touch of.</summary>
        public static readonly Color ForeignTint = new Color(0.72f, 0.30f, 1.35f, 0.42f);

        GridManager _grid;
        RoomManager _rooms;
        LooseGold _loose;
        Larder _larder;
        Workshop _workshop;
        Exploration _fog;
        DungeonLight _light;
        DungeonHeart _heart;
        Fx _fx;

        Material _material, _heartMaterial, _flame, _vortex, _gateVortex;
        GameObject[,] _props, _piles;
        readonly List<Torch> _torches = new List<Torch>();
        Mesh _flames;
        bool _torchesDirty = true;

        Transform _heartFlesh;
        GameObject _portal, _gate, _throne;
        DungeonLight.PointGlow _heartGlow, _portalGlow, _gateGlow;
        float _emberTimer;

        /// <summary>1 at the top of a beat. The sound and the light share it.</summary>
        public float Beat { get; private set; }

        public event System.Action HeartBeat;

        float _beatClock;

        public void Configure(GridManager grid, RoomManager rooms, LooseGold loose, Larder larder, Workshop workshop,
                              Exploration fog, DungeonLight light, DungeonHeart heart, Fx fx)
        {
            _grid = grid;
            _rooms = rooms;
            _loose = loose;
            _larder = larder;
            _workshop = workshop;
            _fog = fog;
            _light = light;
            _heart = heart;
            _fx = fx;

            var shader = Resources.Load<Shader>("Shaders/DKEntity");
            _material = new Material(shader);
            _heartMaterial = new Material(shader);
            if (Foreign)
            {
                _material.SetColor("_Tint", ForeignTint);
                _heartMaterial.SetColor("_Tint", new Color(0.55f, 0.15f, 1.6f, 0.85f));
            }

            _flame = Fx.NewMaterial(1, 1f);
            _vortex = Fx.NewMaterial(2, 1f);
            _vortex.SetColor("_Color", new Color(0.75f, 0.24f, 1.9f));
            _gateVortex = Fx.NewMaterial(2, 1f);
            _gateVortex.SetColor("_Color", new Color(0.45f, 0.85f, 1.8f));

            _props = new GameObject[grid.Width, grid.Depth];
            _piles = new GameObject[grid.Width, grid.Depth];

            BuildHeart();
            BuildPortal();
            if (!Foreign)
            {
                BuildGate();
                BuildFlames();
            }


            for (int x = 0; x < grid.Width; x++)
            for (int z = 0; z < grid.Depth; z++)
            {
                RefreshProp(x, z);
                RefreshPile(x, z);
            }

            rooms.RoomChanged += RefreshProp;
            if (Plan.Dark) rooms.RoomChanged += (x, z) => _torchesDirty = true;
            rooms.TileGoldChanged += RefreshPile;
            if (loose != null) loose.PileChanged += cell => RefreshPile(cell.x, cell.y);
            larder.Changed += cell => ShowGrubs(cell.x, cell.y);
            grid.TileChanged += (x, z) => _torchesDirty = true;
            fog.Revealed += OnRevealed;
        }

        void OnDestroy()
        {
            foreach (var material in new[] { _material, _heartMaterial, _flame, _vortex, _gateVortex }) Destroy(material);
            Destroy(_flames);
        }

        void OnRevealed(int x, int z)
        {
            _torchesDirty = true;
            RefreshProp(x, z);
            RefreshPile(x, z);
        }

        // ---------------------------------------------------------------- landmarks

        GameObject Put(Mesh mesh, Material material, Vector3 at, float yaw = 0f, float scale = 1f, Transform parent = null)
        {
            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent != null ? parent : transform, false);
            go.transform.localPosition = at;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = material;
            return go;
        }

        void BuildHeart()
        {
            var at = _grid.CellToWorld(_rooms.HeartCell);
            _throne = Put(Models.HeartThrone, _material, at);
            _heartFlesh = Put(Models.HeartFlesh, _heartMaterial, at + Vector3.up * 0.86f, 0f, 0.92f).transform;

            // Between the pedestal and the edge of the room, where nobody walks through them.
            for (int i = 0; i < Plan.Upgrades.Count && !Foreign; i++)
            {
                float a = 22.5f + i * 45f;
                Put(Models.Rune((int)Plan.Upgrades[i]), _material, at + Quaternion.Euler(0f, a, 0f) * Vector3.forward * 1.12f, a);
            }

            if (_heart != null && _heart.Destination is Vector2Int refuge)
            {
                var there = _grid.CellToWorld(refuge);
                Put(Models.HeartThrone, _material, there);
                _light.AddLamp(there, new Color(1.5f, 0.95f, 0.35f), 4f);
            }

            // Half baked, so walls stop it, and half live, so it beats.
            _light.AddLamp(at, Foreign ? new Color(0.7f, 0.2f, 1.5f) : new Color(1.5f, 0.17f, 0.09f), 5f);
            _heartGlow = new DungeonLight.PointGlow { At = at + Vector3.up * 1.0f, Range = 4.2f };
            _light.Glows.Add(_heartGlow);
        }

        void BuildPortal()
        {
            if (!_rooms.HasPortal) return;

            var at = _grid.CellToWorld(_rooms.PortalCell);
            _portal = Put(Models.PortalRing, _material, at);
            var disc = Put(Disc(), _vortex, new Vector3(0f, 0.16f, 0f), 0f, 1.75f, _portal.transform);
            disc.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _portalGlow = new DungeonLight.PointGlow { At = at + Vector3.up * 0.9f, Range = 4.5f, On = false };
            _light.Glows.Add(_portalGlow);
            _portal.SetActive(false);
        }

        void BuildGate()
        {
            if (!_rooms.HasHeroGate) return;

            var cell = _rooms.HeroGateCell;
            var at = _grid.CellToWorld(cell);
            // Faces the heart, which is where whatever comes out of it is going.
            var to = _grid.CellToWorld(_rooms.HeartCell) - at;
            float yaw = Mathf.Abs(to.x) > Mathf.Abs(to.z) ? (to.x > 0f ? 90f : -90f) : (to.z > 0f ? 0f : 180f);

            _gate = Put(Models.GateArch, _material, at, yaw);
            var disc = Put(Disc(), _gateVortex, new Vector3(0f, 0.93f, 0f), 0f, 1f, _gate.transform);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            disc.transform.localScale = new Vector3(1.32f, 1f, 1.86f);
            disc.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _gateGlow = new DungeonLight.PointGlow { At = at + Vector3.up, Range = 4f, On = false };
            _light.Glows.Add(_gateGlow);
            _gate.SetActive(false);
        }

        static Mesh _disc;

        /// <summary>A unit square lying flat; the shader rounds it off.</summary>
        static Mesh Disc()
        {
            if (_disc != null) return _disc;

            _disc = new Mesh { name = "Vortex", hideFlags = HideFlags.DontUnloadUnusedAsset };
            _disc.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f),
            };
            _disc.uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right };
            _disc.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            _disc.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            _disc.RecalculateBounds();
            return _disc;
        }

        // ---------------------------------------------------------------- furniture and gold

        void RefreshProp(int x, int z)
        {
            if (_props[x, z] != null) Destroy(_props[x, z]);
            _props[x, z] = null;
            if (!_fog.IsExplored(x, z)) return;

            var at = _grid.CellToWorld(x, z);
            float turn = DetailTextures.Hash(x, z, 31) * 360f;

            switch (_rooms.GetRoom(x, z))
            {
                case RoomType.Lair:
                    _props[x, z] = Put(Models.Nest, _material, at, turn, 0.92f + 0.12f * DetailTextures.Hash(x, z, 32));
                    break;
                case RoomType.TrainingRoom:
                    // Off to one side: whoever trains here stands in the middle of the tile.
                    _props[x, z] = Put(Models.Dummy, _material, at + new Vector3(0.24f, 0f, 0.26f), 200f + turn * 0.12f, 0.95f);
                    break;
                case RoomType.Hatchery:
                    _props[x, z] = Put(Models.Wallow, _material, at, turn);
                    break;
                case RoomType.Library:
                    _props[x, z] = Put(Models.Lectern, _material, at + new Vector3(0.16f, 0f, 0.24f), 180f);
                    break;
                case RoomType.Workshop:
                    _props[x, z] = Put(Models.Anvil, _material, at + new Vector3(0.10f, 0f, 0.26f), 180f, 0.95f);
                    break;
                case RoomType.GuardPost:
                    _props[x, z] = Lang.Sweet ? Put(Models.IconGuard, _material, at + new Vector3(0.12f, 0f, 0.12f), 200f)
                                                  : Put(Models.Banner, _material, at + new Vector3(0.30f, 0f, 0.30f), 200f);
                    break;
                case RoomType.Prison:
                    _props[x, z] = Put(Models.Shackles, _material, at + new Vector3(0.36f, 0f, 0.36f), 225f);
                    break;
                default:
                    return;
            }

            _props[x, z].AddComponent<Pop>();
            ShowGrubs(x, z);
            _cratesShown = -1;
        }

        /// <summary>How many there are is how many can be eaten: what you see is the stock.</summary>
        void ShowGrubs(int x, int z)
        {
            if (_props[x, z] == null || _rooms.GetRoom(x, z) != RoomType.Hatchery) return;

            var bowl = _props[x, z].transform;
            int stock = _larder.StockAt(new Vector2Int(x, z));
            while (bowl.childCount < Larder.GrubsPerTile)
            {
                float a = bowl.childCount * 120f + 40f;
                Put(Models.Grub, _material, Quaternion.Euler(0f, a, 0f) * Vector3.forward * 0.13f + Vector3.up * 0.02f, a + 70f, 1.1f, bowl);
            }

            for (int i = 0; i < bowl.childCount; i++) bowl.GetChild(i).gameObject.SetActive(i < stock);
        }

        int _cratesShown = -1;

        /// <summary>Parts are counted for the workshop as a whole; they are stacked tile by tile.</summary>
        void ShowCrates()
        {
            if (_cratesShown == _workshop.Parts) return;
            _cratesShown = _workshop.Parts;

            int left = _workshop.Parts;
            foreach (var cell in _rooms.TilesOf(RoomType.Workshop))
            {
                var bench = _props[cell.x, cell.y];
                if (bench == null) continue;

                // In the space of a bench that faces the camera, behind whoever is using it.
                while (bench.transform.childCount < Workshop.PartsPerTile)
                {
                    int i = bench.transform.childCount;
                    Put(Models.Crate, _material, new Vector3(i == 1 ? 0.26f : 0.42f, i == 2 ? 0.17f : 0f, i == 1 ? 0.52f : 0.36f), i * 17f, 1f, bench.transform);
                }

                for (int i = 0; i < bench.transform.childCount; i++) bench.transform.GetChild(i).gameObject.SetActive(left-- > 0);
            }
        }

        void RefreshPile(int x, int z)
        {
            int stored = _rooms.GetStoredGold(x, z);
            int loose = _loose != null ? _loose.AmountAt(new Vector2Int(x, z)) : 0;
            bool centre = new Vector2Int(x, z) == _rooms.HeartCell;

            if (stored + loose <= 0 || centre || !_fog.IsExplored(x, z))
            {
                if (_piles[x, z] != null) Destroy(_piles[x, z]);
                _piles[x, z] = null;
                return;
            }

            float fill = Mathf.Clamp01(stored / 250f + loose / 160f);
            int stage = fill < 0.16f ? 0 : fill < 0.6f ? 1 : 2;
            float scale = stage == 0 ? 0.8f + fill * 2f : stage == 1 ? 0.72f + fill * 0.55f : 0.72f + fill * 0.36f;
            var mesh = Models.Coins(stage);

            var pile = _piles[x, z];
            if (pile == null)
            {
                // Gold in the heart room lies at its edge, clear of the pedestal.
                var offset = Vector3.zero;
                if (_rooms.GetRoom(x, z) == RoomType.DungeonHeart)
                {
                    var out2 = new Vector2Int(x, z) - _rooms.HeartCell;
                    offset = new Vector3(out2.x, 0f, out2.y) * 0.17f;
                }

                pile = _piles[x, z] = Put(mesh, _material, _grid.CellToWorld(x, z) + offset, DetailTextures.Hash(x, z, 33) * 360f);
            }

            pile.GetComponent<MeshFilter>().sharedMesh = mesh;
            pile.transform.localScale = Vector3.one * scale;
        }

        // ---------------------------------------------------------------- torches

        static readonly Vector2Int[] Sides = { Vector2Int.up, Vector2Int.right, Vector2Int.left, Vector2Int.down };

        /// <summary>
        /// Hangs a torch wherever a stretch of wall has gone dark. Ones already up stay where
        /// they are unless the wall behind them has been dug away.
        /// </summary>
        void RefreshTorches()
        {
            for (int i = _torches.Count - 1; i >= 0; i--)
            {
                var floor = _grid.WorldToCell(_torches[i].At);
                if (_light.LooksSolid(_torches[i].Wall.x, _torches[i].Wall.y) &&
                    (floor == _torches[i].Wall || !_light.LooksSolid(floor.x, floor.y)) && Burns(floor)) continue;
                Destroy(_torches[i].Go);
                _light.RemoveLamp(_torches[i].At);
                _torches.RemoveAt(i);
            }

            for (int x = 0; x < _grid.Width; x++)
            for (int z = 0; z < _grid.Depth; z++)
            {
                if (_light.LooksSolid(x, z) || !Burns(new Vector2Int(x, z))) continue;

                int first = (int)(DetailTextures.Hash(x, z, 41) * 4f);
                for (int s = 0; s < 4; s++)
                {
                    var side = Sides[(first + s) % 4];
                    var wall = new Vector2Int(x, z) + side;
                    if (!_light.LooksSolid(wall.x, wall.y)) continue;

                    var at = _grid.CellToWorld(x, z) + new Vector3(side.x, 0f, side.y) * 0.40f + Vector3.up * 0.60f;
                    if (!FarFromOthers(at)) continue;

                    HangTorch(at, wall, side);
                    break;
                }
            }

            RebuildFlames();
        }

        /// <summary>Without torches there is only the light of a guard post or the heart, and it reaches as far as creatures can see by it.</summary>
        bool Burns(Vector2Int cell) => !Plan.Dark || _rooms.IsLit(cell);

        bool FarFromOthers(Vector3 at)
        {
            for (int i = 0; i < _torches.Count; i++)
                if ((_torches[i].At - at).sqrMagnitude < TorchSpacing * TorchSpacing) return false;

            return true;
        }

        void HangTorch(Vector3 at, Vector2Int wall, Vector2Int side)
        {
            float yaw = Mathf.Atan2(-side.x, -side.y) * Mathf.Rad2Deg;
            var go = Put(Models.Torch, _material, at + new Vector3(side.x, 0f, side.y) * 0.08f, yaw, 1.15f);
            _torches.Add(new Torch { At = at, Wall = wall, Go = go });
            _light.AddLamp(at, TorchLight, 5.2f);
        }

        void BuildFlames()
        {
            _flames = new Mesh { name = "Flames" };
            _flames.MarkDynamic();
            var go = new GameObject("Flames", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = _flames;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _flame;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        void RebuildFlames()
        {
            int n = _torches.Count;
            var vertices = new Vector3[n * 4];
            var colours = new Color[n * 4];
            var corner = new Vector2[n * 4];
            var extra = new Vector2[n * 4];
            var triangles = new int[n * 6];

            for (int i = 0; i < n; i++)
            {
                var wall = _torches[i].Wall;
                var into = _torches[i].At - _grid.CellToWorld(wall);
                into.y = 0f;
                var tip = _torches[i].At + into.normalized * 0.055f + Vector3.up * 0.10f;

                for (int k = 0; k < 4; k++)
                {
                    int v = i * 4 + k;
                    vertices[v] = tip;
                    colours[v] = Color.white;
                    corner[v] = new Vector2(k & 1, k >> 1);
                    extra[v] = new Vector2(0.62f, DetailTextures.Hash(wall.x, wall.y, 42));
                }

                int t = i * 6, b = i * 4;
                triangles[t] = b; triangles[t + 1] = b + 2; triangles[t + 2] = b + 1;
                triangles[t + 3] = b + 1; triangles[t + 4] = b + 2; triangles[t + 5] = b + 3;
            }

            _flames.Clear();
            _flames.vertices = vertices;
            _flames.colors = colours;
            _flames.uv = corner;
            _flames.uv2 = extra;
            _flames.triangles = triangles;
            _flames.bounds = new Bounds(_grid.Center, new Vector3(_grid.Width + 4f, 6f, _grid.Depth + 4f));
        }

        // ---------------------------------------------------------------- every frame

        void Update()
        {
            if (_torchesDirty && !Foreign)
            {
                _torchesDirty = false;
                RefreshTorches();
            }

            TickHeart();
            TickLandmarks();
            if (_workshop != null) ShowCrates();

            _emberTimer -= Time.deltaTime;
            if (_emberTimer <= 0f && _torches.Count > 0)
            {
                _emberTimer = 1.3f / _torches.Count;
                var torch = _torches[Random.Range(0, _torches.Count)];
                _fx.Burst(FxKind.Motes, torch.At + Vector3.up * 0.25f, 1, new Color(2.2f, 0.8f, 0.2f, 1f), 0.35f, 0.035f, 1.4f, 1.2f, 0.05f);
            }
        }

        void TickHeart()
        {
            // Hurt hearts race.
            float rate = 0.95f + (_heart != null ? _heart.Damage * 1.3f : 0f);
            float before = _beatClock;
            _beatClock += Time.unscaledDeltaTime * rate;
            bool alive = _heart == null || _heart.IsAlive;
            if (alive && (int)before != (int)_beatClock) HeartBeat?.Invoke();

            float t = _beatClock % 1f;
            Beat = Mathf.Exp(-t * 9f) + 0.65f * Mathf.Exp(-Mathf.Abs(t - 0.22f) * 13f);
            if (!alive) Beat = 0f;

            float life = _heart != null ? 1f - _heart.Damage * 0.6f : 1f;
            _heartFlesh.localScale = new Vector3(1f + Beat * 0.09f, 1f + Beat * 0.05f, 1f + Beat * 0.09f) * 0.92f;
            if (_heart != null)
            {
                var at = _heart.transform.position;
                _heartFlesh.position = at + Vector3.up * (0.86f + (_heart.IsMoving ? 0.06f * Mathf.Sin(DungeonLight.Clock * 5f) : 0f));
                _heartGlow.At = at + Vector3.up;
            }

            _heartFlesh.localRotation = Quaternion.Euler(0f, Mathf.Sin(DungeonLight.Clock * 0.3f) * 14f, 0f);
            _heartMaterial.SetFloat("_Glow", alive ? (0.45f + Beat * 1.3f) * life : 0f);
            _heartGlow.Colour = (Foreign ? new Color(1.5f, 0.35f, 3.4f) : Lang.Sweet ? new Color(2.4f, 1.3f, 1.6f) : new Color(3.4f, 0.32f, 0.14f)) * (alive ? (0.22f + Beat * 0.85f) * life : 0f);
        }

        void TickLandmarks()
        {
            bool found = !Foreign || _fog.IsExplored(_rooms.HeartCell);
            if (_throne.activeSelf != found || _heartGlow.On != found)
            {
                _throne.SetActive(found);
                _heartFlesh.gameObject.SetActive(found);
                _heartGlow.On = found;
            }

            if (_portal != null)
            {
                if (!_portal.activeSelf && _fog.IsExplored(_rooms.PortalCell)) _portal.SetActive(_portalGlow.On = true);
                if (_portal.activeSelf)
                {
                    _portalGlow.Colour = new Color(1.5f, 0.42f, 3.4f) * (0.85f + 0.2f * Mathf.Sin(DungeonLight.Clock * 1.9f));
                    if (Random.value < Time.deltaTime * 5f)
                        _fx.Burst(FxKind.Motes, _portal.transform.position + Vector3.up * 0.2f, 1, new Color(1.0f, 0.35f, 2.2f, 1f), 0.5f, 0.07f, 2f, 1.3f, 0.7f);
                }
            }

            if (_gate == null) return;
            if (!_gate.activeSelf && _fog.IsExplored(_rooms.HeroGateCell)) _gate.SetActive(_gateGlow.On = true);
            _gateGlow.Colour = new Color(0.7f, 1.35f, 2.6f) * (0.8f + 0.15f * Mathf.Sin(DungeonLight.Clock * 1.3f));
        }
    }
}
