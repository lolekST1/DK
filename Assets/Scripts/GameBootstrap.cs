using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace DK
{
    /// <summary>
    /// The only thing that needs to exist in the scene. Creates and wires the whole game at
    /// runtime — rules first, then everything that draws, plays or reads them — so a fresh
    /// clone runs with no Inspector work beyond opening the scene and pressing Play.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameBootstrap : MonoBehaviour
    {
        // Deliberately not serialized. A public field on a component is copied into the scene
        // asset the first time it is saved, and from then on the scene wins: changing a default
        // here would leave a clone still running the old number, with nothing on screen to say
        // why. Every other balance figure in this project lives in code — RoomCatalog,
        // CreatureCatalog, HeroCatalog, RunSettings — and these do too.

        // --- grid ---
        // 32x32 holds roughly a hundred gold seams. At 20x20 a single raid could take most of
        // what the dungeon had mined, and there was not enough left in the rock to recover
        // before payday came round again.
        [NonSerialized] public int GridWidth = 32;
        [NonSerialized] public int GridDepth = 32;
        [NonSerialized] public int StartingChamberRadius = 2;

        // --- portal ---
        [NonSerialized] public int PortalRadius = 1;
        [NonSerialized] public float CreatureSpawnInterval = 20f;
        [NonSerialized] public float PaydayInterval = 90f;
        [NonSerialized] public int MaxCreatures = 12;

        // --- heroes ---
        [NonSerialized] public int HeroGateRadius = 1;
        [NonSerialized] public int MaxHeroes = 10;
        [NonSerialized] public int WavesBeforeLord = 10;
        [NonSerialized] public int HeartHealth = DungeonHeart.DefaultHealth;

        // --- buried treasure ---
        [NonSerialized] public int Caches = 3;
        [NonSerialized] public int CacheGold = 120;

        // --- imps ---
        // More ground to cover, so more diggers. Still one crew, still one queue.
        [NonSerialized] public int ImpCount = 6;
        [NonSerialized] public float ImpMoveSpeed = 3.0f;
        [NonSerialized] public float ImpDigDuration = 1.2f;

        public int Seed { get; private set; }
        public GridManager Grid { get; private set; }
        public Exploration Fog { get; private set; }
        public RoomManager Rooms { get; private set; }
        public LooseGold Spillage { get; private set; }
        public ResourceManager Economy { get; private set; }
        public IReadOnlyList<ImpAI> Imps => _imps;
        public CreatureManager Creatures { get; private set; }
        public HeroManager Heroes { get; private set; }
        public Battlefield Battlefield { get; private set; }
        public DungeonHeart Heart { get; private set; }
        public Research Research { get; private set; }
        public Workshop Workshop { get; private set; }
        public Larder Larder { get; private set; }
        public Defences Defences { get; private set; }
        public GameDirector Director { get; private set; }
        public EvilHand Hand { get; private set; }
        public Spellbook Spells { get; private set; }
        public CameraRig Rig { get; private set; }
        public PlayerTools Tools { get; private set; }

        readonly List<ImpAI> _imps = new List<ImpAI>();
        readonly Dictionary<Vector2Int, int> _caches = new Dictionary<Vector2Int, int>();
        List<Vector2Int> _homes;
        Fx _fx;
        VolumeProfile _look;

        void Awake()
        {
            RunSettings.LoadLanguage();
            var run = RunSettings.Current;
            Seed = RunSettings.Seed;
            CreateRules(run);
            CreateView();
            Debug.Log($"[DK] seed {Seed}, {run.Name}, {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height}");
        }

        void OnDestroy() => Destroy(_look);

        T Make<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        // ---------------------------------------------------------------- rules

        void CreateRules(RunSettings.Entry run)
        {
            // Terrain, then the rooms sitting on it, then the economy that reads those rooms.
            Grid = Make<GridManager>("Grid");
            Grid.Configure(GridWidth, GridDepth, Seed, run.GoldChance, StartingChamberRadius);
            Rooms = Make<RoomManager>("Rooms");
            Rooms.Configure(Grid);
            Spillage = Make<LooseGold>("LooseGold");
            Spillage.Configure(Grid);
            LayOutMap();

            Fog = new Exploration(Grid);
            Fog.Revealed += OpenCache;
            Economy = Make<ResourceManager>("ResourceManager");
            Economy.Configure(Rooms, Spillage);
            Battlefield = Make<Battlefield>("Battlefield");
            Heart = Make<DungeonHeart>("DungeonHeart");
            Heart.transform.position = Grid.CellToWorld(Rooms.HeartCell);
            Heart.Configure(Battlefield, Rooms.HeartCell, HeartHealth);

            Research = new Research();
            Rooms.Vetoes.Add(Research.Veto);
            Workshop = new Workshop(Rooms);
            Larder = Make<Larder>("Larder");
            Larder.Configure(Rooms);
            Defences = Make<Defences>("Defences");
            Defences.Configure(Grid, Rooms, Economy, Battlefield, Workshop, Research);

            Creatures = Make<CreatureManager>("CreatureManager");
            Creatures.SpawnInterval = CreatureSpawnInterval;
            Creatures.PaydayInterval = PaydayInterval;
            Creatures.MaxCreatures = MaxCreatures;
            Creatures.Configure(Grid, Rooms, Economy, Battlefield, new JobBoard(Rooms, Economy, Research, Workshop), Larder,
                                Defences, new System.Random(Seed));

            Heroes = Make<HeroManager>("HeroManager");
            Heroes.FirstRaidDelay = run.FirstRaidDelay;
            Heroes.RaidInterval = run.RaidInterval;
            Heroes.MaxHeroes = MaxHeroes;
            Heroes.WavesBeforeLord = WavesBeforeLord;
            Heroes.Strength = run.HeroStrength;
            Heroes.Configure(Grid, Rooms, Economy, Spillage, Battlefield, Heart, Defences, Seed);
            Creatures.HeroesSlain = () => Heroes.Repelled;

            Director = Make<GameDirector>("GameDirector");
            Director.Configure(Heart, Heroes);

            _homes = PickHomeCells(Spellbook.MaxImps);
            for (int i = 0; i < ImpCount; i++) CreateImp(_homes[i], _homes[i]);

            Hand = new EvilHand(Grid);
            Spells = Make<Spellbook>("Spellbook");
            Spells.Configure(Grid, Economy, Heroes, Creatures, Fog, () => _imps.Count, SummonImp, Research);
        }

        /// <summary>
        /// The portal and the gate go in opposite corners, so the two things the player digs
        /// towards pull in different directions and one of them bites. Which corners, and
        /// where exactly, changes with the seed. Both are carved but sealed: they exist from
        /// the first frame, and finding them is the first thing there is to do.
        /// </summary>
        void LayOutMap()
        {
            var random = new System.Random(Seed);
            bool east = random.Next(2) == 0, north = random.Next(2) == 0;

            Vector2Int Corner(bool e, bool n) => new Vector2Int(
                Grid.Width * (e ? 3 : 1) / 4 + random.Next(-2, 3),
                Grid.Depth * (n ? 3 : 1) / 4 + random.Next(-2, 3));

            var portal = Corner(east, north);
            Grid.CarveChamber(portal, PortalRadius);
            Rooms.BuildPortal(portal, PortalRadius);

            var gate = Corner(!east, !north);
            Grid.CarveChamber(gate, HeroGateRadius);
            Rooms.BuildHeroGate(gate, HeroGateRadius);

            // Gems never run out, so they lie as far from everything as the map goes: in the
            // corner behind the portal, where whoever digs them has to be looked after.
            var gems = new Vector2Int(east ? 3 : Grid.Width - 4, north ? Grid.Depth - 4 : 3);
            Grid.PlaceGems(gems);
            Grid.PlaceGems(gems + Vector2Int.right);
            Grid.PlaceGems(gems + Vector2Int.up);

            // Bounded, so an unlucky seed ends up with fewer caches and not with a hang.
            for (int tries = 0; tries < 200 && _caches.Count < Caches; tries++)
            {
                var cell = new Vector2Int(random.Next(2, Grid.Width - 2), random.Next(2, Grid.Depth - 2));
                bool clear = Apart(cell, Grid.BaseCell, 8) && Apart(cell, portal, 5) && Apart(cell, gate, 5) && Apart(cell, gems, 5);
                foreach (var other in _caches.Keys) clear &= Apart(cell, other, 6);
                if (!clear) continue;

                Grid.CarveChamber(cell, 0);
                _caches.Add(cell, CacheGold);
            }
        }

        static bool Apart(Vector2Int a, Vector2Int b, int distance) =>
            Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y)) >= distance;

        /// <summary>Not before it is seen, or the total on the floor would give it away.</summary>
        void OpenCache(int x, int z)
        {
            var cell = new Vector2Int(x, z);
            if (!_caches.TryGetValue(cell, out int gold)) return;

            _caches.Remove(cell);
            Spillage.Drop(cell, gold);
        }

        /// <summary>
        /// Distinct walkable tiles nearest the base, so idle imps stand side by side instead
        /// of piling onto one spot.
        /// </summary>
        List<Vector2Int> PickHomeCells(int count)
        {
            var candidates = new List<Vector2Int>();
            var baseCell = Grid.BaseCell;

            for (int x = 0; x < Grid.Width; x++)
            for (int z = 0; z < Grid.Depth; z++)
            {
                // The middle of the heart stays clear so imps do not stand inside it.
                if (Grid.IsConnectedToBase(x, z) && (x != baseCell.x || z != baseCell.y))
                    candidates.Add(new Vector2Int(x, z));
            }

            // Outside the heart room first: it has a pedestal in it.
            int Rank(Vector2Int c) => Mathf.Abs(c.x - baseCell.x) + Mathf.Abs(c.y - baseCell.y)
                                    + (Rooms.GetRoom(c) == RoomType.DungeonHeart ? 10 : 0);
            candidates.Sort((a, b) => Rank(a).CompareTo(Rank(b)));

            // Every other one, which spreads them round the room rather than along one wall.
            var homes = new List<Vector2Int>(count);
            for (int i = 0; i < count; i++) homes.Add(candidates[i * 2 % candidates.Count]);
            return homes;
        }

        ImpAI CreateImp(Vector2Int home, Vector2Int at)
        {
            var imp = Make<ImpAI>("Imp_" + _imps.Count);
            imp.MoveSpeed = ImpMoveSpeed;
            imp.DigDuration = ImpDigDuration;
            imp.Configure(Grid, Economy, Rooms, Spillage, home);
            imp.transform.position = Grid.CellToWorld(at);
            _imps.Add(imp);
            return imp;
        }

        void SummonImp(Vector2Int cell) => Embody(CreateImp(_homes[_imps.Count % _homes.Count], cell));

        // ---------------------------------------------------------------- everything seen and heard

        void CreateView()
        {
            var camera = CreateCamera();
            CreateMoon();

            Rig = Make<CameraRig>("CameraRig");
            Rig.Configure(camera, Grid);

            var light = Make<DungeonLight>("Light");
            light.Configure(Grid, Rooms, Fog);
            Make<RockView>("Rock").Configure(Grid, light, Fog);

            _fx = Make<Fx>("Fx");
            var rooms = Make<RoomView>("Furniture");
            rooms.Configure(Grid, Rooms, Spillage, Larder, Workshop, Fog, light, Heart, _fx);
            foreach (var imp in _imps) Embody(imp);

            var sound = Make<Soundscape>("Sound");
            sound.Configure(Rig);
            UiButton.AnyClicked = () => sound.Play(Sfx.Click);
            Make<DefenceView>("Defences view").Configure(Defences, light, _fx, sound);
            Make<Stagehand>("Stagehand").Configure(this, light, rooms, _fx, sound);

            Tools = Make<PlayerTools>("PlayerTools");
            Tools.Configure(Grid, Rooms, Economy, Hand, Spells, Defences, Research, Fog, light, camera);
            Make<HandView>("Hand").Configure(Tools, Hand, Rig);

            var hud = Make<GameHud>("HUD");
            hud.Configure(this);
            Make<GameMenu>("Menu").Configure(this, hud);
            if (RunSettings.Started) Make<Tutorial>("Tutorial").Configure(this, hud);
            StartCoroutine(WarmUp());

            // Behind the title the imps are already at work.
            if (!RunSettings.Started)
                for (int i = 0; i < 5; i++) Grid.MarkForDigging(Grid.BaseCell.x + 3 + i, Grid.BaseCell.y + (i > 2 ? 1 : 0));
        }

        /// <summary>
        /// Figures are modelled the first time they are needed, which takes long enough to see.
        /// One a frame behind the title is not, and a raid does not stutter in.
        /// </summary>
        static System.Collections.IEnumerator WarmUp()
        {
            foreach (ModelKind kind in Enum.GetValues(typeof(ModelKind)))
            {
                yield return null;
                Models.Get(kind);
            }
        }

        void Embody(ImpAI imp)
        {
            // A little spread, so individual imps stay tellable apart in a crowd.
            float t = _imps.IndexOf(imp) * 0.618f % 1f;
            ActorView.Create(imp, ModelKind.Imp, transform, _fx, new Color(1.1f, 0.35f + 0.6f * t, 0.25f, 0.22f * t));
        }

        Camera CreateCamera()
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = go.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.008f, 0.006f, 0.008f);
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 90f;
            camera.fieldOfView = 42f;
            camera.allowHDR = true;

            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            _look = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = _look.Add<Bloom>(true);
            bloom.threshold.value = 1.05f;
            bloom.intensity.value = 0.75f;
            bloom.scatter.value = 0.62f;
            _look.Add<Tonemapping>(true).mode.value = TonemappingMode.ACES;
            var vignette = _look.Add<Vignette>(true);
            vignette.intensity.value = 0.30f;
            vignette.smoothness.value = 0.55f;
            var grade = _look.Add<ColorAdjustments>(true);
            grade.postExposure.value = 0.55f;
            grade.contrast.value = 8f;
            grade.saturation.value = 8f;

            var volume = Make<Volume>("Look");
            volume.isGlobal = true;
            volume.sharedProfile = _look;
            return camera;
        }

        /// <summary>
        /// Cold light down through the rock, only there to give things a shadow and an edge.
        /// Everything warm comes from torches, which <see cref="DungeonLight"/> works out.
        /// </summary>
        void CreateMoon()
        {
            var moon = Make<Light>("Moon");
            moon.transform.rotation = Quaternion.Euler(56f, 28f, 0f);
            moon.type = LightType.Directional;
            moon.color = new Color(0.50f, 0.62f, 1f);
            moon.intensity = 0.55f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.85f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.10f, 0.10f, 0.14f);
        }
    }
}
