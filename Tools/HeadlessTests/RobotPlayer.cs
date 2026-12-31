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

        /// <summary>Takes gold for captives as soon as there is no place for them in the garrison.</summary>
        public bool Jails;

        /// <summary>Sends parties up when there is time for it and enough of them stay.</summary>
        public bool Raids;

        /// <summary>Goes there and nowhere else, to see what one place is worth. Only played when asked for by name.</summary>
        public Errand? Only;

        /// <summary>Sends the best there are, wherever and whenever the gate lets them.</summary>
        public bool Reckless;

        /// <summary>How it means to get into a castle, where there is one.</summary>
        public Way? Into;

        public Plan As(string name) => new Plan
        {
            Name = name, Rooms = ((RoomType, int)[])Rooms.Clone(), Topics = Topics, OpensGate = OpensGate, MinesGems = MinesGems,
            Fortifies = Fortifies, Casts = Casts, Separates = Separates, Jails = Jails,
        };
    }

    public enum Way
    {
        /// <summary>By the gate, with a garrison got ready for it, and the yard first.</summary>
        Gate,

        /// <summary>Through the weak spot at the side, one tile at a time.</summary>
        Tunnel,

        /// <summary>Over the flooded hall.</summary>
        Water,

        /// <summary>By the gate, with whoever there is, as soon as there is anybody.</summary>
        Rush,
    }

    const float Step = 1f / 20f;
    static Difficulty _difficulty = Difficulty.Keeper;

    /// <summary>The top difficulty.</summary>
    public static void Merciless() => _difficulty = Difficulty.Overlord;

    static bool _endless;
    static Burden[] _burdens = new Burden[0];

    public static void Handicap(bool endless, string burdens)
    {
        _endless = endless;
        if (burdens != "") _burdens = Array.ConvertAll(burdens.Split(','), Enum.Parse<Burden>);
    }

    readonly Plan _plan;
    readonly System.Random _random;
    readonly Dictionary<MonoBehaviour, Action> _actors = new Dictionary<MonoBehaviour, Action>();
    readonly List<Vector2Int> _corridor = new List<Vector2Int>();
    readonly Dungeon _dungeon;
    readonly Vector2Int _portal, _gate, _gems;

    GridManager _grid => _dungeon.Grid;
    RoomManager _rooms => _dungeon.Rooms;
    ResourceManager _economy => _dungeon.Economy;
    LooseGold _loose => _dungeon.Spillage;
    Research _research => _dungeon.Research;
    Workshop _workshop => _dungeon.Workshop;
    Defences _defences => _dungeon.Defences;
    Spellbook _spells => _dungeon.Spells;
    GameDirector _director => _dungeon.Director;

    public ResourceManager Economy => _dungeon.Economy;
    public Dungeon Dungeon => _dungeon;
    public CreatureManager Creatures => _dungeon.Creatures;
    public HeroManager Heroes => _dungeon.Heroes;
    public DungeonHeart Heart => _dungeon.Heart;

    readonly SortedDictionary<string, int> _reasons = new SortedDictionary<string, int>();
    int _order;
    bool _portalMarked, _gateMarked, _gemsMarked;
    int _ring = 3;

    public float Minutes { get; private set; }

    /// <summary>Set to have the run written down as a player's would be. A robot does something every second.</summary>
    public PlayLog Log;
    public Outcome Result => _director.Result;

    public RobotPlayer(Plan plan, int seed, MapKind map = MapKind.Hollow)
        : this(plan, new GameState(MapCatalog.Make(map, _difficulty, seed, _endless, _burdens))) { }

    public RobotPlayer(Plan plan, GameState state)
    {
        _plan = plan;
        _random = new System.Random(state.Map.Seed);
        _dungeon = new Dungeon(state, null);
        _portal = _rooms.PortalCell;
        _gate = _rooms.HeroGateCell;
        for (int x = 0; x < _grid.Width - 1; x++)
        for (int z = 0; z < _grid.Depth - 1; z++)
            if (IsGem(x, z) && IsGem(x + 1, z) && IsGem(x, z + 1)) _gems = new Vector2Int(x, z);
        _portalMarked = !_rooms.HasPortal;
        _gemsMarked = _gems == default;
        _gateMarked = state.Map.Rival || state.Map.Castle;

        _dungeon.Outings.Returned += report =>
        {
            _lost += report.Lost.Count;
            if (report.Taken != null) Taken++;
            if (report.Rescued != null) _rescued++;
        };
        Creatures.CreatureLeft += (_, why) =>
        {
            _reasons.TryGetValue(why, out int n);
            _reasons[why] = n + 1;
        };
    }

    bool IsGem(int x, int z) => _grid.GetTileState(x, z) == TileState.GemSeam;

    static Action TickOf(MonoBehaviour who)
    {
        var update = who.GetType().GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
        return update == null ? () => { } : (Action)Delegate.CreateDelegate(typeof(Action), who, update);
    }

    // ---------------------------------------------------------------- the run

    public void Play(float limitMinutes = 60f, Action<RobotPlayer> everyMinute = null, Func<bool> until = null)
    {
        float before = Time.deltaTime;
        Time.deltaTime = Step;
        int think = 0;

        for (float t = 0f; t < limitMinutes * 60f && !_director.Finished; t += Step)
        {
            if (until != null && until()) break;
            Minutes = t / 60f;
            if (think++ % 20 == 0) Think();
            if (everyMinute != null && think % (20 * 60) == 0) everyMinute(this);

            Advance();
            Log?.Tick(Step, true, true);
        }

        Time.deltaTime = before;
        GameClock.Stopped = false;
    }

    /// <summary>One step of the rules, with nobody playing.</summary>
    public void Advance()
    {
        for (int i = _dungeon.Imps.Count - 1; i >= 0; i--) Tick(_dungeon.Imps[i]);
        for (int i = Creatures.Creatures.Count - 1; i >= 0; i--) Tick(Creatures.Creatures[i]);
        for (int i = Heroes.Heroes.Count - 1; i >= 0; i--) Tick(Heroes.Heroes[i]);
        if (_dungeon.Rival != null)
        {
            for (int i = _dungeon.Rival.Crew.Count - 1; i >= 0; i--) Tick(_dungeon.Rival.Crew[i]);
            for (int i = _dungeon.Rival.Creatures.Creatures.Count - 1; i >= 0; i--) Tick(_dungeon.Rival.Creatures.Creatures[i]);
        }

        foreach (var manager in _dungeon.Managers) Tick(manager);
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
        Explore();
        Build();

        foreach (var topic in _plan.Topics)
            if (!_research.Knows(topic))
            {
                _research.Choose(topic);
                break;
            }

        if (_dungeon.Rival != null) Feud();
        if (_dungeon.Fortress != null) Besiege();
        if (_plan.Fortifies) Fortify();
        if (_plan.Casts) Cast();
        if (_plan.Raids || _plan.Reckless) GoUp();
        if (_plan.Jails && _rooms.FreeLairCount == 0 && _dungeon.Prison.Captives.Count > 0) _dungeon.Prison.Ransom(_dungeon.Prison.Captives[0].Cell);
    }

    /// <summary>Against another keeper: everybody home when they come, and everybody out when there are enough.</summary>
    void Feud()
    {
        if (_plan.Rooms.Length < 3) return;

        var theirs = _dungeon.Rival.Heart.Cell;
        bool alarm = false;
        foreach (var enemy in _dungeon.Rival.Creatures.Creatures)
            alarm |= Math.Abs(enemy.CurrentCell.x - _grid.BaseCell.x) + Math.Abs(enemy.CurrentCell.y - _grid.BaseCell.y) < 12 && _grid.IsConnectedToBase(enemy.CurrentCell);

        if (alarm) _spells.Cast(Spell.Rally, _grid.BaseCell + new Vector2Int(0, 2));
        // Weighs one garrison against the other before it sets out, and turns back when it has gone wrong.
        else if (Creatures.CreatureCount >= 4 && Might(Creatures) > Might(_dungeon.Rival.Creatures) * (_storming ? 0.7f : 1.3f))
        {
            _storming = true;
            if (_grid.IsConnectedToBase(theirs)) _spells.Cast(Spell.Rally, Gathered() ? theirs : _camp);
            else if (!_wayDug)
            {
                _wayDug = true;
                Corridor(theirs, null);
            }
        }
        else _storming = _gathered = false;
    }

    readonly List<Vector2Int> _approach = new List<Vector2Int>();

    /// <summary>
    /// Digs up to the castle its own way, waits outside until everybody is there, and goes in.
    /// Falls back when it has gone wrong, and comes home when they come out.
    /// </summary>
    void Besiege()
    {
        var castle = _dungeon.Fortress;
        var way = _plan.Into ?? Way.Gate;
        var data = _dungeon.State.Fortress;
        bool rush = way == Way.Rush;

        if (Heroes.HeroCount > 0 && !_storming)
        {
            _spells.Cast(Spell.Rally, _grid.BaseCell + new Vector2Int(0, 2));
            return;
        }

        float theirs = 0f;
        foreach (var hero in Heroes.Heroes) if (hero.IsGuard) theirs += hero.Health * HeroCatalog.Get(hero.Kind).Damage / 1000f;
        bool strong = rush ? Creatures.CreatureCount >= 3 : Creatures.CreatureCount >= 7 && Might(Creatures) > theirs * (_storming ? 0.25f : 0.9f);
        if (!strong)
        {
            _storming = _gathered = false;
            return;
        }

        if (!_wayDug)
        {
            _wayDug = true;
            Approach(way, data);
        }

        // The last of the water, plank by plank.
        foreach (var cell in _approach) if (_grid.GetTileState(cell.x, cell.y) == TileState.Water) _rooms.Build(cell.x, cell.y, RoomType.Bridge);
        if (!_grid.IsConnectedToBase(castle.Bell.Cell)) return;

        _storming = true;
        if (rush || AtTheWall(way)) _spells.Cast(Spell.Rally, way == Way.Gate && YardHeld(data) ? data.At(-4, 2) : castle.Bell.Cell);
        else _spells.Cast(Spell.Rally, _camp);
    }

    /// <summary>Whether anybody is still behind the gate.</summary>
    bool YardHeld(FortressData data)
    {
        foreach (var hero in Heroes.Heroes)
            if (hero.IsGuard && Math.Abs(hero.CurrentCell.x - data.At(-4, 0).x) + Math.Abs(hero.CurrentCell.y - data.At(-4, 0).y) < 6) return true;
        return false;
    }

    void Approach(Way way, FortressData data)
    {
        // Looked up on the ground: a person would have to find these.
        var into = data.At(-Fortress.Wall - 1, 0);
        for (int a = -Fortress.Wall + 1; a < Fortress.Wall; a++)
        {
            var side = data.At(a, -Fortress.Wall);
            if (way == Way.Tunnel && _grid.GetTileState(side.x, side.y) == TileState.Rock) into = side;
            var pool = data.At(a, Fortress.Wall);
            if (way != Way.Water || _grid.GetTileState(pool.x, pool.y) != TileState.Water) continue;
            into = data.At(a, Fortress.Wall + 7);
            for (int c = Fortress.Wall + 6; c >= Fortress.Wall; c--) _approach.Add(data.At(a, c));
            break;
        }

        // Well clear of the walls until the last moment, which is what makes it quiet.
        var route = Tunnel.Route(_grid, _grid.BaseCell, c => c == into, 1, 2, c => c != into && !(way == Way.Tunnel && c == data.At(0, 0)) && Loud(c, into, data));
        if (route == null) route = Tunnel.Route(_grid, _grid.BaseCell, c => c == into, 1, 2);
        foreach (var cell in route) _grid.MarkForDigging(cell.x, cell.y);
        _camp = route[Math.Max(0, route.Count - (way == Way.Water ? 3 : 7))];
    }

    /// <summary>Near the wall, and not on the straight line up to the place it is after.</summary>
    static bool Loud(Vector2Int cell, Vector2Int into, FortressData data)
    {
        int reach = Fortress.Wall + Fortress.Earshot;
        if (Math.Max(Math.Abs(cell.x - data.Centre.x), Math.Abs(cell.y - data.Centre.y)) > reach) return false;
        int ahead = (cell.x - into.x) * data.Ahead.x + (cell.y - into.y) * data.Ahead.y, across = (cell.x - into.x) * data.Across.x + (cell.y - into.y) * data.Across.y;
        return ahead != 0 && across != 0;
    }

    bool AtTheWall(Way way)
    {
        if (_gathered) return true;

        int near = 0;
        foreach (var creature in Creatures.Creatures)
            if (Math.Abs(creature.CurrentCell.x - _camp.x) + Math.Abs(creature.CurrentCell.y - _camp.y) < 6) near++;
        return _gathered = near * 3 >= Creatures.CreatureCount * 2;
    }

    string DescribeCastle()
    {
        var castle = _dungeon.Fortress;
        if (castle == null) return "";
        int guards = 0;
        foreach (var hero in Heroes.Heroes) if (hero.IsGuard) guards++;
        return $"\n    castle bell {castle.Bell.Health}/{castle.Bell.MaxHealth} guards {guards} patrols {castle.Patrols} storming {_storming} gathered {_gathered} open {_grid.IsConnectedToBase(castle.Bell.Cell)}";
    }

    Vector2Int _camp;
    bool _gathered;

    /// <summary>One at a time they would be cut down one at a time, so first everybody meets half way.</summary>
    bool Gathered()
    {
        if (_gathered) return true;

        var way = new List<Vector2Int>();
        Pathfinder.TryFindPath(_grid, _grid.BaseCell, _dungeon.Rival.Heart.Cell, way);
        _camp = way[Math.Max(0, way.Count - 14)];
        int near = 0;
        foreach (var creature in Creatures.Creatures)
            if (Math.Abs(creature.CurrentCell.x - _camp.x) + Math.Abs(creature.CurrentCell.y - _camp.y) < 6) near++;

        return _gathered = near * 3 >= Creatures.CreatureCount * 2;
    }

    bool _storming, _wayDug;

    static float Might(CreatureManager side)
    {
        float might = 0f;
        foreach (var creature in side.Creatures) might += creature.Health * creature.Damage / 1000f;
        return might;
    }

    /// <summary>Goes where a land wants it to go, one place after another and as soon as somebody is there to defend it.</summary>
    void Explore()
    {
        var plan = _dungeon.Plan;
        var refuge = _dungeon.State.Finds.Find(f => f.Kind == FindKind.Refuge);
        if (refuge != null && Minutes > 4f && _wayTo != refuge)
        {
            _wayTo = refuge;
            Corridor(refuge.Cell, null);
        }

        if (Heart.CanMove && (Creatures.CreatureCount >= 7 || Minutes > 13f) && Heroes.HeroCount == 0) Heart.Move();

        if (plan.Goal != Goal.Unearth && !plan.Prisoners && !plan.NoGems) return;
        if (Minutes < 2f || _wayTo != null && !_wayTo.Opened && _grid.QueuedCount > 0) return;
        if (Heroes.HeroCount > 0 || plan.Loud && Creatures.CreatureCount < Math.Min(8, _dungeon.Discoveries.ChambersOpened * 2 + 3) && Minutes < 30f) return;

        Find nearest = null;
        int best = int.MaxValue;
        foreach (var find in _dungeon.State.Finds)
        {
            int distance = Math.Abs(find.Cell.x - _grid.BaseCell.x) + Math.Abs(find.Cell.y - _grid.BaseCell.y);
            if (find.Opened || find.Radius == 0 && !plan.NoGems || distance >= best) continue;
            best = distance;
            nearest = find;
        }

        if (nearest == null) return;
        _wayTo = nearest;
        Corridor(nearest.Cell, null);
    }

    Find _wayTo;
    bool _portalReached;

    void Dig()
    {
        if (!_portalMarked && Minutes > 0.5f)
        {
            _portalMarked = true;
            Corridor(_portal, null);
        }

        // The roof may have come down on it since.
        _portalReached |= Dungeon.Creatures.PortalConnected;
        if (_portalReached && _rooms.HasPortal && !Dungeon.Creatures.PortalConnected && _grid.QueuedCount < 4) Corridor(_portal, null);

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
        for (int x = 0; x < _grid.Width; x++)
        for (int z = 0; z < _grid.Depth; z++)
        {
            if (_grid.GetTileState(x, z) != TileState.GoldSeam || _grid.IsMarkedForDigging(x, z)) continue;

            // Not the ones that would let the heroes in early.
            int toGate = Math.Abs(x - _gate.x) + Math.Abs(z - _gate.y);
            if (!_gateMarked && toGate < 6) continue;

            int distance = Math.Abs(x - _grid.BaseCell.x) + Math.Abs(z - _grid.BaseCell.y);
            if (distance >= best) continue;

            // Nor those by the castle: there is a time and a way for that.
            if (_dungeon.Fortress != null && _dungeon.Fortress.Within(new Vector2Int(x, z), 14)) continue;

            // Nor those on the other keeper's half.
            if (_dungeon.Rival != null && Math.Abs(x - _dungeon.Rival.Heart.Cell.x) + Math.Abs(z - _dungeon.Rival.Heart.Cell.y) < distance + 4) continue;
            best = distance;
            seam = new Vector2Int(x, z);
        }

        if (best != int.MaxValue) Corridor(seam, null);
    }

    /// <summary>Straight there where there is only rock, and round whatever will not be dug.</summary>
    void Corridor(Vector2Int to, List<Vector2Int> route)
    {
        var way = new List<Vector2Int>();
        var at = _grid.BaseCell;
        while (at != to)
        {
            if (at.x != to.x) at = new Vector2Int(at.x + Math.Sign(to.x - at.x), at.y);
            else at = new Vector2Int(at.x, at.y + Math.Sign(to.y - at.y));
            way.Add(at);
        }

        if (!way.TrueForAll(Passable)) way = Round(to);
        foreach (var cell in way) _grid.MarkForDigging(cell.x, cell.y);
        route?.AddRange(way);
    }

    bool Passable(Vector2Int c) => _grid.IsWalkable(c) || _grid.IsDiggable(c.x, c.y);

    List<Vector2Int> Round(Vector2Int to)
    {
        var from = new Dictionary<Vector2Int, Vector2Int> { [_grid.BaseCell] = _grid.BaseCell };
        var queue = new Queue<Vector2Int>(from.Keys);
        while (queue.Count > 0 && !from.ContainsKey(to))
        {
            var at = queue.Dequeue();
            foreach (var side in new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) })
                if (Passable(at + side) && from.TryAdd(at + side, at)) queue.Enqueue(at + side);
        }

        var way = new List<Vector2Int>();
        for (var at = to; from.ContainsKey(at) && at != _grid.BaseCell; at = from[at]) way.Insert(0, at);
        return way;
    }

    void Build()
    {
        if (_order >= _plan.Rooms.Length) return;

        var (room, tiles) = _plan.Rooms[_order];
        if (tiles <= _rooms.CountOf(room) || _dungeon.Plan.Banned.Contains(room))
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

        if (_dungeon.Rival != null && _economy.Gold > 200)
            foreach (var enemy in _dungeon.Rival.Creatures.Creatures)
                if (enemy.State == CreatureState.Fighting && _spells.Cast(Spell.Lightning, enemy.CurrentCell)) break;

        foreach (var creature in Creatures.Creatures)
            if (creature.State == CreatureState.Fighting && creature.Health * 2 < creature.MaxHealth)
            {
                _spells.Cast(Spell.Heal, creature.CurrentCell);
                break;
            }
    }

    /// <summary>By <see cref="Risk"/>.</summary>
    readonly int[] _trips = new int[3];
    int _lost, _rescued;

    /// <summary>Into a cell up there.</summary>
    public int Taken { get; private set; }

    void GoUp()
    {
        var outings = _dungeon.Outings;
        if (outings.WantsAnswer)
        {
            if (_plan.Reckless || Heroes.SecondsToRaid > outings.SecondsLeft + 5f) outings.GoOn();
            else outings.Recall();
        }

        if (outings.Blocker != null) return;

        var fit = new List<CreatureAI>();
        foreach (var creature in Creatures.Creatures)
            if (creature.CanSetOut && (_plan.Reckless || creature.Health * 10 >= creature.MaxHealth * 8)) fit.Add(creature);

        fit.Sort((a, b) => a.Might != b.Might ? b.Might.CompareTo(a.Might) : a.Id.CompareTo(b.Id));
        int most = Math.Min(Outings.MostInParty, _plan.Reckless ? fit.Count : Creatures.CreatureCount / 2);
        if (most == 0) return;
        if (fit.Count > most) fit.RemoveRange(most, fit.Count - most);

        // The dearest place there is that will do.
        foreach (var errand in new[] { Errand.Rescue, Errand.Watchtower, Errand.Forge, Errand.Chapel, Errand.Convoy, Errand.Farm })
        {
            if (_plan.Only.HasValue && _plan.Only != errand) continue;
            if (_plan.Only.HasValue ? OutingCatalog.RiskOf(outings.OddsOf(errand, fit)) == Risk.Madness : !_plan.Reckless && (OutingCatalog.RiskOf(outings.OddsOf(errand, fit)) != Risk.Easy ||
                                    Heroes.SecondsToRaid < OutingCatalog.Get(errand).Seconds + 20f)) continue;
            var risk = OutingCatalog.RiskOf(outings.OddsOf(errand, fit));
            if (!outings.Send(errand, fit)) continue;
            _trips[(int)risk]++;
            return;
        }
    }

    string DescribeRival()
    {
        var rival = _dungeon.Rival;
        if (rival == null) return "";
        return $"\n    rival {rival.Phase} attacks {rival.Attacks} heart {rival.Heart.Health} gold {rival.Economy.Gold}/{rival.Economy.Capacity} mined {rival.Economy.TotalBanked} " +
               $"crew {rival.Crew.Count} beasts {rival.Creatures.CreatureCount} dead {rival.Creatures.Fallen} left {rival.Creatures.Departed} unpaid {rival.Creatures.MissedPayments}";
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
               $"dead {Creatures.Fallen,2} left {Creatures.Departed,2} unpaid {Creatures.MissedPayments,2} topics {_research.KnownCount} lv {levels,2} {(_plan.Raids || _plan.Reckless ? "trips " + string.Join("/", _trips) + " lost " + _lost + " taken " + Taken + "/" + _rescued + " " : "")}jail {_dungeon.Prison.Taken}/{_dungeon.Prison.Turned}/{_dungeon.Prison.Ransomed}/{_dungeon.Prison.Freed} | {string.Join(", ", parts)}" + DescribeRival() + DescribeCastle();
    }

    // ---------------------------------------------------------------- the ways

    public static List<Plan> Plans()
    {
        var plans = Homebodies();
        var raider = plans.Find(p => p.Name == "balanced").As("raider");
        raider.Raids = true;
        var daredevil = plans.Find(p => p.Name == "balanced").As("daredevil");
        daredevil.Reckless = true;
        plans.Add(raider);
        plans.Add(daredevil);
        foreach (var errand in OutingCatalog.All)
        {
            var lover = plans.Find(p => p.Name == "balanced").As(errand.ToString());
            lover.Raids = true;
            lover.Only = errand;
            plans.Add(lover);
        }

        foreach (Way way in Enum.GetValues(typeof(Way)))
        {
            var besieger = plans.Find(p => p.Name == (way == Way.Rush ? "horde" : "barracks")).As(way.ToString().ToLowerInvariant());
            besieger.Into = way;
            plans.Add(besieger);
        }

        return plans;
    }

    static List<Plan> Homebodies() => new List<Plan>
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
            // Made for the map that wants a full vault; elsewhere it is a horde with more to lose.
            Name = "hoarder",
            Rooms = new[]
            {
                (RoomType.Treasury, 2), (RoomType.Lair, 3), (RoomType.Hatchery, 2), (RoomType.Treasury, 6), (RoomType.Lair, 6),
                (RoomType.Treasury, 14),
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
        new Plan
        {
            // Puts everything into books. For the land that is won with them.
            Name = "scholar",
            Rooms = new[]
            {
                (RoomType.Treasury, 2), (RoomType.Lair, 3), (RoomType.Library, 3), (RoomType.Hatchery, 2), (RoomType.Lair, 6),
                (RoomType.Library, 5), (RoomType.Treasury, 5), (RoomType.Lair, 9), (RoomType.TrainingRoom, 2), (RoomType.Hatchery, 3),
                (RoomType.Lair, 12), (RoomType.Treasury, 9),
            },
            Topics = new[] { Topic.Lightning, Topic.TrainingRoom, Topic.Heal },
            Casts = true,
        },
        new Plan
        {
            // Few beds and a lot of drill.
            Name = "drill",
            Rooms = new[]
            {
                (RoomType.Treasury, 2), (RoomType.Lair, 3), (RoomType.TrainingRoom, 2), (RoomType.Hatchery, 2), (RoomType.Lair, 5),
                (RoomType.TrainingRoom, 4), (RoomType.Library, 1), (RoomType.Treasury, 5), (RoomType.Hatchery, 3), (RoomType.Lair, 8),
                (RoomType.Treasury, 9),
            },
            Topics = new[] { Topic.TrainingRoom, Topic.Heal, Topic.Lightning },
            Casts = true,
        },
        new Plan
        {
            // Lives off those who came to rob it.
            Name = "jailer",
            Rooms = new[]
            {
                (RoomType.Treasury, 2), (RoomType.Lair, 3), (RoomType.Hatchery, 2), (RoomType.Lair, 6), (RoomType.Prison, 3),
                (RoomType.Library, 1), (RoomType.Treasury, 5), (RoomType.Hatchery, 3), (RoomType.Lair, 9), (RoomType.TrainingRoom, 2),
                (RoomType.Lair, 13), (RoomType.Treasury, 9),
            },
            Topics = new[] { Topic.TrainingRoom, Topic.Lightning, Topic.Heal },
            Casts = true,
            Jails = true,
        },
        new Plan
        {
            // Lights the way as well.
            Name = "sentry",
            Rooms = new[]
            {
                (RoomType.Treasury, 2), (RoomType.Lair, 3), (RoomType.Hatchery, 2), (RoomType.GuardPost, 2), (RoomType.Lair, 6),
                (RoomType.Library, 1), (RoomType.Treasury, 5), (RoomType.GuardPost, 4), (RoomType.Lair, 9), (RoomType.TrainingRoom, 2),
                (RoomType.Hatchery, 3), (RoomType.Lair, 12), (RoomType.Treasury, 9),
            },
            Topics = new[] { Topic.Lightning, Topic.Heal },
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

    /// <summary>
    /// The campaign as it stands on the way into a land: something learned at every step, and
    /// somebody brought along who has seen a few of them.
    /// </summary>
    static Campaign OnTheWayTo(LandId land, int seed, Difficulty difficulty = Difficulty.Keeper)
    {
        var campaign = new Campaign(difficulty, seed);
        for (int step = 0; step < Lands.StepOf(land); step++)
        {
            campaign.Data.Won.Add(Lands.OnStep(step)[0]);
            campaign.Data.Upgrades.Add(Campaign.AllUpgrades[(seed + step * 3) % Campaign.AllUpgrades.Length]);
            campaign.Data.HasCompanion = true;
            campaign.Data.Companion = new Follower { Kind = CreatureKind.Troll, Level = Math.Min(3, step), Soul = new Soul(new Dice(seed)) };
        }

        return campaign;
    }

    /// <summary>The same table for a land: pwsh -File Tools/HeadlessTests/run.ps1 -Robots 3 -Land PaleFen</summary>
    public static int RobotsIn(string where, int seeds, string only, bool verbose)
    {
        var land = Enum.Parse<LandId>(where);
        foreach (var plan in RobotPlayer.Plans())
        {
            if (only != "" ? only != plan.Name : plan.Only.HasValue || plan.Into.HasValue) continue;
            int won = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                var robot = new RobotPlayer(plan, OnTheWayTo(land, seed * 101).Enter(land));
                robot.Play(45f, verbose ? r => Console.WriteLine(r.Describe()) : (Action<RobotPlayer>)null);
                if (robot.Result == Outcome.Won) won++;
                Console.WriteLine($"{land} {robot.Dungeon.Director.Progress}/{robot.Dungeon.Plan.GoalAmount} " + robot.Describe());
            }

            Console.WriteLine($"  -> {land} {plan.Name}: {won} of {seeds}");
        }

        return 0;
    }

    /// <summary>The whole table: pwsh -File Tools/HeadlessTests/run.ps1 -Robots 5</summary>
    public static int Robots(int seeds, string only, bool verbose, string map)
    {
        foreach (var name in RobotPlayer.Plans().FindAll(p => only != "" || !p.Only.HasValue && !p.Into.HasValue).ConvertAll(p => p.Name))
        {
            if (only != "" && only != name) continue;
            int won = 0;
            for (int seed = 1; seed <= seeds; seed++)
            {
                var robot = new RobotPlayer(RobotPlayer.Plans().Find(p => p.Name == name), seed * 101, Enum.Parse<MapKind>(map));
                if (verbose) robot.Log = new PlayLog(robot.Dungeon);
                robot.Play(robot.Dungeon.Plan.Endless ? 150f : 60f, verbose ? r => Console.WriteLine(r.Describe()) : (Action<RobotPlayer>)null);
                if (robot.Result == Outcome.Won) won++;
                Console.WriteLine(robot.Describe() + " | fame " + Records.FameOf(robot.Dungeon.State));
                if (verbose) Console.WriteLine(robot.Log.Report("robot", 0, 0));
            }

            Console.WriteLine($"  -> {name}: {won} of {seeds}");
        }

        return 0;
    }
}
