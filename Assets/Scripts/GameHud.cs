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
            new ToolSpec { Tool = PlayerTool.BuildTreasury, Name = "Treasury", Blurb = "Gold needs somewhere to lie." },
            new ToolSpec { Tool = PlayerTool.BuildLair, Name = "Lair", Blurb = "One creature moves in per tile, and mends its wounds there." },
            new ToolSpec { Tool = PlayerTool.BuildTrainingRoom, Name = "Training room", Blurb = "Creatures spend your gold here and come out stronger." },
            new ToolSpec { Tool = PlayerTool.Sell, Name = "Sell", Blurb = "Tears out a room tile for half of what it cost." },
            new ToolSpec { Tool = PlayerTool.Lightning, Name = "Lightning", Blurb = "Burns every hero near the spot." },
            new ToolSpec { Tool = PlayerTool.Heal, Name = "Heal", Blurb = "Closes the wounds of every creature near the spot." },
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

        const float ToolSize = 92f;
        const float ToolGap = 8f;
        const float ToastLife = 4.5f;

        GameBootstrap _game;
        RectTransform _root;
        CanvasGroup _group;
        readonly List<ToolButton> _tools = new List<ToolButton>();
        readonly List<Toast> _toasts = new List<Toast>();
        RectTransform _toastRoot, _tip;
        TextMeshProUGUI _gold, _capacity, _crew, _roster, _payday, _status, _tipName, _tipText, _raid, _diagnostics;
        Meter _heart, _lord;
        float _refreshTimer, _shownGold, _frameTime;

        static readonly StringBuilder Builder = new StringBuilder(160);

        /// <summary>True while a menu is up and the world should ignore the player.</summary>
        public static bool MenuOpen;

        public RectTransform Canvas { get; private set; }

        public void Configure(GameBootstrap game)
        {
            _game = game;
            Canvas = BuildCanvas();
            _root = UiKit.Fill(Canvas, "Hud");
            _group = _root.gameObject.AddComponent<CanvasGroup>();

            BuildPurse();
            BuildToolbar();
            BuildMap();
            BuildMeters();
            BuildLines();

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
            int wages = WageBill();
            _payday.text = wages > 0 ? $"{wages}g in {Mathf.CeilToInt(_game.Creatures.SecondsToPayday)}s" : "no wages due";
            _payday.color = wages > economy.Gold ? UiKit.Blood : UiKit.Ash;

            foreach (var tool in _tools) RefreshTool(tool);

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
            int cost = CostOf(tool.Spec.Tool);
            bool affordable = cost <= _game.Economy.Gold;
            bool active = _game.Tools.CurrentTool == tool.Spec.Tool;

            tool.Button.Tint = active ? new Color(2.1f, 1.45f, 0.75f) : Color.white;
            tool.Cost.text = cost > 0 ? cost.ToString() : string.Empty;
            tool.Cost.color = affordable ? UiKit.Gold : UiKit.Blood;
            tool.Icon.color = affordable ? Color.white : new Color(0.42f, 0.38f, 0.36f, 0.85f);
            float left = PlayerTools.IsSpell(tool.Spec.Tool, out var spell) ? _game.Spells.CooldownLeft(spell) : 0f;
            tool.Cooldown.rectTransform.anchorMax = new Vector2(1f, left);
        }

        int CostOf(PlayerTool tool) => PlayerTools.IsSpell(tool, out var spell)
            ? _game.Spells.CostOf(spell)
            : RoomCatalog.CostOf(PlayerTools.RoomOf(tool));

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
            if (heroes.LordSent) return "The Lord of the Land";
            if (heroes.HeroCount > 0) return heroes.HeroCount == 1 ? "A hero inside" : heroes.HeroCount + " heroes inside";
            if (heroes.SecondsToRaid < 0f) return "The gate is still sealed";
            return (heroes.WavesUntilLord == 0 ? "The Lord in " : "Raid in ") + Mathf.CeilToInt(heroes.SecondsToRaid) + "s";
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
                    return "The Lord of the Land is here, and he is not after the gold. Throw everybody at him.";

                int loot = 0;
                for (int i = 0; i < heroes.Heroes.Count; i++)
                    if (heroes.Heroes[i] != null) loot += heroes.Heroes[i].CarriedGold;

                return loot > 0
                    ? "A hero is making off with " + loot + " gold. Kill it and the loot drops."
                    : "Heroes are after your vault. Drop creatures in their way.";
            }

            // Creatures walking out is the most expensive thing that can be going wrong.
            if (creatures.CreatureCount > 0 && economy.Gold < WageBill())
                return "Payday needs " + WageBill() + " gold and you have " + economy.Gold +
                       ". Creatures leave after three missed paydays.";

            // A full vault does not stall anything, it just quietly wastes every seam the imps
            // break, so nothing on screen would say so unless this does.
            if (rooms.StorageCapacity > 0 && rooms.FreeCapacity == 0)
                return "The vaults are full and gold is staying on the floor. Build a treasury [2].";

            if (rooms.LairCount == 0)
                return "Build a lair [3]. Creatures need a tile each before they will move in.";

            if (creatures.ArrivalBlocker != null && rooms.HasPortal)
                return creatures.PortalConnected || _game.Fog.IsExplored(rooms.PortalCell)
                    ? "Portal: " + creatures.ArrivalBlocker
                    : "Somewhere out there is a portal. The map shows roughly where: dig towards it.";

            // Only worth saying before the first raid, while it is still news.
            if (heroes.GateReachable && heroes.WavesSent == 0)
                return "You have dug through to a hero gate. House some creatures before they come.";

            if (heroes.WavesSent > 0 && !heroes.LordSent)
                return heroes.WavesUntilLord > 0
                    ? heroes.WavesUntilLord + (heroes.WavesUntilLord == 1 ? " more raid" : " more raids") + " before the Lord of the Land comes for the heart."
                    : "The Lord of the Land comes next.";

            return string.Empty;
        }

        /// <summary>The Lord of the Land while he is in the dungeon, or null.</summary>
        HeroAI TheLord()
        {
            foreach (var hero in _game.Heroes.Heroes)
                if (hero != null && hero.Kind == HeroKind.Lord && hero.IsAlive) return hero;

            return null;
        }

        /// <summary>What the next payday will cost, so the warning can name a number.</summary>
        int WageBill()
        {
            int total = 0;
            foreach (var creature in _game.Creatures.Creatures)
                if (creature != null) total += creature.Wage;

            return total;
        }

        // ---------------------------------------------------------------- toasts

        void HookToasts()
        {
            var creatures = _game.Creatures;
            var heroes = _game.Heroes;
            creatures.CreatureArrived += c => Say($"A {CreatureCatalog.NameOf(c.Kind).ToLowerInvariant()} has come through the portal", UiKit.Bone);
            creatures.CreatureLeft += (c, why) => Say($"A {CreatureCatalog.NameOf(c.Kind).ToLowerInvariant()} is gone: {why}", UiKit.Blood);
            creatures.Payday += paid =>
            {
                if (creatures.CreatureCount == 0) return;
                Say(paid ? "Payday. Everybody is content" : "Payday, and not enough gold to go round", paid ? UiKit.Gold : UiKit.Blood);
            };
            heroes.RaidArrived += h => Say(h.Kind == HeroKind.Lord ? "The Lord of the Land has come"
                                         : h.Kind == HeroKind.Thief ? "A thief slips in through the gate"
                                         : "A knight marches in through the gate", UiKit.Blood);
            heroes.HeroGone += (h, killed, loot) => Say(killed ? "A hero has fallen"
                : loot > 0 ? $"A hero got away with {loot} gold" : "A hero has fled", killed ? UiKit.Gold : UiKit.Blood);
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
            var panel = UiKit.Rect(_root, "Purse", topLeft, new Vector2(18f, -18f), new Vector2(400f, 158f));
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
        }

        void BuildToolbar()
        {
            float width = Toolbar.Length * (ToolSize + ToolGap) - ToolGap + 36f;
            var bottom = new Vector2(0.5f, 0f);
            var panel = UiKit.Rect(_root, "Toolbar", bottom, new Vector2(0f, 14f), new Vector2(width, ToolSize + 32f));
            UiKit.Paint(panel, UiKit.Panel, Color.white, true);

            for (int i = 0; i < Toolbar.Length; i++)
            {
                var spec = Toolbar[i];
                var rect = UiKit.Rect(panel, spec.Name, new Vector2(0f, 0.5f),
                                      new Vector2(18f + i * (ToolSize + ToolGap), 0f), Vector2.one * ToolSize);
                // Grows from its middle, not from its left edge.
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition += new Vector2(ToolSize * 0.5f, 0f);

                var button = UiKit.Button(rect, null, 0f, () => _game.Tools.SelectTool(spec.Tool));
                button.Face.sprite = UiKit.Slot;
                var icon = Picture(rect, Icons.Of(spec.Tool), new Vector2(0.5f, 0.5f), new Vector2(0f, 3f), ToolSize - 18f);

                var shade = UiKit.Fill(rect, "Cooldown", 6f);
                shade.anchorMax = new Vector2(1f, 0f);
                var cooldown = UiKit.Paint(shade, null, new Color(0f, 0f, 0f, 0.65f));

                UiKit.Shadowed(UiKit.Label(UiKit.Rect(rect, "Key", new Vector2(0f, 1f), new Vector2(10f, -4f), new Vector2(30f, 28f)),
                                           (i + 1).ToString(), 22f, UiKit.Ash));
                var cost = UiKit.Shadowed(UiKit.Label(UiKit.Rect(rect, "Cost", new Vector2(1f, 0f), new Vector2(-9f, 3f), new Vector2(80f, 28f)),
                                                      "", 25f, UiKit.Gold, TextAlignmentOptions.Right));
                _tools.Add(new ToolButton { Spec = spec, Button = button, Cost = cost, Icon = icon, Cooldown = cooldown });
            }

            _tip = UiKit.Rect(_root, "Tip", bottom, new Vector2(0f, ToolSize + 58f), new Vector2(620f, 96f));
            UiKit.Paint(_tip, UiKit.Panel, Color.white);
            _tipName = UiKit.Label(UiKit.Rect(_tip, "Name", new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(580f, 34f)),
                                   "", 28f, UiKit.Gold, TextAlignmentOptions.Left, true);
            _tipText = UiKit.Label(UiKit.Rect(_tip, "Text", new Vector2(0f, 1f), new Vector2(20f, -42f), new Vector2(580f, 50f)),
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
            _heart = BuildMeter(new Vector2(0f, -18f), "Dungeon heart", Icons.Heart, new Color(0.92f, 0.13f, 0.09f));
            _lord = BuildMeter(new Vector2(0f, -76f), "Lord of the Land", Icons.Of(ModelKind.Lord), new Color(0.32f, 0.62f, 1f));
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
            _status = UiKit.Shadowed(UiKit.Label(UiKit.Rect(_root, "Status", new Vector2(0.5f, 0f), new Vector2(0f, ToolSize + 56f), new Vector2(1150f, 40f)),
                                                 "", 27f, UiKit.Bone, TextAlignmentOptions.Center));
            _toastRoot = UiKit.Rect(_root, "Toasts", new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(900f, 160f));
            _diagnostics = UiKit.Shadowed(UiKit.Label(UiKit.Rect(_root, "Diagnostics", Vector2.one, new Vector2(-20f, -90f), new Vector2(900f, 30f)),
                                                      "", 20f, UiKit.Ash, TextAlignmentOptions.Right));
            _diagnostics.gameObject.SetActive(false);

            var menu = UiKit.Rect(_root, "Menu", Vector2.one, new Vector2(-18f, -18f), new Vector2(120f, 56f));
            UiKit.Button(menu, "Menu", 28f, () => MenuRequested?.Invoke());
        }

        public event System.Action MenuRequested;
    }
}
