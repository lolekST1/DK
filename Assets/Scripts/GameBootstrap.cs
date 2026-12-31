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
        // No figures here: what a run is played on is in MapPlan, and the rest in the catalogues.
        // A public field on this component would be copied into the scene the first time it is
        // saved, and from then on the scene would win over the code without a word.

        public Dungeon Dungeon { get; private set; }
        public MapPlan Plan => Dungeon.Plan;
        public int Seed => Plan.Seed;

        public GridManager Grid => Dungeon.Grid;
        public Exploration Fog => Dungeon.Fog;
        public RoomManager Rooms => Dungeon.Rooms;
        public LooseGold Spillage => Dungeon.Spillage;
        public ResourceManager Economy => Dungeon.Economy;
        public IReadOnlyList<ImpAI> Imps => Dungeon.Imps;
        public CreatureManager Creatures => Dungeon.Creatures;
        public HeroManager Heroes => Dungeon.Heroes;
        public Battlefield Battlefield => Dungeon.Battlefield;
        public DungeonHeart Heart => Dungeon.Heart;
        public Research Research => Dungeon.Research;
        public Workshop Workshop => Dungeon.Workshop;
        public Larder Larder => Dungeon.Larder;
        public Defences Defences => Dungeon.Defences;
        public GameDirector Director => Dungeon.Director;
        public EvilHand Hand => Dungeon.Hand;
        public Spellbook Spells => Dungeon.Spells;
        public Incidents Incidents => Dungeon.Incidents;
        public CameraRig Rig { get; private set; }
        public PlayerTools Tools { get; private set; }

        /// <summary>How the run is being played. Null behind the title, where nobody plays.</summary>
        public PlayLog Log { get; private set; }
        public PlayLogger Logger { get; private set; }

        Fx _fx;
        int _bodies;
        VolumeProfile _look;

        void Awake()
        {
            RunSettings.LoadLanguage();
            var state = RunSettings.TakeState();
            Lang.Sweet = RunSettings.Sweet || state.Map.Gentle || RunSettings.OpenWorld && RunSettings.SweetWorld;
            var rules = new GameObject("Rules").transform;
            rules.SetParent(transform, false);
            try
            {
                Dungeon = new Dungeon(state, rules);
                if (RunSettings.Started) Log = new PlayLog(Dungeon);
                Director.Ended += Conclude;
            }
            catch (Exception e)
            {
                // A save that reads well and still makes no sense. Back to the title, which has none in it.
                Debug.LogException(e);
                enabled = false;
                RunSettings.Started = false;
                UnityEngine.SceneManagement.SceneManager.LoadScene(gameObject.scene.buildIndex);
                return;
            }

            CreateView();
            Debug.Log($"[DK] {(Plan.Land == LandId.None ? Plan.Kind.ToString() : Plan.Land.ToString())}, seed {Seed}, {Plan.Difficulty}, {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height}");
        }

        void OnDestroy() => Destroy(_look);

        /// <summary>What the run came to, once it is over.</summary>
        public Verdict Verdict { get; private set; }

        /// <summary>Before anything is shown, so the end screen already knows what there is to choose from.</summary>
        void Conclude(Outcome outcome)
        {
            var campaign = Plan.Land != LandId.None ? RunSettings.Campaign : null;
            if (campaign != null && campaign.Conclude(Dungeon.Store())) campaign.Save();

            Verdict = RunSettings.Records.Settle(Dungeon.Store(), campaign != null && campaign.IsOver);
            RunSettings.Records.Save();
            RunSettings.Fugitives.Settle(Dungeon.State);
            RunSettings.Fugitives.Save();
        }

        /// <summary>Writes the run down as it stands. False when there is nowhere to keep it.</summary>
        public bool Save(SaveSlot slot)
        {
            if (Director.Finished) return false;

            var state = Dungeon.Store();
            state.SavedAt = DateTime.UtcNow.ToString("o");
            return SaveGame.Save(slot, state);
        }

        public void Load(GameState state)
        {
            RunSettings.Loaded = state;
            Director.Restart();
        }

        T Make<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        // ---------------------------------------------------------------- everything seen and heard

        static bool _sweetened;

        /// <summary>Models, pictures and panels are made once and kept, so a change of look has to throw them out.</summary>
        static void Dress()
        {
            Shader.SetGlobalFloat("_DKSweet", Lang.Sweet ? 1f : 0f);
            if (_sweetened == Lang.Sweet) return;

            _sweetened = Lang.Sweet;
            Models.Forget();
            Icons.Forget();
            UiKit.Forget();
        }

        void CreateView()
        {
            Dress();
            var camera = CreateCamera();
            CreateMoon();

            Rig = Make<CameraRig>("CameraRig");
            Rig.Configure(camera, Grid);

            var light = Make<DungeonLight>("Light");
            light.Theirs = Dungeon.Rival?.Rooms;
            light.Configure(Grid, Rooms, Fog);
            Make<RockView>("Rock").Configure(Grid, light, Fog);

            _fx = Make<Fx>("Fx");
            var rooms = Make<RoomView>("Furniture");
            rooms.Plan = Plan;
            rooms.Configure(Grid, Rooms, Spillage, Larder, Workshop, Fog, light, Heart, _fx);
            if (Dungeon.Rival != null)
            {
                var theirs = Make<RoomView>("Rival furniture");
                theirs.Foreign = true;
                theirs.Configure(Grid, Dungeon.Rival.Rooms, null, Dungeon.Rival.Larder, null, Fog, light, Dungeon.Rival.Heart, _fx);
            }

            foreach (var imp in Imps) Embody(imp);
            Dungeon.ImpSummoned += Embody;

            var sound = Make<Soundscape>("Sound");
            sound.Configure(Rig);
            UiButton.AnyClicked = () => sound.Play(Sfx.Click);
            Make<DefenceView>("Defences view").Configure(Defences, light, _fx, sound);
            if (Dungeon.Fortress != null) Make<CastleView>("Castle view").Configure(Dungeon, light, sound);
            if (Plan.Outings) Make<OrnamentView>("Ornaments view").Configure(Grid, Dungeon.Ornaments, light, sound);
            Make<Stagehand>("Stagehand").Configure(this, light, rooms, _fx, sound);

            Tools = Make<PlayerTools>("PlayerTools");
            Tools.Plan = Plan;
            Tools.Prison = Dungeon.Prison;
            Tools.Possession = Dungeon.Possession;
            Tools.Ornaments = Dungeon.Ornaments;
            Tools.Configure(Grid, Rooms, Economy, Hand, Spells, Defences, Research, Fog, light, camera);
            Make<HandView>("Hand").Configure(Tools, Hand, Rig);

            if (Log != null)
            {
                Logger = Make<PlayLogger>("Play log");
                Logger.Configure(Log, Director, Plan.Gentle || Lang.Sweet);
                Tools.Sold += Log.Sold;
            }

            var hud = Make<GameHud>("HUD");
            hud.Configure(this);
            var outings = Plan.Outings ? Make<OutingPages>("Outings view") : null;
            if (outings != null) outings.Configure(this, hud);
            var menu = Make<GameMenu>("Menu");
            menu.Outings = outings;
            menu.Configure(this, hud);
            Make<PossessionView>("Possession view").Configure(this, hud);
            Make<IncidentPanel>("Incidents view").Configure(this, hud);
            if (Lang.Sweet) Make<ReadAloud>("Read aloud").Configure(this, hud, outings);
            if (RunSettings.Started) Make<Tutorial>("Tutorial").Configure(this, hud);
            if (RunSettings.Started) Make<Autosave>("Autosave").Configure(this, hud);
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
            float t = _bodies++ * 0.618f % 1f;
            ActorView.Create(imp, ModelKind.Imp, transform, _fx, Lang.Sweet ? Jelly(t) : new Color(1.1f, 0.35f + 0.6f * t, 0.25f, 0.22f * t));
        }

        /// <summary>Every flavour in the bag.</summary>
        static Color Jelly(float t)
        {
            var colour = Color.HSVToRGB(t, 0.75f, 1f);
            colour.a = 0.75f;
            return colour;
        }

        Camera CreateCamera()
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var camera = go.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Lang.Sweet ? new Color(0.60f, 0.42f, 0.66f) : new Color(0.008f, 0.006f, 0.008f);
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
            vignette.intensity.value = Lang.Sweet ? 0.12f : 0.30f;
            vignette.smoothness.value = 0.55f;
            var grade = _look.Add<ColorAdjustments>(true);
            grade.postExposure.value = Lang.Sweet ? 0.15f : 0.55f;
            grade.contrast.value = 8f;
            grade.saturation.value = Lang.Sweet ? 22f : 8f;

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
            moon.color = Lang.Sweet ? new Color(1f, 0.94f, 0.84f) : new Color(0.50f, 0.62f, 1f);
            moon.intensity = Lang.Sweet ? 0.75f : 0.55f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = Lang.Sweet ? 0.45f : 0.85f;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.10f, 0.10f, 0.14f);
        }
    }
}
