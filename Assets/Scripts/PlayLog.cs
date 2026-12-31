using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    public enum Mark
    {
        // Number is the step.
        Guidance,
        GuidanceOff,
        GuidanceDone,

        // The first time something was used. Number says which, where there is more than one.
        Marked,
        Built,
        Set,
        Cast,
        Grabbed,
        Slapped,
        Possessed,
        SetOff,
        Sold,
        Adorned,

        // Every time.
        Learned,
        PortalOpened,
        GateOpened,
        DugThrough,
        Raid,
        RaidOver,
        RivalMarches,
        Unpaid,
        Fell,
        Left,
        HeartDown,
    }

    [Serializable]
    public class PlayNote
    {
        public Mark What;
        public float At;
        public int Number;
    }

    /// <summary>A while in which the player did nothing, and how things stood when it began.</summary>
    [Serializable]
    public class Lull
    {
        public float At;

        /// <summary>By the clock on the wall, whatever the speed of the game.</summary>
        public float Seconds;
        public int Gold, Creatures, Heroes;
    }

    [Serializable]
    public class PlayLogData
    {
        /// <summary>When it was begun, in seconds of play. Later than 0 in a run out of an older save, and -1 before that.</summary>
        public float From = -1f;

        /// <summary>False for good once any of the run was played in the Sugar Kingdom, and in a save too old to tell.</summary>
        public bool Sendable;

        /// <summary>Seconds by the clock on the wall, without the menus.</summary>
        public float Real;
        public List<PlayNote> Notes = new List<PlayNote>();
        public List<Lull> Lulls = new List<Lull>();

        /// <summary>What lay in the vault, minute by minute.</summary>
        public List<int> Gold = new List<int>();
        public int Paydays;

        /// <summary>How many frames took how many milliseconds. The last one is for all that took longer.</summary>
        public int[] Frames = new int[PlayLog.Buckets];

        /// <summary>Who broke the heart, and how many there were on each side of it.</summary>
        public string Striker = "";
        public int Defenders, Attackers, Rivals;
    }

    /// <summary>
    /// How a run was played, for whoever wants to know where a player got lost or bored. Only
    /// listens, like <see cref="Annals"/>, and sends nothing itself: the player copies the
    /// report, or has said yes to <see cref="Mailbox"/>. There is nothing in it that is not about the game.
    /// </summary>
    public class PlayLog
    {
        public const int Buckets = 101;

        /// <summary>This long without a click or a key is worth asking about.</summary>
        public const float LullSeconds = 30f;

        // ponytail: a run without end stops being written down here. Drop the dullest, as Annals does, if anybody gets that far.
        const int MostNotes = 600;

        /// <summary>A frame longer than this was not played: the tab was away.</summary>
        const float Away = 1f;

        const string Key = "dk.playlog";

        readonly Dungeon _dungeon;
        readonly PlayLogData _data;
        Lull _lull;
        bool _raided, _marching;

        public PlayLogData Data => _data;

        /// <summary>Tells one sitting from another, and says nothing of who sat there. Not in the save: a run lost and then loaded again is two.</summary>
        public string Sitting { get; } = Guid.NewGuid().ToString("N");

        public PlayLog(Dungeon dungeon)
        {
            _dungeon = dungeon;
            _data = dungeon.State.Log;
            if (_data.From < 0f)
            {
                _data.From = dungeon.State.Elapsed;
                _data.Sendable = _data.From == 0f;
            }
            if (_data.Frames.Length != Buckets) _data.Frames = new int[Buckets];
            _raided = dungeon.Heroes.HeroCount > 0;

            dungeon.Rooms.RoomChanged += (x, z) =>
            {
                var room = dungeon.Rooms.GetRoom(new Vector2Int(x, z));
                if (Array.IndexOf(Rooms, room) >= 0 || room == RoomType.Bridge) Once(Mark.Built, (int)room);
            };
            dungeon.Defences.Placed += piece => Once(Mark.Set, (int)piece.Kind);
            dungeon.Spells.WasCast += (spell, _) => Once(Mark.Cast, (int)spell);
            dungeon.Hand.Grabbed += _ => Once(Mark.Grabbed);
            dungeon.Hand.Slapped += _ => Once(Mark.Slapped);
            dungeon.Possession.Changed += inside =>
            {
                if (inside) Once(Mark.Possessed);
            };
            dungeon.Outings.SetOff += () => Once(Mark.SetOff);
            dungeon.Ornaments.Changed += () =>
            {
                if (dungeon.State.Ornaments.Pieces.Count > 0) Once(Mark.Adorned);
            };

            dungeon.Research.Learned += topic => Write(Mark.Learned, (int)topic);
            dungeon.Heroes.DugThrough += _ => Write(Mark.DugThrough);
            dungeon.Heroes.WaveArrived += _ => Write(Mark.Raid, dungeon.Heroes.HeroCount);
            dungeon.Creatures.CreatureLeft += (creature, _) => Write(creature.Health <= 0 ? Mark.Fell : Mark.Left, (int)creature.Kind);
            int missed = dungeon.Creatures.MissedPayments;
            dungeon.Creatures.Payday += paid =>
            {
                int unpaid = dungeon.Creatures.MissedPayments - missed;
                missed += unpaid;
                if (dungeon.Creatures.CreatureCount > 0) _data.Paydays++;
                if (!paid) Write(Mark.Unpaid, unpaid);
            };
            dungeon.Heart.Damaged += (health, most) =>
            {
                for (int left = 75; left > 0; left -= 25) if (health * 100 <= most * left) Once(Mark.HeartDown, left);
            };
            // Not on Heart.Destroyed: whoever keeps the report at the end would be told before this is known.
            dungeon.Director.Ended += outcome =>
            {
                EndLull();
                if (outcome != Outcome.Lost) return;

                _data.Striker = Plainly(() => dungeon.Heart.Striker is HeroAI hero ? HeroCatalog.NameOf(hero.Kind)
                    : dungeon.Heart.Striker is CreatureAI theirs ? CreatureCatalog.NameOf(theirs.Kind) + T(" of the other keeper", " rywala") : "");
                _data.Defenders = Standing(dungeon.Creatures);
                _data.Attackers = dungeon.Heroes.HeroCount;
                if (dungeon.Rival != null) _data.Rivals = Standing(dungeon.Rival.Creatures);
            };

            if (dungeon.Rival == null) return;
            _marching = dungeon.Rival.Phase == RivalPhase.Marching;
            dungeon.Rival.PhaseChanged += phase =>
            {
                if (phase == RivalPhase.Marching && !_marching) Write(Mark.RivalMarches);
                _marching = phase == RivalPhase.Marching;
            };
        }

        static int Standing(CreatureManager creatures)
        {
            int count = 0;
            foreach (var creature in creatures.Creatures) if (creature.Health > 0 && !creature.IsAway) count++;
            return count;
        }

        // ---------------------------------------------------------------- listening

        /// <param name="seconds">Since the last call, by the clock on the wall.</param>
        /// <param name="acted">Whether a button or a key was down.</param>
        /// <param name="playing">False in a menu and with the window out of sight, where nobody is expected to do anything.</param>
        public void Tick(float seconds, bool acted, bool playing)
        {
            if (_dungeon.Director.Finished) return;

            float now = _dungeon.State.Elapsed;
            while (_data.From + _data.Gold.Count * 60f <= now) _data.Gold.Add(_dungeon.Economy.Gold);
            // Nobody but the player marks anything; digging is also done by heroes and by the other keeper.
            if (_dungeon.Grid.QueuedCount > 0) Once(Mark.Marked);
            if (_dungeon.Creatures.PortalConnected) Once(Mark.PortalOpened);
            if (_dungeon.Heroes.GateReachable) Once(Mark.GateOpened);
            bool raided = _dungeon.Heroes.HeroCount > 0;
            if (_raided && !raided) Write(Mark.RaidOver);
            _raided = raided;

            if (!playing || acted) EndLull();
            if (!playing || seconds > Away) return;

            _data.Real += seconds;
            _data.Frames[Mathf.Min(Buckets - 1, Mathf.FloorToInt(seconds * 1000f))]++;
            if (acted) return;

            _lull ??= new Lull { At = now, Gold = _dungeon.Economy.Gold, Creatures = _dungeon.Creatures.CreatureCount, Heroes = _dungeon.Heroes.HeroCount };
            _lull.Seconds += seconds;
            // Kept from the moment it counts, so that a run nobody came back to shows where it stopped.
            if (_lull.Seconds >= LullSeconds && !_data.Lulls.Contains(_lull)) _data.Lulls.Add(_lull);
        }

        void EndLull() => _lull = null;

        /// <summary>A piece of advice put up for the first time.</summary>
        public void Advised(int step) => Once(Mark.Guidance, step);

        /// <summary>All of it followed to the end.</summary>
        public void AdviceDone() => Once(Mark.GuidanceDone);

        /// <summary>Turned off before it was over.</summary>
        public void AdviceRefused(int step) => Write(Mark.GuidanceOff, step);

        /// <summary>A room, a door, a trap or a captive, in which only the player deals.</summary>
        public void Sold() => Once(Mark.Sold);

        bool Has(Mark what, int number = 0) => _data.Notes.Exists(n => n.What == what && n.Number == number);

        void Once(Mark what, int number = 0)
        {
            if (!Has(what, number)) Write(what, number);
        }

        void Write(Mark what, int number = 0)
        {
            if (_data.Notes.Count < MostNotes) _data.Notes.Add(new PlayNote { What = what, At = _dungeon.State.Elapsed, Number = number });
        }

        // ---------------------------------------------------------------- the last one

        /// <summary>The report of the run played last, or nothing. For whoever closed the game before copying it.</summary>
        public static string Last => PlayerPrefs.GetString(Key, "");

        public static void Keep(string report)
        {
            try
            {
                PlayerPrefs.SetString(Key, report);
                PlayerPrefs.Save();
            }
            catch (PlayerPrefsException)
            {
                // A browser that keeps nothing. There is still the button at the end of the run.
            }
        }

        // ---------------------------------------------------------------- telling

        static readonly RoomType[] Rooms =
        {
            RoomType.Treasury, RoomType.Lair, RoomType.Hatchery, RoomType.TrainingRoom, RoomType.Library, RoomType.Workshop, RoomType.GuardPost, RoomType.Prison,
        };

        static readonly DefenceKind[] Pieces = { DefenceKind.WoodDoor, DefenceKind.IronDoor, DefenceKind.SpikeTrap, DefenceKind.FireTrap };

        static bool _sweet;

        /// <summary>In ordinary words whatever the look, so that one report can be laid beside another.</summary>
        static string Plainly(Func<string> tell)
        {
            bool sweet = _sweet = Sweet;
            Sweet = false;
            try
            {
                return tell();
            }
            finally
            {
                Sweet = sweet;
            }
        }

        static string Clock(float seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";

        /// <param name="version">Of the game, and the size of its window: things only Unity knows.</param>
        public string Report(string version, int width, int height) => Plainly(() => Compose(version, width, height));

        string Compose(string version, int width, int height)
        {
            var state = _dungeon.State;
            var plan = state.Map;
            var heroes = _dungeon.Heroes;
            var text = new StringBuilder();

            void Line(string line) => text.Append(line).Append('\n');
            void Part(string title) => text.Append('\n').Append(title.ToUpperInvariant()).Append('\n');

            Line(T("Play report, Grimburrow ", "Raport z partii, Grimburrow ") + version);
            Line(plan.Name + ", " + Challenge.Get(plan.Difficulty).Name + T(", map ", ", mapa ") + plan.Seed + (plan.Endless && plan.Day > 0 ? T(", without end", ", bez końca") : "") +
                 (plan.Burdens.Count > 0 ? T(", burdens: ", ", utrudnienia: ") + string.Join(", ", plan.Burdens.ConvertAll(Burdens.NameOf)) : "") +
                 T(", in English", ", po polsku") + (_sweet ? T(", candy look", ", wygląd cukierkowy") : ""));
            Line((state.Result == Outcome.Won ? T("Won", "Wygrana") : state.Result == Outcome.Lost ? T("Lost", "Przegrana") : T("Not finished", "Niedokończona")) +
                 T(" at ", ", czas gry ") + Clock(state.Elapsed) + T(", by the clock ", ", czas prawdziwy ") + Clock(_data.Real));
            if (_data.From > 0f) Line(T("Written down from ", "Zapis od ") + Clock(_data.From));
            Line(T($"Raids: {heroes.WavesSent}, heroes slain: {heroes.Repelled}, gold stolen: {heroes.GoldStolen}", $"Najazdy: {heroes.WavesSent}, zabici bohaterowie: {heroes.Repelled}, skradzione złoto: {heroes.GoldStolen}"));
            Line(T($"Creatures: {_dungeon.Creatures.CreatureCount}, lost: {_dungeon.Creatures.Fallen}, walked out: {_dungeon.Creatures.Departed}", $"Stwory: {_dungeon.Creatures.CreatureCount}, polegli: {_dungeon.Creatures.Fallen}, odeszli: {_dungeon.Creatures.Departed}"));

            if (state.Result == Outcome.Lost)
            {
                Part(T("The end", "Koniec"));
                Line(T("Heart broken by: ", "Kto rozbił serce: ") + (_data.Striker.Length > 0 ? _data.Striker : T("not known", "nie wiadomo")) +
                     T($". Defenders left: {_data.Defenders}, heroes inside: {_data.Attackers}", $". Żywi obrońcy: {_data.Defenders}, bohaterowie w lochu: {_data.Attackers}") +
                     (plan.Rival ? T(", creatures of the other keeper: ", ", stwory rywala: ") + _data.Rivals : ""));
            }

            Part(T("What happened", "Oś czasu"));
            foreach (var note in _data.Notes)
                if (note.What > Mark.GuidanceDone) Line(Clock(note.At) + "  " + Tell(note));
            if (_data.Notes.Count >= MostNotes) Line(T("(too long to go on)", "(dalszego ciągu już nie zapisano)"));

            Part(T("Guidance", "Samouczek"));
            var steps = _data.Notes.FindAll(n => n.What <= Mark.GuidanceDone);
            if (steps.Count == 0) Line(T("Not shown", "Niewyświetlany"));
            for (int i = 0; i < steps.Count; i++)
            {
                float until = i + 1 < steps.Count ? steps[i + 1].At : state.Elapsed;
                Line(Clock(steps[i].At) + "  " + (steps[i].What == Mark.GuidanceDone ? T("followed to the end", "ukończony")
                     : steps[i].What == Mark.GuidanceOff ? T("turned off at: ", "wyłączony na kroku: ") + StepName(steps[i].Number)
                     : StepName(steps[i].Number) + ", " + Clock(until - steps[i].At) + (i + 1 == steps.Count ? T(", the last one shown", ", ostatni pokazany krok") : "")));
            }

            Part(T($"Doing nothing for {LullSeconds} s or more", $"Przestoje od {LullSeconds} s"));
            if (_data.Lulls.Count == 0) Line(T("None", "Brak"));
            foreach (var lull in _data.Lulls)
                Line(Clock(lull.At) + "  " + Mathf.RoundToInt(lull.Seconds) + T($" s; gold {lull.Gold}, creatures {lull.Creatures}, heroes {lull.Heroes}", $" s; złoto {lull.Gold}, stwory {lull.Creatures}, bohaterowie {lull.Heroes}"));

            Part(T("Gold, minute by minute", "Złoto co minutę"));
            Line(string.Join(" ", _data.Gold));
            Line(T($"Paydays: {_data.Paydays}, not covered: ", $"Wypłaty: {_data.Paydays}, w tym nieopłacone: ") + _data.Notes.FindAll(n => n.What == Mark.Unpaid).Count);

            Part(T("Never used", "Nieużyte"));
            var unused = Unused();
            Line(unused.Count > 0 ? string.Join(", ", unused) : T("None", "Brak"));

            Part(T("Frames", "Płynność"));
            Line(T($"Usual frame {Frame(0.5f)}, worst 5% from {Frame(0.95f)}, window {width}x{height}", $"Typowa klatka {Frame(0.5f)}, najgorsze 5% od {Frame(0.95f)}, okno {width}x{height}"));
            return text.ToString();
        }

        /// <summary>How long a frame took, longer than the given share of them.</summary>
        string Frame(float share)
        {
            long all = 0, passed = 0;
            foreach (int n in _data.Frames) all += n;
            if (all == 0) return "?";

            int ms = 0;
            while (ms < Buckets - 1 && (passed += _data.Frames[ms]) <= all * share) ms++;
            return ms == Buckets - 1 ? "100+ ms" : ms + " ms";
        }

        List<string> Unused()
        {
            var plan = _dungeon.Plan;
            var research = _dungeon.Research;
            var unused = new List<string>();

            void Ask(Mark what, int number, bool locked)
            {
                if (!Has(what, number)) unused.Add(NameOf(what, number) + (locked ? T(" (not learned)", " (nieopracowane)") : ""));
            }

            foreach (var room in Rooms)
                if (!plan.Banned.Contains(room)) Ask(Mark.Built, (int)room, Research.Needs(room, out var topic) && !research.Knows(topic));
            if (!plan.Banned.Contains(RoomType.Workshop))
                foreach (var piece in Pieces) Ask(Mark.Set, (int)piece, Research.Needs(piece, out var topic) && !research.Knows(topic));
            foreach (var spell in Spellbook.All) Ask(Mark.Cast, (int)spell, Research.Needs(spell, out var topic) && !research.Knows(topic));
            Ask(Mark.Grabbed, 0, false);
            Ask(Mark.Slapped, 0, false);
            Ask(Mark.Possessed, 0, false);
            Ask(Mark.Sold, 0, false);
            if (HasWater()) Ask(Mark.Built, (int)RoomType.Bridge, false);
            if (!plan.Outings) return unused;

            Ask(Mark.SetOff, 0, false);
            Ask(Mark.Adorned, 0, false);
            return unused;
        }

        bool HasWater()
        {
            var grid = _dungeon.Grid;
            for (int x = 0; x < grid.Width; x++)
            for (int z = 0; z < grid.Depth; z++)
                if (grid.GetTileState(x, z) == TileState.Water) return true;
            return false;
        }

        /// <summary>What <see cref="Tutorial"/> calls its steps. Kept here as numbers, so that a report has one name for each.</summary>
        public static string StepName(int step)
        {
            switch (step)
            {
                case 0: return T("Dig", "Kopanie");
                case 1: return T("Somewhere for the gold", "Miejsce na złoto");
                case 2: return T("Beds", "Legowiska");
                case 3: return T("Food", "Jedzenie");
                case 4: return T("The portal", "Portal");
                case 5: return T("A library", "Biblioteka");
                case 6: return T("Choose what to learn", "Wybór badań");
                case 7: return T("Hold the line", "Obrona");
                default: return T("The rest is yours", "Reszta należy do Ciebie");
            }
        }

        static string NameOf(Mark what, int number)
        {
            switch (what)
            {
                case Mark.Built: return RoomCatalog.NameOf((RoomType)number);
                case Mark.Set: return Defences.Get((DefenceKind)number).Name;
                case Mark.Grabbed: return T("Lifting a creature", "Podniesienie stwora");
                case Mark.Slapped: return T("A slap", "Klaps");
                case Mark.Possessed: return T("Possession", "Wcielenie");
                case Mark.SetOff: return T("An outing", "Wyprawa");
                case Mark.Sold: return T("Selling", "Sprzedaż");
                case Mark.Adorned: return T("An ornament", "Ozdoba");
                case Mark.Cast:
                    switch ((Spell)number)
                    {
                        case Spell.Lightning: return T("Lightning", "Piorun");
                        case Spell.Heal: return T("Heal", "Uzdrowienie");
                        case Spell.Rally: return T("Rally", "Zbiórka");
                        default: return T("Summon imp", "Nowy chochlik");
                    }
                default: return "";
            }
        }

        static string NameOf(Topic topic)
        {
            switch (topic)
            {
                case Topic.TrainingRoom: return RoomCatalog.NameOf(RoomType.TrainingRoom);
                case Topic.Workshop: return RoomCatalog.NameOf(RoomType.Workshop);
                case Topic.GuardPost: return RoomCatalog.NameOf(RoomType.GuardPost);
                case Topic.IronDoor: return NameOf(Mark.Set, (int)DefenceKind.IronDoor);
                case Topic.FireTrap: return NameOf(Mark.Set, (int)DefenceKind.FireTrap);
                case Topic.Lightning: return NameOf(Mark.Cast, (int)Spell.Lightning);
                case Topic.Heal: return NameOf(Mark.Cast, (int)Spell.Heal);
                default: return NameOf(Mark.Cast, (int)Spell.Rally);
            }
        }

        public static string Tell(PlayNote note)
        {
            int n = note.Number;
            switch (note.What)
            {
                case Mark.Marked: return T("the first rock marked for digging", "pierwsza skała zaznaczona do kopania");
                case Mark.Learned: return T("learned: ", "opracowane: ") + NameOf((Topic)n);
                case Mark.PortalOpened: return T("way to the portal open", "droga do portalu otwarta");
                case Mark.GateOpened: return T("way to the hero gate open", "droga do bramy bohaterów otwarta");
                case Mark.DugThrough: return T("the heroes dug their own way in", "bohaterowie sami się przekopali");
                case Mark.Raid: return T("a raid, heroes inside: ", "najazd, bohaterowie w lochu: ") + n;
                case Mark.RaidOver: return T("no heroes left inside", "w lochu nie ma już bohaterów");
                case Mark.RivalMarches: return T("the other keeper's army sets out", "armia rywala wyrusza");
                case Mark.Unpaid: return T("wages not paid, creatures: ", "brak na wypłatę, stwory bez zapłaty: ") + n;
                case Mark.Fell: return T("killed: ", "poległ stwór: ") + CreatureCatalog.NameOf((CreatureKind)n);
                case Mark.Left: return T("gone for good: ", "stwór przepadł lub odszedł: ") + CreatureCatalog.NameOf((CreatureKind)n);
                case Mark.HeartDown: return T($"the heart down to {n}%", $"serce spadło do {n}%");
                default: return T("first: ", "pierwszy raz: ") + NameOf(note.What, n);
            }
        }
    }
}
