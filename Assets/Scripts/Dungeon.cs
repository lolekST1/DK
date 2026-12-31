using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// All the rules of one run, wired together over one <see cref="GameState"/>. The same way
    /// whether the state is new or comes out of a save, and the same way in the game and in the
    /// checks that run without Unity. Nothing here is seen or heard.
    /// </summary>
    public class Dungeon
    {
        public readonly GameState State;
        public readonly GridManager Grid;
        public readonly Exploration Fog;
        public readonly RoomManager Rooms;
        public readonly LooseGold Spillage;
        public readonly ResourceManager Economy;
        public readonly Battlefield Battlefield;
        public readonly DungeonHeart Heart;
        public readonly Research Research;
        public readonly Workshop Workshop;
        public readonly Larder Larder;
        public readonly Prison Prison;
        public readonly Defences Defences;
        public readonly CreatureManager Creatures;
        public readonly HeroManager Heroes;
        public readonly Discoveries Discoveries;
        public readonly Incidents Incidents;
        public readonly GameDirector Director;
        public readonly EvilHand Hand;
        public readonly Spellbook Spells;
        public readonly Possession Possession;
        public readonly Outings Outings;
        public readonly Ornaments Ornaments;

        /// <summary>The other keeper, or null on a map without one.</summary>
        public readonly Rival Rival;

        /// <summary>The heroes' castle, or null on a map without one.</summary>
        public readonly Fortress Fortress;

        /// <summary>What will be told about all this.</summary>
        public readonly Annals Annals;

        readonly Transform _root;
        readonly List<ImpAI> _imps = new List<ImpAI>();
        readonly List<Vector2Int> _homes;

        public MapPlan Plan => State.Map;
        public IReadOnlyList<ImpAI> Imps => _imps;

        /// <summary>Raised for imps called up later, and not for the crew it starts with.</summary>
        public event Action<ImpAI> ImpSummoned;

        public Dungeon(GameState state, Transform root)
        {
            State = state;
            _root = root;
            var plan = state.Map;
            bool fresh = state.Grid.Tiles.Length == 0;

            // Terrain, then the rooms sitting on it, then the economy that reads those rooms.
            Grid = Make<GridManager>("Grid");
            if (fresh) Grid.Configure(plan.Width, plan.Depth, plan.Seed, plan.GoldChance, plan.StartingChamber, state.Grid);
            else Grid.Resume(state.Grid);
            Rooms = Make<RoomManager>("Rooms");
            Rooms.Configure(Grid, state.Rooms);
            Spillage = Make<LooseGold>("LooseGold");
            Spillage.Configure(Grid, state.Loose);
            if (fresh) MapMaker.LayOut(plan, Grid, Rooms, state.Finds, state.Rival, state.Fortress);

            Fog = new Exploration(Grid, state.Fog, plan.Dark ? 1 : Exploration.Sight);
            var refuge = state.Finds.Find(f => f.Kind == FindKind.Refuge);
            if (refuge != null) Fog.Reveal(refuge.Cell, refuge.Radius);
            Economy = Make<ResourceManager>("ResourceManager");
            Economy.Configure(Rooms, Spillage, state.Economy);
            Battlefield = Make<Battlefield>("Battlefield");
            Heart = Make<DungeonHeart>("DungeonHeart");
            Heart.transform.position = Grid.CellToWorld(Rooms.HeartCell);
            Heart.Unbreakable = plan.Gentle;
            Heart.Configure(Battlefield, Rooms.HeartCell, plan.HeartHealth, state.Heart);
            if (refuge != null) Heart.AllowMoving(Grid, refuge.Cell);

            if (fresh) foreach (var topic in plan.Known) state.Research.Known[(int)topic] = true;
            Research = new Research(state.Research, plan.Banned, plan.BookFactor);
            Rooms.Vetoes.Add((_, room) => plan.Banned.Contains(room) ? Lang.T("not on this map", "na tej mapie niedostępne") : null);
            Rooms.Vetoes.Add(Research.Veto);
            Workshop = new Workshop(Rooms, state.Workshop);
            Prison = new Prison(Rooms, state.Prison);
            Larder = Make<Larder>("Larder");
            Larder.Configure(Rooms, state.Larder);
            Defences = Make<Defences>("Defences");
            Defences.TrapFactor = plan.TrapFactor;
            Defences.Configure(Grid, Rooms, Economy, Battlefield, Workshop, Research, state.Defences);

            Creatures = Make<CreatureManager>("CreatureManager");
            Creatures.Plan = plan;
            Creatures.SpawnInterval = plan.SpawnInterval;
            Creatures.PaydayInterval = plan.PaydayInterval;
            Creatures.MaxCreatures = plan.MaxCreatures;
            if (fresh) state.Creatures.Souls = new Dice(plan.Seed);
            Creatures.Configure(Grid, Rooms, Economy, Battlefield, new JobBoard(Rooms, Economy, Research, Workshop, Prison), Larder,
                                Defences, state.Creatures);

            Heroes = Make<HeroManager>("HeroManager");
            Heroes.FirstRaidDelay = plan.FirstRaidDelay;
            Heroes.RaidInterval = plan.RaidInterval;
            Heroes.DigInAfter = plan.DigInAfter;
            Heroes.MaxHeroes = plan.MaxHeroes;
            Heroes.WavesBeforeLord = plan.Endless ? int.MaxValue : plan.RaidsBeforeLord;
            Heroes.Strength = plan.HeroStrength;
            Heroes.Boss = plan.Boss;
            Heroes.Storms = plan.Storms;
            Heroes.Council = plan.Council;
            Heroes.Endless = plan.Endless;
            Heroes.WarBehind = plan.WarBehind;
            Heroes.Purse = plan.Purse;
            Heroes.GuardStrength = plan.GuardStrength;
            Heroes.Prison = Prison;
            Heroes.Around = new Surroundings(state.Outings);
            Heroes.HeartExposed = () => Heart.IsMoving;
            Heart.SetOut += () => Heroes.Alarm(SecondsToAlarm);
            Heroes.Configure(Grid, Rooms, Economy, Spillage, Battlefield, Heart, Defences, plan.Seed, state.Heroes);
            Prison.Connect(Creatures, Heroes, Spillage);
            Creatures.HeroesSlain = () => Heroes.Repelled;
            Discoveries = new Discoveries(Grid, Rooms, Spillage, Fog, Creatures, Heroes, state.Finds);
            if (plan.Loud)
                Discoveries.Opened += find =>
                {
                    if (find.Radius > 0) Heroes.Alarm(SecondsToAnswer);
                };

            Director = Make<GameDirector>("GameDirector");
            Director.Configure(Heart, Heroes, state, Progress);

            _homes = PickHomeCells(Spellbook.MaxImps);
            foreach (var saved in state.Imps) AddImp(default, saved);
            if (fresh)
            {
                for (int i = 0; i < plan.Imps; i++) state.Imps.Add(AddImp(_homes[i % _homes.Count]).Store());
                for (int i = 0; i < plan.Company.Count; i++)
                    Creatures.Welcome(plan.Company[i].Kind, _homes[i % _homes.Count], plan.Company[i]);

                int over = plan.ExtraGold - Rooms.DepositAnywhere(plan.ExtraGold);
                if (over > 0) Spillage.Drop(_homes[0], over);
            }

            Hand = new EvilHand(Grid, state.Held);
            Spells = Make<Spellbook>("Spellbook");
            Spells.Configure(Grid, Economy, Heroes, Creatures, Fog, () => _imps.Count, SummonImp, Research, state.Spells);
            Spells.FreeRally = plan.Castle;
            Possession = Make<Possession>("Possession");
            Possession.Configure(Economy);
            Incidents = Make<Incidents>("Incidents");
            if (plan.Incidents)
                Incidents.Configure(Grid, Rooms, Spillage, Economy, Creatures, Heroes, Research, Workshop, Defences, IsOccupied, plan.Seed, state.Incident);
            Ornaments = new Ornaments(Grid, Rooms, Defences, state.Ornaments);
            Outings = Make<Outings>("Outings");
            Outings.Configure(plan, Rooms, Spillage, Creatures, Heroes, Research, Workshop, Larder, Ornaments, state.Outings);
            if (plan.Rival) Rival = new Rival(this, fresh);
            if (plan.Castle) Fortress = new Fortress(this, fresh);
            Annals = new Annals(this);
            if (fresh) return;

            // Everybody is back, so they can be told about each other.
            Battlefield.Resume(state.Combatants);
            Creatures.Resume();
            Heroes.Resume();
            Rival?.Creatures.Resume();
            Hand.Resume(id => _imps.Find(imp => imp.Id == id) as IGrabbable ?? Rooms.Worker(id) as IGrabbable);
        }

        /// <summary>From the moment the heart sets out until the first of them is there.</summary>
        const float SecondsToAlarm = 10f;

        /// <summary>The same for the noise of a chamber being broken into.</summary>
        const float SecondsToAnswer = 30f;

        /// <summary>What the map counts, for <see cref="GameDirector"/>.</summary>
        int Progress()
        {
            switch (Plan.Goal)
            {
                case Goal.HoardGold: return Economy.Gold;
                case Goal.Garrison: return Creatures.CreatureCount;
                case Goal.SlayHeroes: return Heroes.Repelled;
                case Goal.Unearth: return Discoveries.ChambersOpened;
                case Goal.HoldOut: return Mathf.FloorToInt(State.Elapsed);
                case Goal.MoveHeart: return Heart.WayDone;
                case Goal.Scholar: return Research.KnownCount;
                case Goal.Champions:
                    int count = 0;
                    foreach (var creature in Creatures.Creatures) if (creature.Level >= MapPlan.ChampionLevel) count++;
                    return count;
                case Goal.Conquer: return Mathf.FloorToInt(100f * Rival.Heart.Damage);
                case Goal.Silence: return Mathf.FloorToInt(100f * Fortress.Bell.Damage);
                default: return 0;
            }
        }

        /// <summary>
        /// The state, fit to be written down. Almost all of it always is; where everybody stands
        /// is Unity's to know, and is fetched here.
        /// </summary>
        public GameState Store()
        {
            foreach (var imp in _imps) imp.Store();
            foreach (var creature in Creatures.Creatures) creature.Store();
            foreach (var hero in Heroes.Heroes) hero.Store();
            Rival?.Store();
            Battlefield.Store(State.Combatants);
            Heart.Store();
            return State;
        }

        /// <summary>Everything that wants its Update called, in the order it was made.</summary>
        public readonly List<MonoBehaviour> Managers = new List<MonoBehaviour>();

        internal T Make<T>(string name) where T : MonoBehaviour
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var made = go.AddComponent<T>();
            if (!(made is ImpAI || made is RivalDigger)) Managers.Add(made);
            return made;
        }

        // ---------------------------------------------------------------- the crew

        ImpAI AddImp(Vector2Int home, ImpData saved = null)
        {
            var imp = Make<ImpAI>("Imp_" + _imps.Count);
            imp.Heart = Heart;
            imp.Configure(Grid, Economy, Rooms, Spillage, home, saved);
            _imps.Add(imp);
            return imp;
        }

        void SummonImp(Vector2Int cell)
        {
            var imp = AddImp(_homes[_imps.Count % _homes.Count]);
            imp.transform.position = Grid.CellToWorld(cell);
            State.Imps.Add(imp.Store());
            ImpSummoned?.Invoke(imp);
        }

        /// <summary>
        /// Tiles of the opening chamber nearest the base, so idle imps stand side by side
        /// instead of piling onto one spot. Only that chamber, or a loaded game would pick others.
        /// </summary>
        List<Vector2Int> PickHomeCells(int count)
        {
            var candidates = new List<Vector2Int>();
            var middle = Grid.BaseCell;
            int reach = Plan.StartingChamber;

            for (int x = middle.x - reach; x <= middle.x + reach; x++)
            for (int z = middle.y - reach; z <= middle.y + reach; z++)
                // The middle of the heart stays clear so imps do not stand inside it.
                if (Grid.InBounds(x, z) && (x != middle.x || z != middle.y)) candidates.Add(new Vector2Int(x, z));

            // Outside the heart room first: it has a pedestal in it.
            int Rank(Vector2Int c) => Mathf.Abs(c.x - middle.x) + Mathf.Abs(c.y - middle.y)
                                    + (Rooms.GetRoom(c) == RoomType.DungeonHeart ? 10 : 0);
            candidates.Sort((a, b) => Rank(a).CompareTo(Rank(b)));

            // Every other one, which spreads them round the room rather than along one wall.
            var homes = new List<Vector2Int>(count);
            for (int i = 0; i < count; i++) homes.Add(candidates[i * 2 % candidates.Count]);
            return homes;
        }

        bool IsOccupied(Vector2Int cell)
        {
            foreach (var imp in _imps) if (imp.CurrentCell == cell) return true;
            foreach (var creature in Creatures.Creatures) if (creature.CurrentCell == cell) return true;
            foreach (var hero in Heroes.Heroes) if (hero.CurrentCell == cell) return true;
            return Rival != null && Rival.IsOccupied(cell);
        }
    }
}
