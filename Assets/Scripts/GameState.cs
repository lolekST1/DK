using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// Everything a run is, in one object. The rule classes own no state of their own: each is
    /// handed its part of this and works on it in place, so what is written to a save is what
    /// the game is running on and not a copy that somebody has to remember to keep up.
    ///
    /// The shape follows what <see cref="JsonUtility"/> can carry: public fields, arrays and
    /// lists, no dictionaries and no nulls. Maps are flat arrays indexed by
    /// <see cref="GridManager.Index(int,int)"/>. Somebody referring to somebody else does it by
    /// number, and 0 is nobody. Lists keep their order, because ties are settled by it.
    /// </summary>
    [Serializable]
    public class GameState
    {
        /// <summary>Goes up whenever an old save would no longer make sense.</summary>
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;

        /// <summary>When it was written down, in a form that sorts. Empty until then.</summary>
        public string SavedAt = "";

        public MapPlan Map = new MapPlan();
        public List<Find> Finds = new List<Find>();
        public IncidentData Incident = new IncidentData();

        /// <summary>Seconds played, at whatever speed they were played.</summary>
        public float Elapsed;
        public Outcome Result;
        public List<Entry> Annals = new List<Entry>();

        /// <summary>How it was played. Empty in saves from before anybody asked.</summary>
        public PlayLogData Log = new PlayLogData();

        public GameState() { }

        public GameState(MapPlan map) => Map = map;

        public GridData Grid = new GridData();
        public ExplorationData Fog = new ExplorationData();
        public RoomData Rooms = new RoomData();
        public LooseData Loose = new LooseData();
        public EconomyData Economy = new EconomyData();
        public LarderData Larder = new LarderData();
        public ResearchData Research = new ResearchData();
        public WorkshopData Workshop = new WorkshopData();
        public PrisonData Prison = new PrisonData();
        public DefencesData Defences = new DefencesData();
        public SpellData Spells = new SpellData();
        public HeartData Heart = new HeartData();
        public List<ImpData> Imps = new List<ImpData>();
        public CreaturesData Creatures = new CreaturesData();
        public HeroesData Heroes = new HeroesData();

        // Not in saves from before there was anywhere to go: nobody is away then, and nothing was brought back.
        public OutingData Outings = new OutingData();
        public OrnamentsData Ornaments = new OrnamentsData();

        /// <summary>The other keeper. Empty unless <see cref="MapPlan.Rival"/>.</summary>
        public RivalData Rival = new RivalData();

        /// <summary>The heroes' own castle. Empty unless <see cref="MapPlan.Castle"/>.</summary>
        public FortressData Fortress = new FortressData();

        /// <summary>Who is on the battlefield, in the order they got there.</summary>
        public List<int> Combatants = new List<int>();

        /// <summary>Who the player is holding, last picked up last.</summary>
        public List<int> Held = new List<int>();
    }

    /// <summary>
    /// Random numbers that can be put down and picked up again where they were left, which
    /// System.Random cannot.
    /// </summary>
    [Serializable]
    public class Dice
    {
        public int State = 1;

        public Dice() { }

        public Dice(int seed)
        {
            // Neighbouring seeds start far apart, and zero is the one state xorshift never leaves.
            unchecked { State = (int)((uint)seed * 2654435761u ^ 0x9E3779B9u); }
            if (State == 0) State = 1;
            Next(2);
            Next(2);
        }

        /// <summary>From 0 up to, and not including, the limit.</summary>
        public int Next(int limit)
        {
            unchecked
            {
                uint s = (uint)State;
                s ^= s << 13;
                s ^= s >> 17;
                s ^= s << 5;
                State = (int)s;
                return (int)((s >> 1) % (uint)limit);
            }
        }
    }

    [Serializable]
    public class GridData
    {
        public int Width, Depth;
        public TileState[] Tiles = new TileState[0];
        public bool[] Marked = new bool[0];
        public int[] Claims = new int[0];

        /// <summary>Marked tiles, in the order they were marked.</summary>
        public List<Vector2Int> Queue = new List<Vector2Int>();

        /// <summary>The last number given to anybody. The heart is always the first.</summary>
        public int LastId = DungeonHeart.Number;
    }

    [Serializable]
    public class ExplorationData
    {
        public bool[] Seen = new bool[0];

        /// <summary>Caverns marked by a player who does not know they are there.</summary>
        public bool[] Fooled = new bool[0];
    }

    [Serializable]
    public class RoomData
    {
        public RoomType[] Rooms = new RoomType[0];
        public int[] Stored = new int[0];
        public int[] LairOwner = new int[0];

        /// <summary>Tiles nobody paid for, so nobody is paid for them either.</summary>
        public bool[] Inherited = new bool[0];

        /// <summary>Every tile with a room on it, in the order they were built.</summary>
        public List<Vector2Int> Built = new List<Vector2Int>();
        public Vector2Int PortalCell, HeroGateCell;
        public int Gold;
    }

    /// <summary>Another keeper has what the player has, less the workshop, the prison and the spells.</summary>
    [Serializable]
    public class RivalData
    {
        public Vector2Int HeartCell, PortalCell;
        public RoomData Rooms = new RoomData();
        public EconomyData Economy = new EconomyData();
        public LarderData Larder = new LarderData();
        public ResearchData Research = new ResearchData();
        public CreaturesData Creatures = new CreaturesData();
        public HeartData Heart = new HeartData();
        public List<DiggerData> Crew = new List<DiggerData>();

        /// <summary>Rock the crew is to dig, the most pressing first.</summary>
        public List<Vector2Int> Orders = new List<Vector2Int>();
        public RivalPhase Phase;
        public float ThinkTimer, Age;

        /// <summary>The age at which looking for gold is worth it again.</summary>
        public float LookAgain;

        /// <summary>The age before which it starts no war, however strong it is.</summary>
        public float Truce;

        /// <summary>How many it wants for the next attack, how many set out on this one, and how many there have been.</summary>
        public int Muster, Marched, Attacks;
    }

    [Serializable]
    public class DiggerData : ActorData
    {
        public DiggerState State;
        public Vector2Int Target;
        public int Gold, Health;
        public float Timer;
    }

    [Serializable]
    public class LooseData
    {
        public int[] Amounts = new int[0];
        public int[] Claims = new int[0];
        public List<Vector2Int> Piles = new List<Vector2Int>();
        public int Total;
    }

    [Serializable]
    public class EconomyData
    {
        public int TotalBanked, TotalSpilled;
    }

    [Serializable]
    public class LarderData
    {
        public float[] Stock = new float[0];
    }

    [Serializable]
    public class ResearchData
    {
        public bool[] Known = new bool[DK.Research.All.Length];
        public float[] Done = new float[DK.Research.All.Length];
        public Topic Current = DK.Research.All[0];
    }

    [Serializable]
    public class WorkshopData
    {
        public int Parts;
        public float Work;
    }

    [Serializable]
    public class DefencesData
    {
        public List<Defence> Pieces = new List<Defence>();
    }

    [Serializable]
    public class SpellData
    {
        public float[] Cooldowns = new float[Spellbook.All.Length];

        /// <summary>What the price of another imp is counted from. Below zero until it is known.</summary>
        public int StartingImps = -1;
    }

    [Serializable]
    public class HeartData : ActorData
    {
        public int Health, MaxHealth;
        public Vector2Int Cell;

        /// <summary>Being carried somewhere else, and how many steps that was to begin with.</summary>
        public bool Moving;
        public Vector2Int Destination;
        public int Steps;
    }

    /// <summary>What everybody who walks has.</summary>
    [Serializable]
    public class ActorData
    {
        public int Id;

        /// <summary>Taken off the transform when the game is saved, which is where it really lives.</summary>
        public Vector3 Position;
        public Quaternion Rotation;

        public List<Vector2Int> Path = new List<Vector2Int>();
        public int PathIndex;

        public void Store(Transform transform)
        {
            Position = transform.position;
            Rotation = transform.rotation;
        }

        public void Place(Transform transform)
        {
            transform.position = Position;
            transform.rotation = Rotation;
        }
    }

    [Serializable]
    public class ImpData : ActorData
    {
        public ImpState State;
        public int CarriedGold;
        public bool HasDigTarget, HasHaulTarget, HasFetchTarget;
        public Vector2Int DigTarget, HaulTarget, FetchTarget, Home;
        public float HaulWaitTimer, DigTimer, RepathCooldown, Hustle;
    }

    [Serializable]
    public class CreatureData : ActorData
    {
        public CreatureKind Kind;

        /// <summary>What a turncoat used to be. Means nothing for anybody else.</summary>
        public HeroKind Was;
        public CreatureState State;
        public bool HasSoul;
        public Soul Soul = new Soul();
        public float Fatigue, Hunger, Anger;
        public int MissedPaydays, Health, Level, Swings, Enemy, WanderSeed;
        public float TrainingProgress;
        public bool HasLeft, Feuding;

        /// <summary>Beaten, and in bed until it is well again. Only where <see cref="MapPlan.Gentle"/>.</summary>
        public bool Resting;
        public string LeaveReason = "";
        public JobKind Job;
        public Vector2Int Seat, Meal, Home;
        public float FeudTimer, MealTimer, RallyTimer, DecisionCooldown, SwingTimer, ChaseRepath, MendPool, Hustle;
    }

    [Serializable]
    public class CreaturesData
    {
        /// <summary>Whether the clocks below have been set going.</summary>
        public bool Running;
        public List<CreatureData> All = new List<CreatureData>();
        public float SpawnTimer, PaydayTimer;
        public int TotalWagesPaid, MissedPayments, Departed, Fallen;
        public Dice Souls = new Dice();
    }

    /// <summary>What one creature has done to one hero.</summary>
    [Serializable]
    public class Wound
    {
        public int By;
        public CreatureKind Kind;
        public int Damage;
    }

    [Serializable]
    public class HeroData : ActorData
    {
        public HeroKind Kind;
        public HeroState State;
        public int Health, MaxHealth, Damage, CarriedGold, Swings, Prayers, Enemy;
        public bool HasEscaped, IsFleeing, HasGoal, HasRecord;
        public HeroRecord Record = new HeroRecord();
        public List<Wound> Wounds = new List<Wound>();
        public Vector2Int Gate, Goal;
        public float Pace = 1000f, Prayer, SwingTimer, DecisionCooldown;

        /// <summary>How much of its usual load it can carry.</summary>
        public float Sack = 1f;

        /// <summary>No way out, so it goes for the heart instead.</summary>
        public bool Cornered;

        /// <summary>Came for the heart, whatever its trade usually comes for.</summary>
        public bool Storming;

        /// <summary>Keeps a post in a castle, and where it has been called to from there and for how long.</summary>
        public bool OnGuard, Called;
        public Vector2Int Post, Call;
        public float Watch;

        /// <summary>Until a commander can do again what only they do, how often they have, and how far the pick is through the rock.</summary>
        public float TrickTimer, DigTimer;
        public int Tricks;
    }

    [Serializable]
    public class HeroesData
    {
        public bool Running;
        public List<HeroData> All = new List<HeroData>();
        public float RaidTimer;
        /// <summary>How long they have been digging at a gate that was shut on them.</summary>
        public float Digging;
        public bool GateOpened, LordSent, LordDefeated, HasNextWave, HasWaveAfter;
        public int Repelled, Escaped, GoldStolen, GoldRecovered, WavesSent;
        public WavePlan NextWave = new WavePlan();
        public WavePlan WaveAfter = new WavePlan();
        public ChronicleData Chronicle = new ChronicleData();
    }

    [Serializable]
    public class ChronicleData
    {
        public Dice Dice = new Dice();
        public List<HeroRecord> Waiting = new List<HeroRecord>();
        public int Spread, Rumours;
    }
}
