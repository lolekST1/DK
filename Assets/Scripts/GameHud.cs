using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DK
{
    /// <summary>
    /// Everything on screen while the game is being played: the purse, the tool bar, the map,
    /// the health of the two things that decide the run, and a line saying what is wrong.
    /// </summary>
    public class GameHud : MonoBehaviour
    {
        struct ToolSpec
        {
            public PlayerTool Tool;
            public string Name;
            public string Blurb;
        }

        static readonly ToolSpec[] Toolbar =
        {
            new ToolSpec { Tool = PlayerTool.Dig, Name = "Dig", Blurb = "Mark rock for the imps. Also your hand: left click lifts a creature, right click drops it or slaps it." },
            new ToolSpec { Tool = PlayerTool.BuildTreasury, Name = "Treasury", Blurb = "Gold needs somewhere to lie. Every four tiles draw a Drakeling." },
            new ToolSpec { Tool = PlayerTool.BuildLair, Name = "Lair", Blurb = "One creature moves in per tile, and mends its wounds there." },
            new ToolSpec { Tool = PlayerTool.BuildHatchery, Name = "Hatchery", Blurb = "Grubs to eat. Hungry creatures turn sour. Draws Shellbacks." },
            new ToolSpec { Tool = PlayerTool.BuildTrainingRoom, Name = "Training room", Blurb = "Creatures spend your gold here and come out stronger. Draws Brutes." },
            new ToolSpec { Tool = PlayerTool.BuildLibrary, Name = "Library", Blurb = "Where the locked tools are worked out. Draws Scribes." },
            new ToolSpec { Tool = PlayerTool.BuildWorkshop, Name = "Workshop", Blurb = "Makes the crates that doors and traps are built from. Draws Tinkers." },
            new ToolSpec { Tool = PlayerTool.BuildGuardPost, Name = "Guard post", Blurb = "Creatures stand watch here, so put it where heroes have to pass. Draws Boneguards." },
            new ToolSpec { Tool = PlayerTool.Sell, Name = "Sell", Blurb = "Tears out a room tile, a door or a trap for half of what it cost." },
            new ToolSpec { Tool = PlayerTool.WoodDoor, Name = "Wooden door", Blurb = "Holds heroes up in a corridor. Thieves pick the lock." },
            new ToolSpec { Tool = PlayerTool.IronDoor, Name = "Iron door", Blurb = "Three times as stubborn, with no lock to pick. Only a sapper gets through quickly." },
            new ToolSpec { Tool = PlayerTool.SpikeTrap, Name = "Spike trap", Blurb = "Hurts whoever steps on it, five times over, and then wants a fresh crate." },
            new ToolSpec { Tool = PlayerTool.FireTrap, Name = "Fire trap", Blurb = "Burns everybody close by at once. Best where they bunch up behind a door." },
            new ToolSpec { Tool = PlayerTool.Lightning, Name = "Lightning", Blurb = "Burns every hero near the spot." },
            new ToolSpec { Tool = PlayerTool.Heal, Name = "Heal", Blurb = "Closes the wounds of every creature near the spot." },
            new ToolSpec { Tool = PlayerTool.Rally, Name = "Rally", Blurb = "Plants a banner, and your creatures leave what they are doing and gather there." },
            new ToolSpec { Tool = PlayerTool.SummonImp, Name = "Summon imp", Blurb = "One more pair of hands. Each costs more than the last." },
        };

        class ToolButton
        {
            public ToolSpec Spec;
            public UiButton Button;
            public TextMeshProUGUI Cost;
            public RawImage Icon;
            public Image Cooldown;
        }

        class Meter
        {
            public GameObject Root;
            public RectTransform Fill;
            public Image Colour;
            public TextMeshProUGUI Value;
        }

        class Toast
        {
            public TextMeshProUGUI Text;
            public float Age;
        }

        const float ToolSize = 74f;
        const float ToolGap = 5f;

        /// <summary>Between rooms, things that are put on the floor, and spells.</summary>
        const float GroupGap = 14f;
        const float ToastLife = 4.5f;

        GameBootstrap _game;
        RectTransform _root;
        CanvasGroup _group;
        readonly List<ToolButton> _tools = new List<ToolButton>();
        readonly List<Toast> _toasts = new List<Toast>();
        readonly List<RawImage> _faces = new List<RawImage>();
        RectTransform _toastRoot, _tip, _wave, _card;
        TextMeshProUGUI _gold, _capacity, _crew, _roster, _payday, _status, _tipName, _tipText, _raid, _diagnostics;
        TextMeshProUGUI _grubs, _crates, _study, _waveText, _cardText;
        UiButton _speed;
        WavePlan _shownWave;
        Meter _heart, _lord;
        float _refreshTimer, _shownGold, _frameTime;

        static readonly StringBuilder Builder = new StringBuilder(160);

        /// <summary>True while a menu is up and the world should ignore the player.</summary>
        public static bool MenuOpen;

        public RectTransform Canvas { get; private set; }

        /// <summary>What fades away behind a menu. The place for anything else shown during play.</summary>
        public RectTransform Root => _root;

        public void Configure(GameBootstrap game)
        {
            _game = game;
            Canvas = BuildCanvas();
            _root = UiKit.Fill(Canvas, "Hud");
            _group = _root.gameObject.AddComponent<CanvasGroup>();

            BuildPurse();
            BuildToolbar();
            BuildMap();
            BuildWave();
            BuildMeters();
            BuildLines();
            BuildCard();

            // The tools ask the HUD whether the pointer is busy, so a click on a button does
            // not also paint the tile underneath it.
            game.Tools.PointerOverUi = PointerOverUi;
            game.Tools.ToolChanged += _ => Refresh();
            HookToasts();
            _shownGold = game.Economy.Gold;
            Refresh();
        }

        bool PointerOverUi() => MenuOpen || (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject());

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) _diagnostics.gameObject.SetActive(!_diagnostics.gameObject.activeSelf);

            if (Input.GetKeyDown(KeyCode.Tab) && !MenuOpen) GameClock.NextSpeed();

            // Unscaled throughout, so the HUD keeps moving after the run ends and the world stops.
            float dt = Time.unscaledDeltaTime;
            _frameTime = Mathf.Lerp(_frameTime, dt, 0.05f);
            _group.alpha = Mathf.MoveTowards(_group.alpha, MenuOpen ? 0f : 1f, dt * 4f);
            _group.blocksRaycasts = !MenuOpen;

            _shownGold = Mathf.MoveTowards(_shownGold, _game.Economy.Gold,
                                           Mathf.Max(40f, Mathf.Abs(_shownGold - _game.Economy.Gold) * 5f) * dt);
            _gold.text = Mathf.RoundToInt(_shownGold).ToString();

            TickToasts(dt);
            TickTip();

            // Hover and what the imps are holding raise no event. A few refreshes a second is
            // plenty and keeps string building off the per-frame path.
            _refreshTimer -= dt;
            if (_refreshTimer <= 0f) Refresh();
        }

        // ---------------------------------------------------------------- content

        void Refresh()
        {
            _refreshTimer = 0.1f;
            var economy = _game.Economy;
            bool full = economy.Capacity > 0 && _game.Rooms.FreeCapacity == 0;
            _capacity.text = "of " + economy.Capacity;
            _capacity.color = full ? UiKit.Blood : UiKit.Ash;

            _crew.text = _game.Imps.Count.ToString();
            _roster.text = _game.Creatures.CreatureCount.ToString();
            int wages = _game.Creatures.WageBill;
            _payday.text = wages > 0 ? $"{wages}g in {Mathf.CeilToInt(_game.Creatures.SecondsToPayday)}s" : "no wages due";
            _payday.color = wages > economy.Gold ? UiKit.Blood : UiKit.Ash;

            int grubs = 0;
            foreach (var cell in _game.Rooms.TilesOf(RoomType.Hatchery)) grubs += _game.Larder.StockAt(cell);
            _grubs.text = grubs.ToString();
            _grubs.color = grubs == 0 && _game.Creatures.CreatureCount > 0 ? UiKit.Blood : UiKit.Bone;
            _crates.text = _game.Workshop.Parts + "/" + _game.Workshop.Capacity;
            _study.text = _game.Research.Complete ? "all read"
                : _game.Rooms.CountOf(RoomType.Library) == 0 ? "no library"
                : Percent(_game.Research.Progress(_game.Research.Current)) + " read";
            _speed.Caption.text = "Speed " + GameClock.Speed;

            foreach (var tool in _tools) RefreshTool(tool);
            RefreshWave();
            RefreshCard();

            Show(_heart, _game.Heart.Health, _game.Heart.MaxHealth, _game.Heart.Damage > 0f || _game.Heroes.LordSent);
            var lord = TheLord();
            Show(_lord, lord != null ? lord.Health : 0, lord != null ? lord.MaxHealth : 1, lord != null);

            _raid.text = RaidLine();
            _raid.color = _game.Heroes.HeroCount > 0 ? UiKit.Blood : UiKit.Ash;
            _status.text = BuildStatus();

            if (!_diagnostics.gameObject.activeSelf) return;
            Builder.Length = 0;
            Builder.Append(Screen.width).Append('x').Append(Screen.height)
                   .Append("  ").Append(Mathf.RoundToInt(1f / Mathf.Max(0.0001f, _frameTime))).Append(" fps")
                   .Append("  cam ").Append(Mathf.RoundToInt(_game.Rig.Distance))
                   .Append("  rock ").Append(_game.Grid.StandingBlocks)
                   .Append("  bodies ").Append(ActorView.All.Count)
                   .Append("  seed ").Append(_game.Seed);
            _diagnostics.text = Builder.ToString();
        }

        void RefreshTool(ToolButton tool)
        {
            if (_game.Tools.IsLocked(tool.Spec.Tool, out var topic))
            {
                // Dark until it has been read up on. What fills it is how far that has got.
                bool next = topic == _game.Research.Current;
                float read = _game.Research.Progress(topic);
                tool.Button.Tint = next ? new Color(0.75f, 1.05f, 1.9f) : new Color(0.6f, 0.6f, 0.6f);
                tool.Cost.text = next || read > 0f ? Percent(read) : string.Empty;
                tool.Cost.color = new Color(0.60f, 0.82f, 1f);
                tool.Icon.color = new Color(0.40f, 0.43f, 0.58f, 0.85f);
                tool.Cooldown.color = new Color(0.25f, 0.5f, 1f, 0.35f);
                tool.Cooldown.rectTransform.anchorMax = new Vector2(1f, read);
                return;
            }

            int cost = CostOf(tool.Spec.Tool);
            bool affordable = cost <= _game.Economy.Gold &&
                (!PlayerTools.IsDefence(tool.Spec.Tool, out var kind) || Defences.Get(kind).Parts <= _game.Workshop.Parts);
            bool active = _game.Tools.CurrentTool == tool.Spec.Tool;
            tool.Cooldown.color = new Color(0f, 0f, 0f, 0.65f);

            tool.Button.Tint = active ? new Color(2.1f, 1.45f, 0.75f) : Color.white;
            tool.Cost.text = cost > 0 ? cost.ToString() : string.Empty;
            tool.Cost.color = affordable ? UiKit.Gold : UiKit.Blood;
            tool.Icon.color = affordable ? Color.white : new Color(0.42f, 0.38f, 0.36f, 0.85f);
            float left = PlayerTools.IsSpell(tool.Spec.Tool, out var spell) ? _game.Spells.CooldownLeft(spell) : 0f;
            tool.Cooldown.rectTransform.anchorMax = new Vector2(1f, left);
        }

        int CostOf(PlayerTool tool) => PlayerTools.IsSpell(tool, out var spell)
            ? _game.Spells.CostOf(spell)
            : PlayerTools.IsDefence(tool, out var kind) ? Defences.Get(kind).Gold
            : RoomCatalog.CostOf(PlayerTools.RoomOf(tool));

        static string Percent(float t) => Mathf.FloorToInt(t * 100f) + "%";

        /// <summary>A click on a dark tool sets the library to work on it.</summary>
        void Press(PlayerTool tool)
        {
            if (!_game.Tools.IsLocked(tool, out var topic)) _game.Tools.SelectTool(tool);
            else if (_game.Research.Choose(topic)) Say("The library turns to " + NameOf(topic), new Color(0.60f, 0.82f, 1f));
            Refresh();
        }

        static string NameOf(Topic topic)
        {
            switch (topic)
            {
                case Topic.TrainingRoom: return "the training room";
                case Topic.Workshop: return "the workshop, its doors and spikes";
                case Topic.GuardPost: return "the guard post";
                case Topic.IronDoor: return "iron doors";
                case Topic.FireTrap: return "fire traps";
                default: return topic.ToString().ToLowerInvariant();
            }
        }

        static void Show(Meter meter, int value, int max, bool visible)
        {
            if (meter.Root.activeSelf != visible) meter.Root.SetActive(visible);
            if (!visible) return;

            float t = Mathf.Clamp01(value / (float)Mathf.Max(1, max));
            meter.Fill.anchorMax = new Vector2(t, 1f);
            meter.Value.text = value + " / " + max;
        }

        string RaidLine()
        {
            var heroes = _game.Heroes;
            if (heroes.LordSent) return HeroCatalog.NameOf(HeroKind.Lord);
            if (heroes.HeroCount > 0) return heroes.HeroCount == 1 ? "A hero inside" : heroes.HeroCount + " heroes inside";
            if (heroes.SecondsToRaid < 0f) return "The gate is still sealed";
            return (heroes.WavesUntilLord == 0 ? "The Marshal in " : "Raid in ") + Mathf.CeilToInt(heroes.SecondsToRaid) + "s";
        }

        string BuildStatus()
        {
            var tools = _game.Tools;
            var heroes = _game.Heroes;
            var creatures = _game.Creatures;
            var rooms = _game.Rooms;
            var economy = _game.Economy;

            // Whatever the cursor is refusing right now is the most useful thing to say.
            if (tools.HoverRefusal != null) return "Not here: " + tools.HoverRefusal;

            // A raid outranks every slow problem: it is the only one with a clock on it.
            if (heroes.HeroCount > 0)
            {
                if (heroes.LordSent)
                    return "The High Marshal is here, and he is not after the gold. Throw everybody at him.";

                int loot = 0;
                for (int i = 0; i < heroes.Heroes.Count; i++)
                    if (heroes.Heroes[i] != null) loot += heroes.Heroes[i].CarriedGold;

                return loot > 0
                    ? "A hero is making off with " + loot + " gold. Kill it and the loot drops."
                    : "Heroes are after your vault. Drop creatures in their way.";
            }

            // Creatures walking out is the most expensive thing that can be going wrong.
            if (creatures.CreatureCount > 0 && economy.Gold < creatures.WageBill)
                return "Payday needs " + creatures.WageBill + " gold and you have " + economy.Gold +
                       ". Creatures leave after three missed paydays.";

            // A full vault does not stall anything, it just quietly wastes every seam the imps
            // break, so nothing on screen would say so unless this does.
            if (rooms.StorageCapacity > 0 && rooms.FreeCapacity == 0)
                return "The vaults are full and gold is staying on the floor. Build a treasury [2].";

            if (rooms.LairCount == 0)
                return "Build a lair [3]. Creatures need a tile each before they will move in.";

            // By name, because it is that one you can still do something about.
            foreach (var creature in creatures.Creatures)
                if (creature != null && creature.Anger > 0.5f && creature.Complaint != null)
                    return creature.Soul.Name + " is about to walk out: " + creature.Complaint + ".";

            if (rooms.CountOf(RoomType.Hatchery) == 0)
                return "Nobody has anything to eat. Build a hatchery [4].";

            if (creatures.ArrivalBlocker != null && rooms.HasPortal)
                return creatures.PortalConnected || _game.Fog.IsExplored(rooms.PortalCell)
                    ? "Portal: " + creatures.ArrivalBlocker
                    : "Somewhere out there is a portal. The map shows roughly where: dig towards it.";

            if (rooms.CountOf(RoomType.Library) == 0)
                return "The dark tools have to be worked out first. Build a library [6].";

            // Only worth saying before the first raid, while it is still news.
            if (heroes.GateReachable && heroes.WavesSent == 0)
                return "You have dug through to a hero gate. House some creatures before they come.";

            if (heroes.WavesSent > 0 && !heroes.LordSent)
                return heroes.WavesUntilLord > 0
                    ? heroes.WavesUntilLord + (heroes.WavesUntilLord == 1 ? " more raid" : " more raids") + " before the High Marshal comes for the heart."
                    : "The High Marshal comes next.";

            return string.Empty;
        }

        /// <summary>The High Marshal while he is in the dungeon, or null.</summary>
        HeroAI TheLord()
        {
            foreach (var hero in _game.Heroes.Heroes)
                if (hero != null && hero.Kind == HeroKind.Lord && hero.IsAlive) return hero;

            return null;
        }

        // ---------------------------------------------------------------- toasts

        void HookToasts()
        {
            var creatures = _game.Creatures;
            var heroes = _game.Heroes;
            creatures.CreatureArrived += c => Say($"{c.Soul.Name} the {CreatureCatalog.NameOf(c.Kind)} has come through the portal", UiKit.Bone);
            creatures.CreatureLeft += (c, why) => Say($"{c.Soul.Name} the {CreatureCatalog.NameOf(c.Kind)} is gone: {why}", UiKit.Blood);
            creatures.Payday += paid =>
            {
                if (creatures.CreatureCount == 0) return;
                Say(paid ? "Payday. Everybody is content" : "Payday, and not enough gold to go round", paid ? UiKit.Gold : UiKit.Blood);
            };
            heroes.WaveArrived += plan =>
            {
                Say(plan.Lord ? "The High Marshal has come for the heart"
                    : plan.Members.Count == 1 ? $"{plan.Members[0].Epithet} comes in through the gate"
                    : plan.Members.Count + " heroes come in through the gate", UiKit.Blood);
                if (plan.Members.Count == 1) return;
                foreach (var hero in plan.Members)
                    if (hero.Level > 0) Say(hero.Epithet + " is with them", UiKit.Blood);
            };
            heroes.HeroGone += (h, killed, loot) => Say(h.Record.Name + (killed ? " has fallen"
                : loot > 0 ? $" got away with {loot} gold and will be back" : " has fled and will be back"), killed ? UiKit.Gold : UiKit.Blood);
            _game.Research.Learned += topic => Say("Your scribes have mastered " + NameOf(topic), new Color(0.60f, 0.82f, 1f));
            _game.Defences.Removed += (piece, byHero) =>
            {
                if (byHero) Say($"They have wrecked your {Defences.Get(piece.Kind).Name.ToLowerInvariant()}", UiKit.Blood);
            };
            _game.Fog.Revealed += (x, z) =>
            {
                var cell = new Vector2Int(x, z);
                if (cell == _game.Rooms.PortalCell) Say("You have found the portal", new Color(0.80f, 0.55f, 1f));
                if (cell == _game.Rooms.HeroGateCell) Say("A hero gate. They will come through it", new Color(0.55f, 0.80f, 1f));
            };
        }

        public void Say(string message, Color colour)
        {
            if (_toasts.Count >= 4) Drop(0);

            var rect = UiKit.Rect(_toastRoot, "Toast", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(900f, 40f));
            var text = UiKit.Shadowed(UiKit.Label(rect, message, 30f, colour, TextAlignmentOptions.Center));
            _toasts.Add(new Toast { Text = text });
        }

        void Drop(int index)
        {
            Destroy(_toasts[index].Text.gameObject);
            _toasts.RemoveAt(index);
        }

        void TickToasts(float dt)
        {
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                _toasts[i].Age += dt;
                if (_toasts[i].Age > ToastLife) Drop(i);
            }

            for (int i = 0; i < _toasts.Count; i++)
            {
                var toast = _toasts[i];
                toast.Text.alpha = Mathf.Min(1f, Mathf.Min(toast.Age * 5f, (ToastLife - toast.Age) * 1.5f));
                var goal = new Vector2(0f, -38f * (_toasts.Count - 1 - i));
                toast.Text.rectTransform.anchoredPosition =
                    Vector2.Lerp(toast.Text.rectTransform.anchoredPosition, goal, 1f - Mathf.Exp(-10f * dt));
            }
        }

        // ---------------------------------------------------------------- construction

        RectTransform BuildCanvas()
        {
            var go = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            // The smaller of the two, so nothing ever runs off the side of a tall window.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            // uGUI needs an EventSystem to route clicks, and a procedurally built scene has
            // none. Legacy module to match the rest of the game, which reads the old Input class.
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule)).transform.SetParent(transform, false);

            return (RectTransform)go.transform;
        }

        static RawImage Picture(Transform parent, Texture texture, Vector2 anchor, Vector2 offset, float size)
        {
            var image = UiKit.Rect(parent, "Icon", anchor, offset, Vector2.one * size).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        void BuildPurse()
        {
            var topLeft = new Vector2(0f, 1f);
            var panel = UiKit.Rect(_root, "Purse", topLeft, new Vector2(18f, -18f), new Vector2(400f, 214f));
            UiKit.Paint(panel, UiKit.Panel, Color.white, true);

            Picture(panel, Icons.Gold, topLeft, new Vector2(14f, -8f), 88f);
            _gold = UiKit.Label(UiKit.Rect(panel, "Gold", topLeft, new Vector2(110f, -14f), new Vector2(170f, 62f)),
                                "0", 54f, UiKit.Gold, TextAlignmentOptions.Left, true);
            _capacity = UiKit.Label(UiKit.Rect(panel, "Capacity", topLeft, new Vector2(272f, -32f), new Vector2(116f, 40f)),
                                    "", 26f, UiKit.Ash, TextAlignmentOptions.Right);

            Picture(panel, Icons.Imp, topLeft, new Vector2(20f, -96f), 50f);
            _crew = UiKit.Label(UiKit.Rect(panel, "Crew", topLeft, new Vector2(74f, -102f), new Vector2(50f, 40f)), "", 30f, UiKit.Bone);
            Picture(panel, Icons.Of(ModelKind.Troll), topLeft, new Vector2(118f, -96f), 50f);
            _roster = UiKit.Label(UiKit.Rect(panel, "Roster", topLeft, new Vector2(172f, -102f), new Vector2(50f, 40f)), "", 30f, UiKit.Bone);
            _payday = UiKit.Label(UiKit.Rect(panel, "Payday", topLeft, new Vector2(210f, -102f), new Vector2(178f, 40f)),
                                  "", 24f, UiKit.Ash, TextAlignmentOptions.Right);

            Picture(panel, Icons.Of(PlayerTool.BuildHatchery), topLeft, new Vector2(20f, -152f), 48f);
            _grubs = UiKit.Label(UiKit.Rect(panel, "Grubs", topLeft, new Vector2(74f, -156f), new Vector2(50f, 40f)), "", 30f, UiKit.Bone);
            Picture(panel, Icons.Crate, topLeft, new Vector2(120f, -152f), 48f);
            _crates = UiKit.Label(UiKit.Rect(panel, "Crates", topLeft, new Vector2(172f, -156f), new Vector2(70f, 40f)), "", 28f, UiKit.Bone);
            Picture(panel, Icons.Book, topLeft, new Vector2(236f, -152f), 48f);
            _study = UiKit.Label(UiKit.Rect(panel, "Study", topLeft, new Vector2(284f, -156f), new Vector2(104f, 40f)),
                                 "", 23f, new Color(0.60f, 0.82f, 1f), TextAlignmentOptions.Right);
        }

        static bool StartsGroup(PlayerTool tool) => tool == PlayerTool.WoodDoor || tool == PlayerTool.Lightning;

        static string KeyName(KeyCode key) => key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9 ? (key - KeyCode.Alpha0).ToString() : key.ToString();

        void BuildToolbar()
        {
            float width = Toolbar.Length * (ToolSize + ToolGap) - ToolGap + 2f * GroupGap + 36f;
            float along = 18f;
            var bottom = new Vector2(0.5f, 0f);
            // Off centre by what the map takes from the left.
            var panel = UiKit.Rect(_root, "Toolbar", bottom, new Vector2(76f, 14f), new Vector2(width, ToolSize + 30f));
            UiKit.Paint(panel, UiKit.Panel, Color.white, true);

            for (int i = 0; i < Toolbar.Length; i++)
            {
                var spec = Toolbar[i];
                if (StartsGroup(spec.Tool)) along += GroupGap;
                var rect = UiKit.Rect(panel, spec.Name, new Vector2(0f, 0.5f), new Vector2(along, 0f), Vector2.one * ToolSize);
                along += ToolSize + ToolGap;
                // Grows from its middle, not from its left edge.
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition += new Vector2(ToolSize * 0.5f, 0f);

                var button = UiKit.Button(rect, null, 0f, () => Press(spec.Tool));
                button.Face.sprite = UiKit.Slot;
                var icon = Picture(rect, Icons.Of(spec.Tool), new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), ToolSize - 14f);

                var shade = UiKit.Fill(rect, "Cooldown", 6f);
                shade.anchorMax = new Vector2(1f, 0f);
                var cooldown = UiKit.Paint(shade, null, new Color(0f, 0f, 0f, 0.65f));

                UiKit.Shadowed(UiKit.Label(UiKit.Rect(rect, "Key", new Vector2(0f, 1f), new Vector2(8f, -2f), new Vector2(30f, 26f)),
                                           KeyName(PlayerTools.Keys[(int)spec.Tool]), 20f, UiKit.Ash));
                var cost = UiKit.Shadowed(UiKit.Label(UiKit.Rect(rect, "Cost", new Vector2(1f, 0f), new Vector2(-8f, 1f), new Vector2(72f, 26f)),
                                                      "", 22f, UiKit.Gold, TextAlignmentOptions.Right));
                _tools.Add(new ToolButton { Spec = spec, Button = button, Cost = cost, Icon = icon, Cooldown = cooldown });
            }

            _tip = UiKit.Rect(_root, "Tip", bottom, new Vector2(76f, ToolSize + 54f), new Vector2(700f, 100f));
            UiKit.Paint(_tip, UiKit.Panel, Color.white);
            _tipName = UiKit.Label(UiKit.Rect(_tip, "Name", new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(660f, 34f)),
                                   "", 28f, UiKit.Gold, TextAlignmentOptions.Left, true);
            _tipText = UiKit.Label(UiKit.Rect(_tip, "Text", new Vector2(0f, 1f), new Vector2(20f, -43f), new Vector2(662f, 52f)),
                                   "", 21f, UiKit.Bone, TextAlignmentOptions.TopLeft);
            _tip.gameObject.SetActive(false);
        }

        void TickTip()
        {
            ToolButton hovered = null;
            foreach (var tool in _tools)
                if (tool.Button.Hovered) hovered = tool;

            if (_tip.gameObject.activeSelf != (hovered != null)) _tip.gameObject.SetActive(hovered != null);
            _status.enabled = hovered == null;
            if (hovered == null) return;

            _tipName.text = hovered.Spec.Name;
            _tipText.text = hovered.Spec.Blurb;
            if (_game.Tools.IsLocked(hovered.Spec.Tool, out var topic))
                _tipName.text += _game.Rooms.CountOf(RoomType.Library) == 0 ? "  <color=#9bd1ff>needs a library</color>"
                    : topic == _game.Research.Current ? "  <color=#9bd1ff>being studied</color>" : "  <color=#9bd1ff>click to study this next</color>";
            else if (PlayerTools.IsDefence(hovered.Spec.Tool, out var kind))
                _tipName.text += Defences.Get(kind).Parts == 1 ? "  <color=#bdab99>takes a crate</color>"
                    : $"  <color=#bdab99>takes {Defences.Get(kind).Parts} crates</color>";
        }

        // ---------------------------------------------------------------- who is coming

        void BuildWave()
        {
            _wave = UiKit.Rect(_root, "Next raid", Vector2.zero, new Vector2(18f, 350f), new Vector2(286f, 94f));
            UiKit.Paint(_wave, UiKit.Panel, Color.white, true);
            _waveText = UiKit.Label(UiKit.Rect(_wave, "Who", new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(262f, 28f)),
                                    "", 20f, UiKit.Ash, TextAlignmentOptions.Center);
        }

        void RefreshWave()
        {
            var heroes = _game.Heroes;
            var plan = heroes.NextWave;
            bool show = plan != null && heroes.SecondsToRaid >= 0f && !heroes.LordSent;
            if (_wave.gameObject.activeSelf != show) _wave.gameObject.SetActive(show);
            if (!show || plan == _shownWave) return;

            _shownWave = plan;
            foreach (var face in _faces) Destroy(face.gameObject);
            _faces.Clear();

            int count = plan.Members.Count;
            float size = Mathf.Min(52f, 254f / count);
            string who = null;
            for (int i = 0; i < count; i++)
            {
                _faces.Add(Picture(_wave, Icons.Of(Models.Of(plan.Members[i].Kind)), new Vector2(0.5f, 1f), new Vector2((i - (count - 1) * 0.5f) * size, -8f), size));
                if (plan.Members[i].Level > 0) who = plan.Members[i].Epithet;
            }

            _waveText.text = who ?? (count == 1 ? plan.Members[0].Name : "next through the gate");
            _waveText.color = who != null ? UiKit.Blood : UiKit.Ash;
        }

        // ---------------------------------------------------------------- whoever is under the cursor

        void BuildCard()
        {
            _card = UiKit.Rect(_root, "Card", new Vector2(1f, 0f), new Vector2(-18f, 136f), new Vector2(370f, 250f));
            UiKit.Paint(_card, UiKit.Panel, Color.white);
            _cardText = UiKit.Label(UiKit.Fill(_card, "Text", 20f), "", 22f, UiKit.Bone, TextAlignmentOptions.TopLeft);
            _card.gameObject.SetActive(false);
        }

        void RefreshCard()
        {
            var view = _game.Tools.HoverActor;
            string text = view == null || view.Source == null ? null
                        : view.Source is CreatureAI creature ? Describe(creature)
                        : view.Source is HeroAI hero ? Describe(hero) : null;

            if (_card.gameObject.activeSelf != (text != null)) _card.gameObject.SetActive(text != null);
            if (text == null) return;

            _cardText.text = text;
            _card.sizeDelta = new Vector2(370f, _cardText.GetPreferredValues(text, 330f, 0f).y + 44f);
        }

        static string Title(string name) => "<size=30><color=#ffcc61>" + name + "</color></size>\n";

        static string Describe(CreatureAI who)
        {
            Builder.Length = 0;
            Builder.Append(Title(who.Soul.Name)).Append(CreatureCatalog.NameOf(who.Kind));
            if (who.Level > 0) Builder.Append(", level ").Append(who.Level);
            Builder.Append(", ").Append(who.Health).Append('/').Append(who.MaxHealth).Append(" health, wage ").Append(who.Wage)
                   .Append("\n<color=#bdab99>").Append(Soul.Describe(who.Soul.Trait)).Append("</color>\n").Append(Doing(who));
            if (who.Complaint != null)
                Builder.Append("\n<color=#db291a>").Append(who.Anger > 0.5f ? "About to leave: " : "Unhappy: ").Append(who.Complaint).Append("</color>");
            for (int i = who.Soul.Memories.Count - 1; i >= 0; i--)
                Builder.Append("\n<color=#bdab99>").Append(who.Soul.Memories[i]).Append("</color>");
            return Builder.ToString();
        }

        static string Doing(CreatureAI who)
        {
            switch (who.State)
            {
                case CreatureState.Sleeping: return "Asleep";
                case CreatureState.GoingToLair: return "Off to bed";
                case CreatureState.Eating: return "After a grub";
                case CreatureState.Fighting: return "Fighting";
                case CreatureState.Rallying: return "Gathering at the banner";
                case CreatureState.Leaving: return "Leaving for good";
                case CreatureState.Held: return "In your hand";
            }

            switch (who.CurrentJob)
            {
                case JobKind.Train: return "Training";
                case JobKind.Research: return "Studying";
                case JobKind.Manufacture: return "Making crates";
                case JobKind.Guard: return "Standing watch";
                default: return who.State == CreatureState.Working ? "On the way to work" : "Wandering about";
            }
        }

        static string Describe(HeroAI who)
        {
            Builder.Length = 0;
            Builder.Append(Title(who.Record.Epithet)).Append(who.Kind == HeroKind.Lord ? "Commander" : HeroCatalog.NameOf(who.Kind));
            if (who.Record.Level > 0) Builder.Append(", been here ").Append(who.Record.Level == 1 ? "before" : who.Record.Level + " times");
            Builder.Append(", ").Append(who.Health).Append('/').Append(who.MaxHealth).Append(" health\n<color=#bdab99>").Append(Advice(who.Kind)).Append("</color>");
            if (who.Record.Grudge.HasValue)
                Builder.Append("\n<color=#db291a>Armed against every ").Append(CreatureCatalog.NameOf(who.Record.Grudge.Value)).Append("</color>");
            Builder.Append(who.Record.Stubborn ? "\nWill never run" : who.IsFleeing ? "\nRunning for the gate" : "\nWill run when badly hurt");
            if (who.CarriedGold > 0) Builder.Append("\n<color=#ffcc61>Carrying ").Append(who.CarriedGold).Append(" gold</color>");
            return Builder.ToString();
        }

        static string Advice(HeroKind kind)
        {
            switch (kind)
            {
                case HeroKind.Thief: return "After the vault. Picks wooden locks, and only fights whoever blocks the way out.";
                case HeroKind.Lord: return "After the heart, and nothing else.";
                case HeroKind.Archer: return "Shoots from afar. Get somebody close.";
                case HeroKind.Priest: return "Heals the others. Kill first.";
                case HeroKind.Wizard: return "Burns whole crowds. Spread out.";
                case HeroKind.Sapper: return "Takes traps apart and doors down.";
                default: return "Stands in front and takes the blows.";
            }
        }

        void BuildMap()
        {
            var corner = Vector2.zero;
            var panel = UiKit.Rect(_root, "Map", corner, new Vector2(18f, 18f), new Vector2(286f, 326f));
            UiKit.Paint(panel, UiKit.Panel, Color.white, true);
            var map = UiKit.Rect(panel, "Chart", new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(254f, 254f));
            // Clips the view frame when the camera sits against the edge of the world.
            map.gameObject.AddComponent<RectMask2D>();
            MiniMap.Create(map, _game);
            _raid = UiKit.Label(UiKit.Rect(panel, "Raid", new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(254f, 38f)),
                                "", 24f, UiKit.Ash, TextAlignmentOptions.Center);
        }

        void BuildMeters()
        {
            _heart = BuildMeter(new Vector2(0f, -18f), RoomCatalog.Get(RoomType.DungeonHeart).Name, Icons.Heart, new Color(0.92f, 0.13f, 0.09f));
            _lord = BuildMeter(new Vector2(0f, -76f), HeroCatalog.NameOf(HeroKind.Lord), Icons.Of(ModelKind.Lord), new Color(0.32f, 0.62f, 1f));
        }

        Meter BuildMeter(Vector2 offset, string name, Texture icon, Color colour)
        {
            var root = UiKit.Rect(_root, name, new Vector2(0.5f, 1f), offset, new Vector2(620f, 52f));
            UiKit.Paint(root, UiKit.Slot, Color.white);
            Picture(root, icon, new Vector2(0f, 0.5f), new Vector2(-34f, 0f), 72f);

            var track = UiKit.Fill(root, "Track");
            track.offsetMin = new Vector2(44f, 12f);
            track.offsetMax = new Vector2(-12f, -12f);
            var fill = UiKit.Fill(track, "Fill");
            var image = UiKit.Paint(fill, UiKit.Bar, colour);
            UiKit.Shadowed(UiKit.Label(UiKit.Fill(track, "Name", 0f), "  " + name, 24f, UiKit.Bone), 1.5f);
            var value = UiKit.Shadowed(UiKit.Label(UiKit.Fill(track, "Value", 0f), "", 22f, UiKit.Bone, TextAlignmentOptions.Right), 1.5f);
            root.gameObject.SetActive(false);
            return new Meter { Root = root.gameObject, Fill = fill, Colour = image, Value = value };
        }

        void BuildLines()
        {
            _status = UiKit.Shadowed(UiKit.Label(UiKit.Rect(_root, "Status", new Vector2(0.5f, 0f), new Vector2(76f, ToolSize + 50f), new Vector2(1150f, 40f)),
                                                 "", 27f, UiKit.Bone, TextAlignmentOptions.Center));
            _toastRoot = UiKit.Rect(_root, "Toasts", new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(900f, 160f));
            _diagnostics = UiKit.Shadowed(UiKit.Label(UiKit.Rect(_root, "Diagnostics", Vector2.one, new Vector2(-20f, -90f), new Vector2(900f, 30f)),
                                                      "", 20f, UiKit.Ash, TextAlignmentOptions.Right));
            _diagnostics.gameObject.SetActive(false);

            var menu = UiKit.Rect(_root, "Menu", Vector2.one, new Vector2(-18f, -18f), new Vector2(120f, 56f));
            UiKit.Button(menu, "Menu", 28f, () => MenuRequested?.Invoke());
            _speed = UiKit.Button(UiKit.Rect(_root, "Speed", Vector2.one, new Vector2(-148f, -18f), new Vector2(140f, 56f)), "Speed 1", 26f, () =>
            {
                GameClock.NextSpeed();
                Refresh();
            });
        }

        public event System.Action MenuRequested;
    }
}
