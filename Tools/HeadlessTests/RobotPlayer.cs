// Plays whole runs by itself, a few different ways, to see what the numbers add up to. It cheats
// where a person would explore — it knows where everything is — and is worse than a person at
// everything else, so what it shows is which ways of playing hold up and not how hard the game is.
using System;
using System.Collections.Generic;
using System.Reflection;
using DK;
using UnityEngine;

public class RobotPlayer
{
    /// <summary>A way of playing: what gets built in which order, and when the war starts.</summary>
    public class Plan
    {
        public string Name;
        public (RoomType room, int tiles)[] Rooms = new (RoomType, int)[0];
        public Topic[] Topics = new Topic[0];

        /// <summary>Digs through to the gate at this minute.</summary>
        public float OpensGate = 7f;

        /// <summary>Goes for the gems at this minute.</summary>
        public float MinesGems = 9f;

        public bool Fortifies;
        public bool Casts;

        /// <summary>Two dormitories and not one, for those who cannot stand each other.</summary>
        public bool Separates;
    }

    const float Step = 1f / 20f;
    const int Size = 32;

    // Kept in step with the middle difficulty in RunSettings by hand: that file needs Unity.
    public static float RaidInterval = 120f, FirstRaidDelay = 60f, Strength = 1f, GoldChance = 0.10f;
    public static int Waves = 10;

    /// <summary>The top difficulty.</summary>
    public static void Merciless() => (RaidInterval, FirstRaidDelay, Strength, GoldChance) = (100f, 45f, 1.25f, 0.085f);

    readonly Plan _plan;
    readonly System.Random _random;
    readonly List<(MonoBehaviour who, Action tick)> _managers = new List<(MonoBehaviour, Action)>();
    readonly List<Action> _imps = new List<Action>();
    readonly Dictionary<MonoBehaviour, Action> _actors = new Dictionary<MonoBehaviour, Action>();
    readonly List<Vector2Int> _corridor = new List<Vector2Int>();

    readonly GridManager _grid;
    readonly RoomManager _rooms;
    readonly LooseGold _loose;
    readonly ResourceManager _economy;
    readonly Battlefield _field;
    readonly Research _research = new Research();
    readonly Workshop _workshop;
    readonly Defences _defences;
    readonly Spellbook _spells;
    readonly GameDirector _director;
    readonly Vector2Int _portal, _gate, _gems;

    public readonly CreatureManager Creatures;
    public readonly HeroManager Heroes;
    public readonly DungeonHeart Heart;

    readonly SortedDictionary<string, int> _reasons = new SortedDictionary<string, int>();
    int _order;
    bool _portalMarked, _gateMarked, _gemsMarked;
    int _ring = 3;

    public float Minutes { get; private set; }
    public Outcome Result => _director.Result;

    public RobotPlayer(Plan plan, int seed)
    {
        _plan = plan;
        _random = new System.Random(seed);
        bool east = _random.Next(2) == 0, north = _random.Next(2) == 0;

        Vector2Int Corner(bool e, bool n) =>
            new Vector2Int(Size * (e ? 3 : 1) / 4 + _random.Next(-2, 3), Size * (n ? 3 : 1) / 4 + _random.Next(-2, 3));

        _grid = Make<GridManager>();
        _grid.Configure(Size, Size, seed, GoldChance, 2);
        _rooms = Make<RoomManager>();
        _rooms.Configure(_grid);
        _rooms.Vetoes.Add(_research.Veto);
        _loose = Make<LooseGold>();
        _loose.Configure(_grid);
        _portal = Corner(east, north);
        _grid.CarveChamber(_portal, 1);
        _rooms.BuildPortal(_portal, 1);
        _gate = Corner(!east, !north);
        _grid.CarveChamber(_gate, 1);
        _rooms.BuildHeroGate(_gate, 1);
        _gems = new Vector2Int(east ? 3 : Size - 4, north ? Size - 4 : 3);
        _grid.PlaceGems(_gems);
        _grid.PlaceGems(new Vector2Int(_gems.x + 1, _gems.y));
        _grid.PlaceGems(new Vector2Int(_gems.x, _gems.y + 1));

        _economy = Make<ResourceManager>();
        _economy.Configure(_rooms, _loose);
        _field = Make<Battlefield>();
        Heart = Make<DungeonHeart>();
        Heart.transform.position = _grid.CellToWorld(_rooms.HeartCell);
        Heart.Configure(_field, _rooms.HeartCell, DungeonHeart.DefaultHealth);

        _workshop = new Workshop(_rooms);
        var larder = Make<Larder>();
        larder.Configure(_rooms);
        _defences = Make<Defences>();
        _defences.Configure(_grid, _rooms, _economy, _field, _workshop, _research);

        Creatures = Make<CreatureManager>();
        Creatures.MaxCreatures = 12;
        Creatures.Configure(_grid, _rooms, _economy, _field, new JobBoard(_rooms, _economy, _research, _workshop), larder,
                            _defences, new CreaturesData { Souls = new Dice(seed) });
        Heroes = Make<HeroManager>();
        Heroes.RaidInterval = RaidInterval;
        Heroes.FirstRaidDelay = FirstRaidDelay;
        Heroes.WavesBeforeLord = Waves;
        Heroes.Strength = Strength;
        Heroes.Configure(_grid, _rooms, _economy, _loose, _field, Heart, _defences, seed);
        Creatures.CreatureLeft += (_, why) =>
        {
            _reasons.TryGetValue(why, out int n);
            _reasons[why] = n + 1;
        };
        Creatures.HeroesSlain = () => Heroes.Repelled;
        _director = Make<GameDirector>();
        _director.Configure(Heart, Heroes);

        for (int i = 0; i < 6; i++) AddImp(_grid.BaseCell);
        _spells = Make<Spellbook>();
        _spells.Configure(_grid, _economy, Heroes, Creatures, null, () => _imps.Count, AddImp, _research);
    }

    T Make<T>() where T : MonoBehaviour
    {
        var made = new GameObject(typeof(T).Name).AddComponent<T>();
        var tick = TickOf(made);
        if (tick != null) _managers.Add((made, tick));
        return made;
    }

    static Action TickOf(MonoBehaviour who)
    {
        var update = who.GetType().GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
        return update == null ? null : (Action)Delegate.CreateDelegate(typeof(Action), who, update);
    }

    void AddImp(Vector2Int at)
    {
        var imp = new GameObject("Imp").AddComponent<ImpAI>();
        imp.MoveSpeed = 3f;
        imp.DigDuration = 1.2f;
        imp.Configure(_grid, _economy, _rooms, _loose, _grid.BaseCell);
        imp.transform.position = _grid.CellToWorld(at);
        _imps.Add(TickOf(imp));
    }

    // ---------------------------------------------------------------- the run

    public void Play(float limitMinutes = 60f, Action<RobotPlayer> everyMinute = null)
    {
        float before = Time.deltaTime;
        Time.deltaTime = Step;
        int think = 0;

        for (float t = 0f; t < limitMinutes * 60f && !_director.Finished; t += Step)
        {
            Minutes = t / 60f;
            if (think++ % 20 == 0) Think();
            if (everyMinute != null && think % (20 * 60) == 0) everyMinute(this);

            foreach (var imp in _imps.ToArray()) imp();
            for (int i = Creatures.Creatures.Count - 1; i >= 0; i--) Tick(Creatures.Creatures[i]);
            for (int i = Heroes.Heroes.Count - 1; i >= 0; i--) Tick(Heroes.Heroes[i]);
            foreach (var manager in _managers) manager.tick();
        }

        Time.deltaTime = before;
        GameClock.Stopped = false;
    }

    void Tick(MonoBehaviour actor)
    {
        if (!_actors.TryGetValue(actor, out var tick)) _actors[actor] = tick = TickOf(actor);
        tick();
    }

    // ---------------------------------------------------------------- deciding, once a second

    void Think()
    {
        Dig();
        Build();

        foreach (var topic in _plan.Topics)
            if (!_research.Knows(topic))
            {
                _research.Choose(topic);
                break;
            }

        if (_plan.Fortifies) Fortify();
        if (_plan.Casts) Cast();
    }

    void Dig()
    {
        if (!_portalMarked && Minutes > 0.5f)
        {
            _portalMarked = true;
            Corridor(_portal, null);
        }

        if (!_gateMarked && Minutes > _plan.OpensGate)
        {
            _gateMarked = true;
            Corridor(_gate, _corridor);
        }

        if (!_gemsMarked && Minutes > _plan.MinesGems)
        {
            _gemsMarked = true;
            Corridor(_gems, null);
            _grid.MarkForDigging(_gems.x + 1, _gems.y);
            _grid.MarkForDigging(_gems.x, _gems.y + 1);
            _grid.MarkForDigging(_gems.x - 1, _gems.y + 1);
            _grid.MarkForDigging(_gems.x + 1, _gems.y + 1);
        }

        if (_grid.QueuedCount > (_gemsMarked ? 6 : 4)) return;

        // Room round the heart first, then whatever gold is nearest.
        for (int x = -_ring; x <= _ring; x++)
        for (int z = -_ring; z <= _ring; z++)
            _grid.MarkForDigging(_grid.BaseCell.x + x, _grid.BaseCell.y + z);

        if (_ring < 4 + (int)(Minutes / 5f) && _ring < 7) _ring++;

        int best = int.MaxValue;
        var seam = default(Vector2Int);
        for (int x = 0; x < Size; x++)
        for (int z = 0; z < Size; z++)
        {
            if (_grid.GetTileState(x, z) != TileState.GoldSeam || _grid.IsMarkedForDigging(x, z)) continue;

            // Not the ones that would let the heroes in early.
            int toGate = Math.Abs(x - _gate.x) + Math.Abs(z - _gate.y);
            if (!_gateMarked && toGate < 6) continue;

            int distance = Math.Abs(x - _grid.BaseCell.x) + Math.Abs(z - _grid.BaseCell.y);
            if (distance >= best) continue;
            best = distance;
            seam = new Vector2Int(x, z);
        }

        if (best != int.MaxValue) Corridor(seam, null);
    }

    void Corridor(Vector2Int to, List<Vector2Int> route)
    {
        var at = _grid.BaseCell;
        while (at != to)
        {
            if (at.x != to.x) at = new Vector2Int(at.x + Math.Sign(to.x - at.x), at.y);
            else at = new Vector2Int(at.x, at.y + Math.Sign(to.y - at.y));
            _grid.MarkForDigging(at.x, at.y);
            route?.Add(at);
        }
    }

    void Build()
    {
        if (_order >= _plan.Rooms.Length) return;

        var (room, tiles) = _plan.Rooms[_order];
        if (tiles <= _rooms.CountOf(room))
        {
            _order++;
            return;
        }

        // Next payday comes out of the same vault.
        int wages = Creatures.WageBill;
        if (_economy.Gold < RoomCatalog.Get(room).CostPerTile + Mathf.Min(wages, _economy.Capacity / 2)) return;

        for (int ring = 2; ring <= _ring; ring++)
        for (int x = -ring; x <= ring; x++)
        for (int z = -ring; z <= ring; z++)
        {
            if (Math.Max(Math.Abs(x), Math.Abs(z)) != ring) continue;
            if (_plan.Separates && room == RoomType.Lair && (_rooms.CountOf(room) % 2 == 0 ? x > -2 : x < 2)) continue;
            if (_rooms.Build(_grid.BaseCell.x + x, _grid.BaseCell.y + z, room)) return;
        }

        // Nowhere to put it, or the library has not got there yet: something else meanwhile.
        if (_plan.Rooms.Length > _order + 1 && _random.Next(20) == 0)
            (_plan.Rooms[_order], _plan.Rooms[_order + 1]) = (_plan.Rooms[_order + 1], _plan.Rooms[_order]);
    }

    void Fortify()
    {
        if (!_gateMarked || Heroes.HeroCount > 0) return;

        // From the gate end, so that whoever gets through has the whole corridor still to go.
        int place = 0;
        for (int i = _corridor.Count - 3; i > 6; i--)
        {
            place++;
            if (place % 2 == 1) continue;

            var kind = place % 6 == 0 ? (_research.Knows(Topic.IronDoor) ? DefenceKind.IronDoor : DefenceKind.WoodDoor)
                     : place % 4 == 0 && _research.Knows(Topic.FireTrap) ? DefenceKind.FireTrap : DefenceKind.SpikeTrap;
            if (_defences.At(_corridor[i]) != null) continue;
            _defences.Place(kind, _corridor[i]);
            if (place > 14) return;
        }
    }

    void Cast()
    {
        foreach (var hero in Heroes.Heroes)
        {
            if (!hero.IsAlive || hero.State == HeroState.Advancing && hero.CarriedGold == 0 && _economy.Gold < 150) continue;
            _spells.Cast(Spell.Lightning, hero.CurrentCell);
            break;
        }

        foreach (var creature in Creatures.Creatures)
            if (creature.State == CreatureState.Fighting && creature.Health * 2 < creature.MaxHealth)
            {
                _spells.Cast(Spell.Heal, creature.CurrentCell);
                break;
            }
    }

    public string Describe()
    {
        int levels = 0;
        var kinds = new Dictionary<string, int>();
        foreach (var creature in Creatures.Creatures)
        {
            levels += creature.Level;
            string name = CreatureCatalog.NameOf(creature.Kind);
            kinds.TryGetValue(name, out int n);
            kinds[name] = n + 1;
        }

        var parts = new List<string>();
        foreach (var kind in kinds) parts.Add(kind.Value + " " + kind.Key);
        parts.Add("lost to");
        foreach (var reason in _reasons) parts.Add(reason.Value + " " + reason.Key);
        return $"{_plan.Name,-9} {Result,-7} {Minutes,4:0}min wave {Heroes.WavesSent,2} heart {Heart.Health,3} gold {_economy.Gold,4}/{_economy.Capacity,-4} " +
               $"floor {_loose.Total,4} mined {_economy.TotalBanked,5} slain {Heroes.Repelled,2} away {Heroes.Escaped,2} stolen {Heroes.GoldStolen,4} " +
               $"dead {Creatures.Fallen,2} left {Creatures.Departed,2} unpaid {Creatures.MissedPayments,2} topics {_research.KnownCount} lv {levels,2} | {string.Join(", ", parts)}";
    }

    // ---------------------------------------------------------------- the ways

    public static List<Plan> Plans() => new List<Plan>
    {
        new Plan { Name = "passive", Rooms = new[] { (RoomType.Treasury, 6) } },
        new Plan
        {
            Name = "horde",
            Rooms = new[]
            {
                (RoomType.Treasury, 2), (RoomType.Lair, 3), (RoomType.Hatchery, 2), (RoomType.Lair, 6), (RoomType.Treasury, 5),
                (RoomType.Hatchery, 4), (RoomType.Lair, 12), (RoomType.Treasury, 9),
            },
        },
        new Plan
        {
            Name = "barracks",
            Rooms = new[]
            {
                (RoomType.Treasury, 2), (RoomType.Lair, 2), (RoomType.Library, 1), (RoomType.Hatchery, 2), (RoomType.Lair, 4),
                (RoomType.TrainingRoom, 2), (RoomType.Treasury, 4), (RoomType.Lair, 8), (RoomType.TrainingRoom, 4),
                (RoomType.Hatchery, 3), (RoomType.Treasury, 8), (RoomType.Lair, 10),
            },
            Topics = new[] { Topic.TrainingRoom, Topic.Heal },
            Casts = true,
            Separates = true,
        },
        new Plan
        {
            Name = "turtle",
            Rooms = new[]
            {
                (RoomType.Treasury, 2), (RoomType.Lair, 2), (RoomType.Library, 1), (RoomType.Hatchery, 1), (RoomType.Lair, 4),
                (RoomType.Workshop, 2), (RoomType.Treasury, 4), (RoomType.Library, 2), (RoomType.Lair, 7), (RoomType.Workshop, 4),
                (RoomType.Hatchery, 3), (RoomType.Treasury, 8),
            },
            Topics = new[] { Topic.Workshop, Topic.FireTrap, Topic.IronDoor, Topic.Lightning },
            Fortifies = true,
            Casts = true,
        },
        new Plan
        {
            Name = "sorcerer",
            Rooms = new[]
            {
                (RoomType.Treasury, 2), (RoomType.Lair, 2), (RoomType.Library, 2), (RoomType.Hatchery, 1), (RoomType.Lair, 5),
                (RoomType.Treasury, 8), (RoomType.Library, 3), (RoomType.Hatchery, 2), (RoomType.Lair, 7), (RoomType.Treasury, 12),
            },
            Topics = new[] { Topic.Lightning, Topic.Heal },
            Casts = true,
        },
        new Plan
        {
            Name = "balanced",
            Rooms = new[]
            {
                (RoomType.Treasury, 2), (RoomType.Lair, 2), (RoomType.Library, 1), (RoomType.Hatchery, 2), (RoomType.Lair, 4),
                (RoomType.TrainingRoom, 2), (RoomType.Treasury, 4), (RoomType.Lair, 6), (RoomType.Workshop, 2), (RoomType.Lair, 9),
                (RoomType.GuardPost, 2), (RoomType.Hatchery, 4), (RoomType.Treasury, 8), (RoomType.Lair, 12),
            },
            Topics = new[] { Topic.TrainingRoom, Topic.Lightning, Topic.Workshop, Topic.Heal },
            Fortifies = true,
            Separates = true,
            Casts = true,
        },
    };
}

public static partial class TestHarness
{
    /// <summary>
    /// One run each for the ways of playing that have to come out a certain way. Doing nothing
    /// must lose, and so must bodies without any thought behind them; more than one of the
    /// others has to win, or there is only one way to play.
    /// </summary>
    static void BalanceChecks()
    {
        Outcome Run(string name, int seed = 101)
        {
            var robot = new RobotPlayer(RobotPlayer.Plans().Find(p => p.Name == name), seed);
            robot.Play();
            Console.WriteLine("    " + robot.Describe());
            return robot.Result;
        }

        Check(Run("passive") == Outcome.Lost, "a dungeon that only digs is overrun");

        // Three maps, because a crowd does get lucky.
        int lucky = 0;
        foreach (int seed in new[] { 101, 202, 303 })
            if (Run("horde", seed) == Outcome.Won) lucky++;
        Check(lucky <= 1, $"a crowd with nothing behind it is not enough ({lucky} of 3 held)");

        int won = 0;
        foreach (var name in new[] { "barracks", "turtle", "balanced" })
            if (Run(name) == Outcome.Won) won++;
        Check(won >= 2, $"there is more than one way to win ({won} of 3 tried)");
    }

    /// <summary>The whole table: pwsh -File Tools/HeadlessTests/run.ps1 -Robots 5</summary>
    public static int Robots(int seeds, string only, bool verbose)
    {
        foreach (var name in RobotPlayer.Plans().ConvertAll(p => p.Name))
        {
            if (only != "" && only != name) continue;
            int won = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                var robot = new RobotPlayer(RobotPlayer.Plans().Find(p => p.Name == name), seed * 101);
                robot.Play(60f, verbose ? r => Console.WriteLine(r.Describe()) : (Action<RobotPlayer>)null);
                if (robot.Result == Outcome.Won) won++;
                Console.WriteLine(robot.Describe());
            }

            Console.WriteLine($"  -> {name}: {won} of {seeds}");
        }

        return 0;
    }
}
