using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static DK.Lang;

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

        static ToolSpec[] Toolbar() => new[]
        {
            new ToolSpec { Tool = PlayerTool.Dig, Name = T("Dig", "Kopanie"), Blurb = T("Mark rock for the imps. Also your hand: left click lifts a creature, right click drops it or slaps it.", "Zaznacza skałę do wykopania. To także Twoja ręka: lewy przycisk podnosi stwora, a prawy go upuszcza albo daje mu klapsa.") },
            new ToolSpec { Tool = PlayerTool.BuildTreasury, Name = T("Treasury", "Skarbiec"), Blurb = T("Gold needs somewhere to lie. Every four tiles draw a Drakeling.", "Tu chochliki składają złoto, a jego blask przyciąga smoczątka, po jednym na każde cztery pola.") },
            new ToolSpec { Tool = PlayerTool.BuildLair, Name = T("Lair", "Legowisko"), Blurb = T("One creature moves in per tile, and mends its wounds there.", "Na każdym polu zamieszka jeden stwór, który będzie tu spał i leczył rany.") },
            new ToolSpec { Tool = PlayerTool.BuildHatchery, Name = T("Hatchery", "Wylęgarnia"), Blurb = T("Grubs to eat. Hungry creatures turn sour. Draws Shellbacks.", "Dostarcza larw, bez których stwory robią się głodne i nieznośne, a przy okazji zwabia do lochu skorupiaki.") },
            new ToolSpec { Tool = PlayerTool.BuildTrainingRoom, Name = T("Training room", "Sala treningowa"), Blurb = T("Creatures spend your gold here and come out stronger. Draws Brutes.", "Stwory wydają tu Twoje złoto, ale wychodzą silniejsze, a na wieść o treningach ściągają do lochu osiłki.") },
            new ToolSpec { Tool = PlayerTool.BuildLibrary, Name = T("Library", "Biblioteka"), Blurb = T("Where the locked tools are worked out. Draws Scribes.", "Skrybowie, których przyciąga zapach starych ksiąg, opracowują tu narzędzia, które są jeszcze zablokowane.") },
            new ToolSpec { Tool = PlayerTool.BuildWorkshop, Name = T("Workshop", "Warsztat"), Blurb = T("Makes the crates that doors and traps are built from. Draws Tinkers.", "Majstrowie, których przyciąga warsztat, składają tu skrzynie z częściami do drzwi i pułapek.") },
            new ToolSpec { Tool = PlayerTool.BuildGuardPost, Name = T("Guard post", "Posterunek"), Blurb = T("Creatures stand watch here, so put it where heroes have to pass. Draws Boneguards.", "Stwory pełnią tu wartę, więc najlepiej zbudować go na drodze bohaterów. Do takiej służby najchętniej zgłaszają się kostnicy.") },
            new ToolSpec { Tool = PlayerTool.BuildPrison, Name = T("Prison", "Więzienie"), Blurb = T("Beaten heroes end up here, one to a tile, and one tile stays free for the jailer. Ransom them with the selling tool, or have them talked round. Their friends will come for them.", "Trafiają tu pokonani bohaterowie, a jedno pole zostaje dla strażnika, który może przeciągnąć ich na Twoją stronę. Narzędziem sprzedaży odeślesz jeńca za okup, zanim towarzysze przyjdą go odbić.") },
            new ToolSpec { Tool = PlayerTool.BuildBridge, Name = T("Bridge", "Most"), Blurb = T("Planks over water, starting from the bank. A lake left alone keeps heroes out, and a bridge cannot be taken back.", "Kładka przez wodę, budowana od brzegu. Jezioro bez mostu zatrzymuje bohaterów, a raz postawionego mostu nie da się rozebrać.") },
            new ToolSpec { Tool = PlayerTool.Sell, Name = T("Sell", "Sprzedaż"), Blurb = T("Tears out a room tile, a door or a trap for half of what it cost. Sends a captive home for a ransom.", "Usuwa pole komnaty, drzwi albo pułapkę i zwraca połowę ceny, a jeńca odsyła do domu za okup.") },
            new ToolSpec { Tool = PlayerTool.WoodDoor, Name = T("Wooden door", "Drewniane drzwi"), Blurb = T("Holds heroes up in a corridor. Thieves pick the lock.", "Zatrzymują bohaterów w korytarzu, choć złodziej poradzi sobie z zamkiem.") },
            new ToolSpec { Tool = PlayerTool.IronDoor, Name = T("Iron door", "Żelazne drzwi"), Blurb = T("Three times as stubborn, with no lock to pick. Only a sapper gets through quickly.", "Wytrzymują trzy razy dłużej niż drewniane i nie mają zamka, przy którym mógłby majstrować złodziej, więc szybko sforsuje je tylko saper.") },
            new ToolSpec { Tool = PlayerTool.SpikeTrap, Name = T("Spike trap", "Kolce"), Blurb = T("Hurts whoever steps on it, five times over, and then wants a fresh crate.", "Ranią każdego bohatera, który na nie wejdzie, ale po pięciu razach potrzebują nowej skrzyni.") },
            new ToolSpec { Tool = PlayerTool.FireTrap, Name = T("Fire trap", "Pułapka ogniowa"), Blurb = T("Burns everybody close by at once. Best where they bunch up behind a door.", "Parzy naraz wszystkich bohaterów w pobliżu, dlatego najlepiej działa tam, gdzie tłoczą się przed drzwiami.") },
            new ToolSpec { Tool = PlayerTool.Lightning, Name = T("Lightning", "Piorun"), Blurb = T("Burns every hero near the spot.", "Razi wszystkich bohaterów w pobliżu wskazanego miejsca.") },
            new ToolSpec { Tool = PlayerTool.Heal, Name = T("Heal", "Uzdrowienie"), Blurb = T("Closes the wounds of every creature near the spot.", "Leczy rany wszystkich stworów w pobliżu wskazanego miejsca.") },
            new ToolSpec { Tool = PlayerTool.Rally, Name = T("Rally", "Zbiórka"), Blurb = T("Plants a banner, and your creatures leave what they are doing and gather there.", "Wbija w ziemię sztandar, a stwory rzucają swoje zajęcia i gromadzą się wokół niego.") },
            new ToolSpec { Tool = PlayerTool.Possess, Name = T("Possess", "Wcielenie"), Blurb = T("Climb into a creature to fight or an imp to dig, half as hard again. It costs 2 gold a second, and nobody gives orders while you are gone.", "Wejdź w skórę stwora, by walczyć, albo chochlika, by kopać, a ciosy będą o połowę mocniejsze. Kosztuje 2 szt. złota na sekundę i nikt w tym czasie nie wydaje rozkazów.") },
            new ToolSpec { Tool = PlayerTool.SummonImp, Name = T("Summon imp", "Nowy chochlik"), Blurb = T("One more pair of hands. Each costs more than the last.", "Przyda się jeszcze jedna para rąk, choć każda następna kosztuje więcej.") },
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
            public TextMeshProUGUI Name, Value;
            public RawImage Icon;
        }

        class Toast
        {
            public RectTransform Root;
            public CanvasGroup Group;
            public TextMeshProUGUI Show;
            public Vector2Int? Cell;
            public Component Who;
            public bool Stays;
            public float Age;
            public float Life => Stays ? 60f : 7f;
        }

        const float ToolSize = 68f;
        const float ToolGap = 4f;

        /// <summary>Between rooms, things that are put on the floor, and spells.</summary>
        const float GroupGap = 14f;
        const float ToastWide = 760f, ToastTall = 40f;
        const int MostToasts = 6;

        GameBootstrap _game;
        RectTransform _root;
        CanvasGroup _group;
        readonly List<ToolButton> _tools = new List<ToolButton>();
        readonly List<Toast> _toasts = new List<Toast>();
        readonly List<RawImage> _faces = new List<RawImage>(), _afterFaces = new List<RawImage>();
        RectTransform _toastRoot, _tip, _wave, _after, _twists, _card;
        TextMeshProUGUI _twistText;
        const float TwistWide = 540f;
        Image _statusPlate;
        TextMeshProUGUI _gold, _capacity, _crew, _roster, _payday, _status, _tipName, _tipText, _raid, _diagnostics;
        TextMeshProUGUI _grubs, _crates, _study, _waveText, _cardText;
        UiButton _speed;
        WavePlan _shownWave, _shownAfter;
        Meter _heart, _lord;
        HeroKind? _lordKind;
        CreatureAI _bought;
        GameObject _moveHeart, _toolbar;
        TextMeshProUGUI _goal;
        float _refreshTimer, _shownGold, _frameTime;
        bool _lastStand;

        static readonly StringBuilder Builder = new StringBuilder(160);

        /// <summary>True while a menu is up and the world should ignore the player.</summary>
        public static bool MenuOpen;

        /// <summary>While the player is in somebody's skin there is nothing to click.</summary>
        public bool Inside
        {
            set
            {
                _toolbar.SetActive(!value);
                Refresh();
            }
        }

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
            BuildGoal();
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
            _capacity.text = T("of ", "z ") + economy.Capacity;
            _capacity.color = full ? UiKit.Blood : UiKit.Ash;

            _crew.text = _game.Imps.Count.ToString();
            _roster.text = _game.Creatures.CreatureCount.ToString();
            int wages = _game.Creatures.WageBill;
            _payday.text = wages > 0 ? wages + T("g in ", " zł za ") + Mathf.CeilToInt(_game.Creatures.SecondsToPayday) + "s" : T("no wages due", "bez wypłat");
            _payday.color = wages > economy.Gold ? UiKit.Blood : UiKit.Ash;

            int grubs = 0;
            foreach (var cell in _game.Rooms.TilesOf(RoomType.Hatchery)) grubs += _game.Larder.StockAt(cell);
            _grubs.text = grubs.ToString();
            _grubs.color = grubs == 0 && _game.Creatures.CreatureCount > 0 ? UiKit.Blood : UiKit.Bone;
            _crates.text = _game.Workshop.Parts + "/" + _game.Workshop.Capacity;
            _study.text = _game.Research.Complete ? T("all read", "gotowe")
                : _game.Rooms.CountOf(RoomType.Library) == 0 ? T("no library", "brak")
                : Percent(_game.Research.Progress(_game.Research.Current)) + T(" read", "");
            _speed.Caption.text = T("Speed ", "Tempo ") + GameClock.Speed;

            foreach (var tool in _tools) RefreshTool(tool);
            RefreshWave();
            RefreshCard();

            Show(_heart, _game.Heart.Health, _game.Heart.MaxHealth, _game.Heart.Damage > 0f || _game.Heroes.LordSent);
            var lord = TheLord();
            if (lord != null && _lordKind != lord.Kind)
            {
                _lordKind = lord.Kind;
                _lord.Name.text = "  " + HeroCatalog.NameOf(lord.Kind);
                _lord.Icon.texture = Icons.Of(Models.Of(lord.Kind));
            }

            Show(_lord, lord != null ? lord.Health : 0, lord != null ? lord.MaxHealth : 1, lord != null);

            _goal.text = GoalLine();
            bool canMove = _game.Heart.CanMove;
            if (_moveHeart.activeSelf != canMove) _moveHeart.SetActive(canMove);
            foreach (var hero in _game.Heroes.Heroes)
            {
                if (hero == null || hero.Bribed == null || hero.Bribed == _bought) continue;
                _bought = hero.Bribed;
                Say(_bought.Soul.Name + T(" has taken the Crown's money", " bierze pieniądze Korony i odchodzi"), UiKit.Blood, null, _bought);
            }

            // Once a raid, however often they are sent back to work and called again.
            bool desperate = false;
            foreach (var imp in _game.Imps) desperate |= imp.State == ImpState.Defending;
            if (desperate && !_lastStand)
                Say(T("Your imps have dropped their work to defend the heart", "Chochliki rzuciły robotę i bronią serca"), UiKit.Blood, _game.Heart.Cell);
            _lastStand = desperate || _lastStand && _game.Heroes.HeroCount > 0;

            _raid.text = RaidLine();
            _raid.color = _game.Heroes.HeroCount > 0 ? UiKit.Blood : UiKit.Ash;
            _status.text = BuildStatus();
            if (_statusPlate != null) _statusPlate.rectTransform.sizeDelta = new Vector2(_status.text.Length > 0 ? Mathf.Min(_status.preferredWidth, 1400f) + 40f : 0f, 46f);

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
            else if (_game.Research.Choose(topic)) Say(T("The library turns to ", "Biblioteka bada teraz: ") + NameOf(topic), new Color(0.60f, 0.82f, 1f));
            Refresh();
        }

        static string NameOf(Topic topic)
        {
            switch (topic)
            {
                case Topic.TrainingRoom: return T("the training room", "sala treningowa");
                case Topic.Workshop: return T("the workshop, its doors and spikes", "warsztat, drzwi i kolce");
                case Topic.GuardPost: return T("the guard post", "posterunek");
                case Topic.IronDoor: return T("iron doors", "żelazne drzwi");
                case Topic.FireTrap: return T("fire traps", "pułapki ogniowe");
                case Topic.Lightning: return T("lightning", "piorun");
                case Topic.Heal: return T("healing", "uzdrowienie");
                default: return T("the rally banner", "zbiórka pod sztandarem");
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
            if (heroes.LordSent) return Boss;
            if (heroes.HeroCount > 0) return heroes.HeroCount == 1 ? T("A hero inside", "Bohater w lochu") : T(heroes.HeroCount + " heroes inside", "Bohaterowie w lochu: " + heroes.HeroCount);
            if (heroes.SecondsToDigIn >= 0f) return T("They dig in: ", "Przekopią się za ") + Mathf.CeilToInt(heroes.SecondsToDigIn) + "s";
            if (heroes.SecondsToRaid < 0f) return T("The gate is still sealed", "Brama jest zamknięta");
            return (heroes.WavesUntilLord > 0 ? T("Raid in ", "Najazd za ") : _game.Plan.Storms ? T("They storm in ", "Szturm za ") : T("The commander in ", "Dowódca za ")) + Mathf.CeilToInt(heroes.SecondsToRaid) + "s";
        }

        string Boss => HeroCatalog.NameOf(_game.Plan.Boss);

        /// <summary>How far whatever this map counts has got, or how long until the one to outlive.</summary>
        string GoalLine()
        {
            if (_game.Plan.Endless)
            {
                var kept = RunSettings.Records;
                int most = _game.Plan.Day == 0 ? kept.BestOf(_game.Plan.Kind, true)?.MostRaids ?? 0 : kept.Data.Day == _game.Plan.Day ? kept.Data.DayMostRaids : 0;
                return T("Raids ", "Najazdy ") + Records.RaidsHeld(_game.Dungeon.State) + (most > 0 ? T(", best ", ", rekord ") + most : "");
            }

            int now = _game.Director.Progress, all = _game.Plan.GoalAmount;
            if (all <= 0)
                return _game.Heroes.LordSent ? T("The commander is here", "Dowódca już tu jest")
                    : T("Raids before the commander: ", "Najazdy przed dowódcą: ") + _game.Heroes.WavesUntilLord;

            switch (_game.Plan.Goal)
            {
                case Goal.HoardGold: return T("Gold ", "Złoto ") + now + "/" + all;
                case Goal.Garrison: return T("Creatures ", "Stwory ") + now + "/" + all;
                case Goal.SlayHeroes: return T("Heroes slain ", "Zabici wrogowie ") + now + "/" + all;
                case Goal.Unearth: return T("Chambers ", "Komnaty ") + now + "/" + all;
                case Goal.HoldOut: return T("Hold out ", "Wytrwaj ") + $"{Mathf.Max(0, all - now) / 60}:{Mathf.Max(0, all - now) % 60:00}";
                case Goal.MoveHeart: return _game.Heart.IsHeldUp ? T("The heart is held up", "Serce nie może przejść") : T("The way of the heart ", "Droga serca ") + now + "%";
                case Goal.Scholar: return T("Subjects ", "Badania ") + now + "/" + all;
                case Goal.Silence: return T("Castle bell ", "Dzwon twierdzy ") + (all - now) + "%";
                case Goal.Conquer: return T("Their heart ", "Serce rywala ") + (all - now) + "%";
                default: return T("Champions ", "Mistrzowie ") + now + "/" + all;
            }
        }

        string BuildStatus()
        {
            var tools = _game.Tools;
            var heroes = _game.Heroes;
            var creatures = _game.Creatures;
            var rooms = _game.Rooms;
            var economy = _game.Economy;

            var inside = _game.Dungeon.Possession.Body;
            if (inside is ImpAI)
                return T("An imp.   WASD to walk, mouse to look and to dig the rock ahead, Esc to come back",
                         "Chochlik.   WASD: ruch, mysz: rozglądanie się i kopanie skały przed sobą, Esc: powrót");
            if (inside is CreatureAI body)
                return T($"{body.Soul.Name}: {body.Health} of {body.MaxHealth} health.   WASD to walk, mouse to look and strike, Esc to come back",
                         $"{body.Soul.Name}: {body.Health} z {body.MaxHealth} zdrowia.   WASD: ruch, mysz: rozglądanie się i ciosy, Esc: powrót");

            // Whatever the cursor is refusing right now is the most useful thing to say.
            if (tools.HoverRefusal != null) return T("Not here: ", "Nie tutaj: ") + tools.HoverRefusal;
            if (tools.CurrentTool == PlayerTool.PlaceOrnament) return OutingPages.Tip;

            var rival = _game.Dungeon.Rival;
            if (rival != null && rival.Phase == RivalPhase.Marching)
                return T("The other keeper's creatures are coming for your heart. Call yours together before they get here.", "Stwory rywala idą po Twoje serce, więc zwołaj swoje, zanim tamte dotrą na miejsce.");

            // A raid outranks every slow problem: it is the only one with a clock on it.
            if (heroes.HeroCount > 0)
            {
                if (heroes.LordSent)
                    return Boss + T(" is in the dungeon. ", " jest już w lochu. ") + Lands.WeaknessOf(_game.Plan.Boss);

                if (_game.Heart.IsHeldUp)
                    return T("Nobody will carry the heart past a hero. Clear the way.", "Nikt nie przeniesie serca obok bohatera, więc najpierw trzeba oczyścić drogę.");

                if (_game.Heart.IsMoving || _game.Plan.Storms && heroes.WavesUntilLord == 0 || heroes.IsStormed)
                    return T("They are after the heart and not the gold. Put creatures between them and it.", "Złoto ich nie obchodzi, bo idą prosto po serce, więc zagródź im drogę stworami.");

                int loot = 0;
                for (int i = 0; i < heroes.Heroes.Count; i++)
                    if (heroes.Heroes[i] != null) loot += heroes.Heroes[i].CarriedGold;

                return loot > 0
                    ? T("A hero is making off with " + loot + " gold. Kill it and the loot drops.", "Bohater ucieka z łupem (" + loot + " szt. złota). Zabij go, a złoto zostanie w lochu.")
                    : T("Heroes are after your vault. Drop creatures in their way.", "Bohaterowie idą po Twoje złoto, więc upuść kilka stworów na ich drodze do skarbca.");
            }

            if (rival != null && rival.Phase == RivalPhase.Tunnelling)
                return T("The other keeper is digging towards you. A door in the tunnel will buy you time.", "Rywal przekopuje się w Twoją stronę, ale drzwi postawione w tunelu dadzą Ci trochę czasu.");

            // Creatures walking out is the most expensive thing that can be going wrong.
            if (creatures.CreatureCount > 0 && economy.Gold < creatures.WageBill)
                return T("Payday needs " + creatures.WageBill + " gold and you have " + economy.Gold + ". Creatures leave after three missed paydays.",
                         "Wypłata pochłonie " + creatures.WageBill + " szt. złota, a masz " + economy.Gold + ". Po trzech zaległych stwory odejdą.");

            if (_game.Heart.CanMove)
                return T("The way to the new chamber is open. Once the heart sets out, they will all come for it.", "Droga do nowej komnaty stoi otworem. Gdy serce wyruszy, przybiegną po nie wszyscy.");

            // A full vault does not stall anything, it just quietly wastes every seam the imps
            // break, so nothing on screen would say so unless this does.
            if (rooms.StorageCapacity > 0 && rooms.FreeCapacity == 0)
                return T("The vaults are full and gold is staying on the floor. Build a treasury [2].", "Skarbce są już pełne, a złoto zostaje na ziemi, dopóki nie zbudujesz kolejnych pól skarbca [2].");

            if (rooms.LairCount == 0)
                return T("Build a lair [3]. Creatures need a tile each before they will move in.", "Zbuduj legowisko [3], bo każdy stwór potrzebuje własnego pola, zanim się wprowadzi.");

            // By name, because it is that one you can still do something about.
            foreach (var creature in creatures.Creatures)
                if (creature != null && creature.Anger > 0.5f && creature.Complaint != null)
                    return creature.Soul.Name + T(" is about to walk out: ", " zaraz odejdzie. Powód: ") + creature.Complaint + ".";

            if (rooms.CountOf(RoomType.Hatchery) == 0)
                return T("Nobody has anything to eat. Build a hatchery [4].", "Stwory nie mają co jeść, więc pora zbudować wylęgarnię [4].");

            if (creatures.ArrivalBlocker != null && rooms.HasPortal)
                return creatures.PortalConnected || _game.Fog.IsExplored(rooms.PortalCell)
                    ? "Portal: " + creatures.ArrivalBlocker
                    : T("Somewhere out there is a portal. The map shows roughly where: dig towards it.", "Gdzieś w skale tkwi portal, a mapa pokazuje z grubsza, w którą stronę do niego kopać.");

            if (rooms.CountOf(RoomType.Library) == 0 && !_game.Plan.Banned.Contains(RoomType.Library))
                return T("The dark tools have to be worked out first. Build a library [6].", "Narzędzia, które na pasku są ciemne, trzeba najpierw opracować w bibliotece [6].");

            // Only worth saying before the first raid, while it is still news.
            if (heroes.GateReachable && heroes.WavesSent == 0)
                return T("You have dug through to a hero gate. House some creatures before they come.", "Droga do bramy bohaterów jest już przekopana, więc sprowadź stwory, zanim ktoś z niej wyjdzie.");

            if (rival != null) return _game.Plan.GoalText + ".";

            if (_game.Dungeon.Fortress is Fortress castle)
                return _game.Grid.IsConnectedToBase(castle.Bell.Cell)
                    ? T("The castle stands open. Get your creatures ready, then lead them to the bell with a rally, which costs nothing here.", "Droga do twierdzy stoi otworem. Przygotuj stwory do walki, a potem poprowadź je pod dzwon zbiórką, która nic tu nie kosztuje.")
                    : T("Get into the castle by its gate, under the wall or over the flooded hall. Whoever digs slowly near the walls is not heard.", "Do twierdzy dostaniesz się bramą, podkopem pod murem albo mostem przez zalane lochy. Przy murach kop powoli, a nikt Cię nie usłyszy.");

            if (_game.Plan.Storms)
                return heroes.WavesUntilLord == 0 && heroes.WavesSent > 0
                    ? T("They have stopped caring about the gold. Every raid from now on is after the heart.", "Złoto przestało ich obchodzić i od tej pory każdy najazd idzie prosto po serce.")
                    : _game.Plan.GoalText + ".";

            if (_game.Plan.Goal == Goal.HoardGold && !heroes.LordSent)
                return T($"{economy.Gold} of the {_game.Plan.GoalAmount} gold that wins this map. The High Marshal comes after {heroes.WavesUntilLord} more raids.",
                         $"Do zwycięstwa: {economy.Gold} z {_game.Plan.GoalAmount} szt. złota. Najazdów do przybycia Marszałka: {heroes.WavesUntilLord}.");

            if (_game.Plan.Endless)
                return heroes.WavesSent == 0 ? _game.Plan.GoalText + "."
                    : T($"Fame so far: {Records.FameOf(_game.Dungeon.State)}. Every raid is stronger than the last.", $"Zdobyta sława: {Records.FameOf(_game.Dungeon.State)}. Każdy najazd jest silniejszy od poprzedniego.");

            if (heroes.WavesSent > 0 && !heroes.LordSent)
                return heroes.WavesUntilLord > 0
                    ? T(heroes.WavesUntilLord + (heroes.WavesUntilLord == 1 ? " more raid" : " more raids") + ", and then for the heart comes " + Boss + ".",
                        "Jeszcze " + heroes.WavesUntilLord + Plural(heroes.WavesUntilLord, " najazd", " najazdy", " najazdów") + ", a potem po serce przyjdzie " + Boss + ".")
                    : T("Leading the next raid: ", "Następny najazd poprowadzi ") + Boss + ".";

            return string.Empty;
        }

        /// <summary>A commander while one is in the dungeon, or null.</summary>
        HeroAI TheLord()
        {
            foreach (var hero in _game.Heroes.Heroes)
                if (hero != null && HeroCatalog.Commands(hero.Kind) && hero.IsAlive) return hero;

            return null;
        }

        // ---------------------------------------------------------------- toasts

        void HookToasts()
        {
            var creatures = _game.Creatures;
            var heroes = _game.Heroes;
            creatures.CreatureArrived += c => { if (CellOf(c) == _game.Rooms.PortalCell) Say(T($"{c.Soul.Name} the {CreatureCatalog.NameOf(c.Kind)} has come through the portal",
                                                      $"Przez portal przybywa {c.Soul.Name} ({CreatureCatalog.NameOf(c.Kind).ToLowerInvariant()})"), UiKit.Bone, CellOf(c), c); };
            creatures.CreatureLeft += (c, why) => Say(T($"{c.Soul.Name} the {c.KindName} is gone: {why}",
                                                          $"{c.Soul.Name}, {c.KindName.ToLowerInvariant()}, opuszcza loch: {why}"), UiKit.Blood, CellOf(c));
            creatures.Payday += paid =>
            {
                if (creatures.CreatureCount == 0) return;
                Say(paid ? T("Payday. Everybody is content", "Wypłata. Wszyscy są zadowoleni") : T("Payday, and not enough gold to go round", "Wypłata, a złota nie starcza dla wszystkich"), paid ? UiKit.Gold : UiKit.Blood, RoomCell(RoomType.Treasury));
            };
            heroes.WaveArrived += plan =>
            {
                var first = heroes.HeroCount > 0 ? heroes.Heroes[heroes.Heroes.Count - 1] : null;
                var gate = first != null ? CellOf(first) : _game.Rooms.HeroGateCell;
                Say(plan.Lord ? Boss + T(" has come for the heart", " przychodzi po serce")
                    : plan.Storm ? T("They are storming the heart", "Szturm na serce lochu")
                    : plan.Members.Count == 1 ? T(plan.Members[0].Epithet + " comes in through the gate", "Przez bramę wchodzi " + plan.Members[0].Epithet)
                    : T(plan.Members.Count + " heroes come in through the gate", "Przez bramę wchodzi drużyna bohaterów: " + plan.Members.Count), UiKit.Blood, gate, first);
                if (plan.Members.Count == 1) return;
                foreach (var hero in plan.Members)
                    if (hero.Level > 0 || hero.HasPast || !plan.Lord && HeroCatalog.Commands(hero.Kind)) Say(T(hero.Epithet + " is with them", "Jest wśród nich " + hero.Epithet), UiKit.Blood, gate, first);
            };
            heroes.HeroGone += (h, killed, loot) => Say(h.Record.Name + (killed && IsHeld(h.Record) ? T(" is in your prison", h.Record.Female ? " trafiła do Twojego więzienia" : " trafił do Twojego więzienia")
                : killed ? T(" has fallen", h.Record.Female ? " poległa" : " poległ")
                : loot > 0 ? T($" got away with {loot} gold and will be back", $" ucieka z łupem ({loot} szt. złota) i wróci")
                : T(" has fled and will be back", " ucieka i jeszcze wróci")), killed ? UiKit.Gold : UiKit.Blood, CellOf(h));
            _game.Dungeon.Prison.Changed += (captive, fate) =>
            {
                string name = captive.Who.Name;
                if (fate == Fate.Turned) Say(name + T(" works for you now", " od dziś służy Tobie"), UiKit.Gold, captive.Cell);
                if (fate == Fate.Ransomed) Say(T($"{Prison.RansomOf(captive)} gold for {name}, who will be back", $"Okup: {Prison.RansomOf(captive)} szt. złota. {name} jeszcze tu wróci"), UiKit.Gold, captive.Cell);
                if (fate == Fate.Freed) Say(name + T(" is out of the cell", captive.Who.Female ? " uciekła z celi" : " uciekł z celi"), UiKit.Blood, captive.Cell);
            };
            _game.Research.Learned += topic => Say(T("Your scribes have mastered ", "Skrybowie opanowali nowy temat: ") + NameOf(topic), new Color(0.60f, 0.82f, 1f), RoomCell(RoomType.Library));
            _game.Defences.Removed += (piece, byHero) =>
            {
                if (byHero) Say(T("They have wrecked your ", "Bohaterowie zniszczyli: ") + Defences.Get(piece.Kind).Name.ToLowerInvariant(), UiKit.Blood, piece.Cell);
            };
            _game.Heroes.DugThrough += cell => Say(T("The heroes have dug their way in", "Bohaterowie przekopali się do lochu"), UiKit.Blood, cell);
            _game.Dungeon.Discoveries.Opened += find => Say(Found(find), find.Kind == FindKind.Tomb ? UiKit.Blood : UiKit.Gold, find.Cell);
            var rival = _game.Dungeon.Rival;
            if (rival != null)
            {
                var before = rival.Phase;
                // Where it is headed, because where it comes from is for the player to find.
                var home = _game.Rooms.HeartCell;
                rival.PhaseChanged += phase =>
                {
                    if (phase == RivalPhase.Tunnelling) Say(T("Somebody is digging towards you", "Ktoś kopie w Twoją stronę"), UiKit.Blood, home);
                    else if (phase == RivalPhase.Marching) Say(T("The other keeper attacks", "Rywal rusza do ataku"), UiKit.Blood, home);
                    else if (before == RivalPhase.Marching) Say(T("The other keeper's attack has failed", "Atak rywala został odparty"), UiKit.Gold, home);
                    before = phase;
                };
            }

            var castle = _game.Dungeon.Fortress;
            if (castle != null)
            {
                bool rung = castle.Bell.Damage > 0f;
                castle.Heard += noise => Say(T("They have heard you digging, and somebody is coming to look", "W twierdzy usłyszeli kopanie i ktoś idzie sprawdzić, co się dzieje"), UiKit.Blood, noise);
                castle.Bell.Damaged += (_, _) =>
                {
                    if (!rung) Say(T("The bell is ringing, and the whole garrison is running to it", "Dzwon bije na trwogę i cała załoga twierdzy biegnie go bronić"), UiKit.Blood, castle.Bell.Cell);
                    rung = true;
                };
                if (_game.Plan.Defenders.Count > 0 && _game.Director.Elapsed <= 0f)
                    Say(T("Those who once got away from you keep the castle: ", "Twierdzy bronią ci, którzy kiedyś Ci uciekli: ") + string.Join(", ", _game.Plan.Defenders.ConvertAll(d => d.Name)), UiKit.Blood, castle.Gate);
            }

            _game.Fog.Revealed += (x, z) =>
            {
                var cell = new Vector2Int(x, z);
                if (rival != null && cell == rival.Heart.Cell) Say(T("You have found the other keeper's heart", "Serce rywala odnalezione"), new Color(0.80f, 0.55f, 1f), cell);
                if (castle != null && cell == castle.Bell.Cell) Say(T("There is the bell of the castle", "Widać już dzwon twierdzy"), UiKit.Gold, cell);
                if (cell == _game.Rooms.PortalCell) Say(T("You have found the portal", "Portal odnaleziony"), new Color(0.80f, 0.55f, 1f), cell);
                if (cell == _game.Rooms.HeroGateCell) Say(T("A hero gate. They will come through it", "To brama bohaterów. Tędy będą wchodzić"), new Color(0.55f, 0.80f, 1f), cell);
            };
        }

        Vector2Int CellOf(Component who) => _game.Grid.WorldToCell(who.transform.position);

        /// <summary>Any tile of a room, or the heart where there is none.</summary>
        Vector2Int RoomCell(RoomType type) => _game.Rooms.CountOf(type) > 0 ? _game.Rooms.TilesOf(type)[0] : _game.Rooms.HeartCell;

        bool IsHeld(HeroRecord who)
        {
            foreach (var captive in _game.Dungeon.Prison.Captives)
                if (captive.Who == who) return true;

            return false;
        }

        static string Found(Find find)
        {
            switch (find.Kind)
            {
                case FindKind.OldRoom:
                    string room = RoomCatalog.NameOf(find.Room).ToLowerInvariant();
                    return T("Somebody left a " + room + " behind, and it is yours now", "Ktoś porzucił tu komnatę (" + room + "). Teraz należy do Ciebie");
                case FindKind.Prisoner:
                    return T("A prisoner, and glad of any company at all", "Odnaleziony więzień z radością przyłącza się do Ciebie");
                case FindKind.Tomb:
                    return T("A tomb full of gold, and its guards are awake", "Grobowiec pełen złota, a jego strażnicy właśnie się budzą");
                case FindKind.Refuge:
                    return T("The new chamber is within reach", "Nowa komnata jest już osiągalna");
                default:
                    return T("A hoard of gold", "Zakopany skarb");
            }
        }

        /// <summary>
        /// Leaves a message at the top of the screen. One about something that happened somewhere stays
        /// until it is read, or for a good while, and a click on it takes the camera there: to whoever it
        /// is about while they are still around, and otherwise to where it was.
        /// </summary>
        public void Say(string message, Color colour, Vector2Int? cell = null, Component who = null)
        {
            if (_toasts.Count >= MostToasts) Drop(0);

            var rect = UiKit.Rect(_toastRoot, "Message", new Vector2(0.5f, 1f), Vector2.zero, new Vector2(ToastWide, ToastTall));
            var toast = new Toast { Root = rect, Group = rect.gameObject.AddComponent<CanvasGroup>(), Cell = cell, Who = who, Stays = cell != null || who != null };
            UiKit.Button(rect, null, 0f, () => Read(toast)).Face.sprite = UiKit.Slot;
            UiKit.Paint(UiKit.Rect(rect, "Unread", new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(8f, 8f)), null, colour);

            var text = UiKit.Label(UiKit.Rect(rect, "Text", new Vector2(0f, 0.5f), new Vector2(32f, 0f), new Vector2(ToastWide - 122f, ToastTall)), message, 24f, colour);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMin = 13f;
            text.fontSizeMax = 24f;
            toast.Show = UiKit.Label(UiKit.Rect(rect, "Show", new Vector2(1f, 0.5f), new Vector2(-14f, 0f), new Vector2(76f, ToastTall)),
                                     T("show", "pokaż"), 19f, UiKit.Ash, TextAlignmentOptions.Right);
            _toasts.Add(toast);
        }

        void Read(Toast toast)
        {
            if (PlaceOf(toast) is Vector3 place) _game.Rig.LookAt(place);
            int at = _toasts.IndexOf(toast);
            if (at >= 0) Drop(at);
        }

        /// <summary>Where a message leads, or null. Never into the dark, or it would give away what the fog hides.</summary>
        Vector3? PlaceOf(Toast toast)
        {
            var grid = _game.Grid;
            if (toast.Who != null && _game.Fog.IsExplored(grid.WorldToCell(toast.Who.transform.position))) return toast.Who.transform.position;
            if (toast.Cell is Vector2Int cell && _game.Fog.IsExplored(cell)) return grid.CellToWorld(cell);
            return null;
        }

        void Drop(int index)
        {
            Destroy(_toasts[index].Root.gameObject);
            _toasts.RemoveAt(index);
        }

        void TickToasts(float dt)
        {
            // Nobody reads them behind a menu, and nobody can click them from inside a creature.
            bool inside = _game.Dungeon.Possession.IsActive;
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                var toast = _toasts[i];
                if (!MenuOpen && !(inside && toast.Stays)) toast.Age += dt;
                if (toast.Age > toast.Life) Drop(i);
            }

            // Close under the health bars, whichever of them are up.
            float top = _lord.Root.activeSelf ? 140f : _heart.Root.activeSelf ? 82f : 18f;
            _toastRoot.anchoredPosition = new Vector2(0f, Mathf.MoveTowards(_toastRoot.anchoredPosition.y, -top, 400f * dt));

            for (int i = 0; i < _toasts.Count; i++)
            {
                var toast = _toasts[i];
                toast.Group.alpha = Mathf.Min(1f, Mathf.Min(toast.Age * 5f + 0.1f, (toast.Life - toast.Age) * 1.5f));
                toast.Show.enabled = PlaceOf(toast) != null;
                var goal = new Vector2(0f, -(ToastTall + 4f) * (_toasts.Count - 1 - i));
                toast.Root.anchoredPosition = Vector2.Lerp(toast.Root.anchoredPosition, goal, 1f - Mathf.Exp(-10f * dt));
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
            // Nothing is offered that this map forbids.
            var toolbar = System.Array.FindAll(Toolbar(), t => !PlayerTools.IsBanned(t.Tool, _game.Plan));
            float width = toolbar.Length * (ToolSize + ToolGap) - ToolGap + 2f * GroupGap + 36f;
            float along = 18f;
            var bottom = new Vector2(0.5f, 0f);
            // Off centre by what the map takes from the left.
            var panel = UiKit.Rect(_root, "Toolbar", bottom, new Vector2(90f, 14f), new Vector2(width, ToolSize + 30f));
            _toolbar = panel.gameObject;
            UiKit.Paint(panel, UiKit.Panel, Color.white, true);

            for (int i = 0; i < toolbar.Length; i++)
            {
                var spec = toolbar[i];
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

            _tip = UiKit.Rect(_root, "Tip", bottom, new Vector2(90f, ToolSize + 54f), new Vector2(700f, 100f));
            UiKit.Paint(_tip, UiKit.Panel, Color.white);
            _tipName = UiKit.Label(UiKit.Rect(_tip, "Name", new Vector2(0f, 1f), new Vector2(20f, -10f), new Vector2(660f, 34f)),
                                   "", 28f, UiKit.Gold, TextAlignmentOptions.Left, true);
            _tipText = UiKit.Label(UiKit.Rect(_tip, "Text", new Vector2(0f, 1f), new Vector2(20f, -43f), new Vector2(662f, 78f)),
                                   "", 21f, UiKit.Bone, TextAlignmentOptions.TopLeft);
            _tip.gameObject.SetActive(false);
        }

        /// <summary>What is said about a tool, for its button, and null for any other button.</summary>
        public string TipOf(UiButton button)
        {
            foreach (var tool in _tools)
                if (tool.Button == button) return tool.Spec.Name + "\n" + tool.Spec.Blurb;

            return null;
        }

        void TickTip()
        {
            ToolButton hovered = null;
            foreach (var tool in _tools)
                if (tool.Button.Hovered) hovered = tool;

            if (_tip.gameObject.activeSelf != (hovered != null)) _tip.gameObject.SetActive(hovered != null);
            _status.enabled = hovered == null;
            if (_statusPlate != null) _statusPlate.enabled = hovered == null;
            if (hovered == null) return;

            _tipName.text = hovered.Spec.Name;
            _tipText.text = hovered.Spec.Blurb;
            _tip.sizeDelta = new Vector2(700f, Mathf.Max(100f, _tipText.GetPreferredValues(hovered.Spec.Blurb, 662f, 0f).y + 56f));
            if (_game.Tools.IsLocked(hovered.Spec.Tool, out var topic))
                _tipName.text += _game.Rooms.CountOf(RoomType.Library) == 0 ? T("  <color=#9bd1ff>needs a library</color>", "  <color=#9bd1ff>wymaga biblioteki</color>")
                    : topic == _game.Research.Current ? T("  <color=#9bd1ff>being studied</color>", "  <color=#9bd1ff>trwają badania</color>") : T("  <color=#9bd1ff>click to study this next</color>", "  <color=#9bd1ff>kliknij, żeby zacząć badania</color>");
            else if (PlayerTools.IsDefence(hovered.Spec.Tool, out var kind))
                _tipName.text += Defences.Get(kind).Parts == 1 ? T("  <color=#bdab99>takes a crate</color>", "  <color=#bdab99>wymaga skrzyni</color>")
                    : T($"  <color=#bdab99>takes {Defences.Get(kind).Parts} crates</color>", $"  <color=#bdab99>wymaga {Defences.Get(kind).Parts} skrzyń</color>");
        }

        // ---------------------------------------------------------------- who is coming

        void BuildWave()
        {
            _wave = UiKit.Rect(_root, "Next raid", Vector2.zero, new Vector2(18f, WaveTop - 94f), new Vector2(286f, 94f));
            UiKit.Paint(_wave, UiKit.Panel, Color.white, true);
            _waveText = UiKit.Label(UiKit.Rect(_wave, "Who", new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(262f, 28f)),
                                    "", 20f, UiKit.Ash, TextAlignmentOptions.Center);
            // A name with everything it has earned can be twice as long as the panel.
            _waveText.textWrappingMode = TextWrappingModes.NoWrap;
            _waveText.enableAutoSizing = true;
            _waveText.fontSizeMin = 11f;
            _waveText.fontSizeMax = 20f;

            // Why it is not the raid it would have been. A part of the panel, so that it comes and goes with it.
            _twists = UiKit.Rect(_wave, "What is different", Vector2.zero, Vector2.zero, new Vector2(TwistWide, 94f));
            UiKit.Paint(_twists, UiKit.Panel, Color.white);
            _twistText = UiKit.Label(UiKit.Fill(_twists, "Text", 14f), "", 19f, UiKit.Bone, TextAlignmentOptions.Left);

            // Beside it, for as long as somebody has been up to the watchtower to find out.
            _after = UiKit.Rect(_root, "Raid after next", Vector2.zero, new Vector2(312f, WaveTop - 94f), new Vector2(210f, 94f));
            UiKit.Paint(_after, UiKit.Panel, Color.white, true);
            UiKit.Label(UiKit.Rect(_after, "When", new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(190f, 28f)),
                        T("and after them", "a po nich"), 20f, UiKit.Ash, TextAlignmentOptions.Center);
        }

        /// <summary>How far up the corner with the map and the next raid reaches.</summary>
        public const float WaveTop = MapTall + 118f;

        void RefreshWave()
        {
            var heroes = _game.Heroes;
            var plan = heroes.NextWave;
            bool show = plan != null && heroes.SecondsToRaid >= 0f && !heroes.LordSent;
            if (_wave.gameObject.activeSelf != show) _wave.gameObject.SetActive(show);

            var after = show ? heroes.WaveAfter : null;
            if (_after.gameObject.activeSelf != (after != null)) _after.gameObject.SetActive(after != null);
            if (after != null && after != _shownAfter) ShowFaces(_shownAfter = after, _after, _afterFaces, 180f);

            // After whatever stands beside the raid already.
            _twists.anchoredPosition = new Vector2(after != null ? 510f : 294f, 0f);
            if (!show || plan == _shownWave) return;

            ShowTwists(plan);
            ShowFaces(_shownWave = plan, _wave, _faces, 254f);
            int count = plan.Members.Count;
            string who = null;
            foreach (var hero in plan.Members) if (hero.Level > 0 || hero.HasPast) who = hero.Epithet;

            _waveText.text = who ?? (count == 1 ? plan.Members[0].Name : T("next through the gate", "następni goście"));
            _waveText.color = who != null ? UiKit.Blood : UiKit.Ash;
        }

        void ShowTwists(WavePlan plan)
        {
            _twists.gameObject.SetActive(plan.Twists.Count > 0);
            if (plan.Twists.Count == 0) return;

            string text = string.Join("\n", plan.Twists.ConvertAll(twist => Surroundings.TextOf(twist) + "."));
            _twistText.text = text;
            _twists.sizeDelta = new Vector2(TwistWide, Mathf.Max(94f, _twistText.GetPreferredValues(text, TwistWide - 28f, 0f).y + 28f));
        }

        static void ShowFaces(WavePlan plan, RectTransform panel, List<RawImage> faces, float width)
        {
            foreach (var face in faces) Destroy(face.gameObject);
            faces.Clear();

            int count = plan.Members.Count;
            float size = Mathf.Min(52f, width / count);
            for (int i = 0; i < count; i++)
                faces.Add(Picture(panel, Icons.Of(Models.Of(plan.Members[i])), new Vector2(0.5f, 1f), new Vector2((i - (count - 1) * 0.5f) * size, -8f), size));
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
                        : view.Source is HeroAI hero ? Describe(hero)
                        : view.Source is CaptiveBody body ? Describe(body.Captive) : null;

            if (_card.gameObject.activeSelf != (text != null)) _card.gameObject.SetActive(text != null);
            if (text == null) return;

            _cardText.text = text;
            _card.sizeDelta = new Vector2(370f, _cardText.GetPreferredValues(text, 330f, 0f).y + 44f);
        }

        static string Title(string name) => "<size=30><color=#ffcc61>" + name + "</color></size>\n";

        static string Describe(CreatureAI who)
        {
            Builder.Length = 0;
            Builder.Append(Title(who.Soul.Name)).Append(who.KindName);
            if (who.Level > 0) Builder.Append(T(", level ", ", poziom ")).Append(who.Level);
            if (who.Side == Side.Rival)
                return Builder.Append(", ").Append(who.Health).Append('/').Append(who.MaxHealth).Append(T(" health", " zdrowia"))
                              .Append("\n<color=#cc8cff>").Append(T("Works for the other keeper", "Służy rywalowi")).Append("</color>").ToString();
            Builder.Append(", ").Append(who.Health).Append('/').Append(who.MaxHealth).Append(T(" health, wage ", " zdrowia, płaca ")).Append(who.Wage)
                   .Append("\n<color=#bdab99>").Append(Soul.Describe(who.Soul.Trait)).Append("</color>\n").Append(Doing(who));
            if (who.Complaint != null)
                Builder.Append("\n<color=#db291a>").Append(who.Anger > 0.5f ? T("About to leave: ", "Zaraz odejdzie: ") : T("Unhappy: ", "Skarga: ")).Append(who.Complaint).Append("</color>");
            for (int i = who.Soul.Memories.Count - 1; i >= 0; i--)
                Builder.Append("\n<color=#bdab99>").Append(who.Soul.Memories[i]).Append("</color>");
            return Builder.ToString();
        }

        static string TradeOf(HeroRecord who) => who.HasPast ? CreatureCatalog.NameOf(who.Past) : HeroCatalog.NameOf(who.Kind);

        string Describe(Captive who)
        {
            Builder.Length = 0;
            Builder.Append(Title(who.Who.Epithet)).Append(TradeOf(who.Who)).Append(T(", your captive", ", w Twojej niewoli"))
                   .Append(T("\n<color=#ffcc61>Ransom: ", "\n<color=#ffcc61>Okup: ")).Append(Prison.RansomOf(who)).Append(T(" gold</color> (with the selling tool)", " szt. złota</color> (narzędzie sprzedaży)"))
                   .Append(T("\nTalked round: ", "\nPrzekonywanie: ")).Append(Percent(who.Worked / Prison.SecondsFor(who)));
            if (_game.Rooms.FreeLairCount == 0) Builder.Append(T("\n<color=#db291a>Nobody changes sides without a free lair</color>", "\n<color=#db291a>Bez wolnego legowiska nie przejdzie na Twoją stronę</color>"));
            return Builder.ToString();
        }

        static string Doing(CreatureAI who)
        {
            switch (who.State)
            {
                case CreatureState.Sleeping: return T("Asleep", "Śpi");
                case CreatureState.GoingToLair: return T("Off to bed", "Idzie spać");
                case CreatureState.Eating: return T("After a grub", "Szuka larwy na obiad");
                case CreatureState.Fighting: return T("Fighting", "Walczy");
                case CreatureState.Rallying: return T("Gathering at the banner", "Stawia się pod sztandarem");
                case CreatureState.SettingOut: return T("Off to the gate, and up", "Idzie do bramy, żeby ruszyć na górę");
                case CreatureState.Leaving: return T("Leaving for good", "Odchodzi na zawsze");
                case CreatureState.Possessed: return T("Not itself", "Nie jest sobą");
                case CreatureState.Held: return T("In your hand", "Wisi w Twojej ręce");
            }

            switch (who.CurrentJob)
            {
                case JobKind.Train: return T("Training", "Trenuje");
                case JobKind.Research: return T("Studying", "Ślęczy nad księgami");
                case JobKind.Manufacture: return T("Making crates", "Zbija skrzynie");
                case JobKind.Jail: return T("Talking to the captives", "Przekonuje jeńców");
                case JobKind.Guard: return T("Standing watch", "Stoi na warcie");
                default: return who.State == CreatureState.Working ? T("On the way to work", "Idzie do pracy") : T("Wandering about", "Wałęsa się po lochu");
            }
        }

        static string Describe(HeroAI who)
        {
            Builder.Length = 0;
            Builder.Append(Title(who.Record.Epithet)).Append(HeroCatalog.Commands(who.Kind) ? T("Commander", "Dowódca") : TradeOf(who.Record));
            if (who.IsGuard && who.Record.Level > 0) Builder.Append(T(", got away from you before", who.Record.Female ? ", kiedyś Ci uciekła" : ", kiedyś Ci uciekł"));
            else if (who.Record.Level > 0 && !who.Record.HasPast) Builder.Append(T(", been here " + (who.Record.Level == 1 ? "before" : who.Record.Level + " times"), ", " + (who.Record.Level + 1) + ". raz w lochu"));
            Builder.Append(", ").Append(who.Health).Append('/').Append(who.MaxHealth).Append(T(" health", " zdrowia")).Append("\n<color=#bdab99>").Append(Advice(who.Kind)).Append("</color>");
            if (who.Record.Grudge.HasValue)
                Builder.Append("\n<color=#db291a>").Append(T("Armed against every " + CreatureCatalog.NameOf(who.Record.Grudge.Value), "Ma sposób na pokonanie " + OfMany(who.Record.Grudge.Value))).Append("</color>");
            Builder.Append(who.IsGuard ? T("\nKeeps the castle", "\nBroni twierdzy") : who.Record.Stubborn ? T("\nWill never run", "\nNigdy nie ucieka") : who.IsFleeing ? T("\nRunning for the gate", "\nUcieka do bramy") : T("\nWill run when badly hurt", "\nCiężko ranny rzuci się do ucieczki"));
            if (who.CarriedGold > 0) Builder.Append(T("\n<color=#ffcc61>Carrying ", "\n<color=#ffcc61>Niesie złoto: ")).Append(who.CarriedGold).Append(T(" gold", "")).Append("</color>");
            return Builder.ToString();
        }

        static string Advice(HeroKind kind)
        {
            switch (kind)
            {
                case HeroKind.Thief: return T("After the vault. Picks wooden locks, and only fights whoever blocks the way out.", "Idzie po złoto i otwiera drewniane drzwi, a bije tylko tego, kto zagradza mu wyjście.");
                case HeroKind.Lord: return T("After the heart, and nothing else.", "Interesuje go wyłącznie serce lochu.");
                case HeroKind.Breaker:
                case HeroKind.Huntress:
                case HeroKind.Paymaster: return Lands.WeaknessOf(kind);
                case HeroKind.Archer: return T("Shoots from afar. Get somebody close.", "Strzela z daleka, więc trzeba do niego podejść.");
                case HeroKind.Priest: return T("Heals the others. Kill first.", "Leczy pozostałych, więc zacznij od niego.");
                case HeroKind.Wizard: return T("Burns whole crowds. Spread out.", "Pali całe grupy, dlatego lepiej rozstawić stwory z dala od siebie.");
                case HeroKind.Sapper: return T("Takes traps apart and doors down.", "Rozbraja pułapki i wyważa drzwi.");
                default: return T("Stands in front and takes the blows.", "Idzie przodem i przyjmuje ciosy na siebie.");
            }
        }

        void BuildMap()
        {
            var corner = Vector2.zero;
            var panel = UiKit.Rect(_root, "Map", corner, new Vector2(18f, 18f), new Vector2(286f, MapTall));
            UiKit.Paint(panel, UiKit.Panel, Color.white, true);
            var map = UiKit.Rect(panel, "Chart", new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(254f, 254f));
            // Clips the view frame when the camera sits against the edge of the world.
            map.gameObject.AddComponent<RectMask2D>();
            MiniMap.Create(map, _game);
            _raid = UiKit.Label(UiKit.Rect(panel, "Raid", new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(254f, 38f)),
                                "", 24f, UiKit.Ash, TextAlignmentOptions.Center);
        }

        const float MapTall = 326f;

        /// <summary>What wins this map and how far it has got, in sight all the time.</summary>
        void BuildGoal()
        {
            const float Width = 370f, Inner = Width - 40f, Top = 84f;
            var topLeft = new Vector2(0f, 1f);
            var panel = UiKit.Rect(_root, "Goal", Vector2.one, new Vector2(-18f, -Top), new Vector2(Width, 100f));
            UiKit.Paint(panel, UiKit.Panel, Color.white, true);
            UiKit.Label(UiKit.Rect(panel, "Title", topLeft, new Vector2(20f, -10f), new Vector2(Inner, 32f)),
                        T("Your task", "Cel misji"), 25f, UiKit.Gold, TextAlignmentOptions.Left, true);
            var text = UiKit.Label(UiKit.Rect(panel, "Text", topLeft, new Vector2(20f, -44f), new Vector2(Inner, 30f)),
                                   _game.Plan.GoalText + ".", 21f, UiKit.Bone, TextAlignmentOptions.TopLeft);
            float tall = text.GetPreferredValues(text.text, Inner, 0f).y;
            text.rectTransform.sizeDelta = new Vector2(Inner, tall);
            _goal = UiKit.Label(UiKit.Rect(panel, "Progress", topLeft, new Vector2(20f, -48f - tall), new Vector2(Inner, 30f)),
                                "", 22f, UiKit.Gold);
            panel.sizeDelta = new Vector2(Width, tall + 90f);
            GoalBottom = Top + tall + 90f;
        }

        /// <summary>How far down the task reaches. Whatever else wants that corner goes under it.</summary>
        public float GoalBottom { get; private set; }

        void BuildMeters()
        {
            var move = UiKit.Rect(_root, "Move the heart", new Vector2(0.5f, 0f), new Vector2(90f, ToolSize + 102f), new Vector2(430f, 66f));
            UiKit.Button(move, T("Send the heart on its way", "Wyślij serce w drogę"), 29f, () => _game.Heart.Move()).Tint = new Color(2.1f, 1.45f, 0.75f);
            _moveHeart = move.gameObject;
            _heart = BuildMeter(new Vector2(0f, -18f), RoomCatalog.Get(RoomType.DungeonHeart).Name, Icons.Heart, new Color(0.92f, 0.13f, 0.09f));
            _lord = BuildMeter(new Vector2(0f, -76f), HeroCatalog.NameOf(HeroKind.Lord), Icons.Of(ModelKind.Lord), new Color(0.32f, 0.62f, 1f));
        }

        Meter BuildMeter(Vector2 offset, string name, Texture icon, Color colour)
        {
            var root = UiKit.Rect(_root, name, new Vector2(0.5f, 1f), offset, new Vector2(620f, 52f));
            UiKit.Paint(root, UiKit.Slot, Color.white, Sweet);
            var picture = Picture(root, icon, new Vector2(0f, 0.5f), new Vector2(-34f, 0f), 72f);

            var track = UiKit.Fill(root, "Track");
            track.offsetMin = new Vector2(44f, 12f);
            track.offsetMax = new Vector2(-12f, -12f);
            var fill = UiKit.Fill(track, "Fill");
            var image = UiKit.Paint(fill, UiKit.Bar, colour);
            var label = UiKit.Shadowed(UiKit.Label(UiKit.Fill(track, "Name", 0f), "  " + name, 24f, UiKit.Bone), 1.5f);
            var value = UiKit.Shadowed(UiKit.Label(UiKit.Fill(track, "Value", 0f), "", 22f, UiKit.Bone, TextAlignmentOptions.Right), 1.5f);
            root.gameObject.SetActive(false);
            return new Meter { Root = root.gameObject, Fill = fill, Colour = image, Name = label, Icon = picture, Value = value };
        }

        void BuildLines()
        {
            // Pale letters on a pale ground need something behind them. It takes clicks, so that having them read digs nothing.
            if (Sweet) _statusPlate = UiKit.Paint(UiKit.Rect(_root, "Status plate", new Vector2(0.5f, 0f), new Vector2(90f, ToolSize + 46f), new Vector2(0f, 46f)), UiKit.Slot, Color.white, true);
            _status = UiKit.Shadowed(UiKit.Label(UiKit.Rect(_root, "Status", new Vector2(0.5f, 0f), new Vector2(90f, ToolSize + 50f), new Vector2(1400f, 40f)),
                                                 "", 27f, UiKit.Bone, TextAlignmentOptions.Center));
            _toastRoot = UiKit.Rect(_root, "Toasts", new Vector2(0.5f, 1f), new Vector2(0f, -18f), new Vector2(ToastWide, 0f));
            _diagnostics = UiKit.Shadowed(UiKit.Label(UiKit.Rect(_root, "Diagnostics", Vector2.one, new Vector2(-490f, -30f), new Vector2(900f, 30f)),
                                                      "", 20f, UiKit.Ash, TextAlignmentOptions.Right));
            _diagnostics.gameObject.SetActive(false);

            var menu = UiKit.Rect(_root, "Menu", Vector2.one, new Vector2(-18f, -18f), new Vector2(120f, 56f));
            UiKit.Button(menu, "Menu", 28f, () => MenuRequested?.Invoke());
            _speed = UiKit.Button(UiKit.Rect(_root, "Speed", Vector2.one, new Vector2(-148f, -18f), new Vector2(140f, 56f)), T("Speed 1", "Tempo 1"), 26f, () =>
            {
                GameClock.NextSpeed();
                Refresh();
            });
        }

        public event System.Action MenuRequested;
    }
}
