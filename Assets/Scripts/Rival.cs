using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    public enum RivalPhase
    {
        /// <summary>Digging for gold, building and waiting for enough of a garrison.</summary>
        Settling,

        /// <summary>On the way through the rock to the player.</summary>
        Tunnelling,

        Marching,
    }

    /// <summary>
    /// The other keeper: a second dungeon on the same map, made of the same classes as the
    /// player's and paying the same prices out of its own vault. What this adds is only somebody
    /// to decide. It thinks once a second and gives the orders a player would: what to dig, what
    /// to build, what to read, and when there are enough of them to go and break a heart.
    ///
    /// It cheats at one thing, which is knowing where the player lives.
    /// </summary>
    public class Rival
    {
        public readonly RoomManager Rooms;
        public readonly ResourceManager Economy;
        public readonly CreatureManager Creatures;
        public readonly Research Research;
        public readonly DungeonHeart Heart;
        public readonly Larder Larder;

        const int MaxCrew = 8;

        /// <summary>No keeper builds this near another's heart, and no hand reaches there.</summary>
        public const int Threshold = 8;

        readonly Dungeon _game;
        readonly RivalData _data;
        readonly List<RivalDigger> _crew = new List<RivalDigger>();

        GridManager Grid => _game.Grid;

        public IReadOnlyList<RivalDigger> Crew => _crew;
        public List<Vector2Int> Orders => _data.Orders;
        public RivalPhase Phase => _data.Phase;
        public int Attacks => _data.Attacks;

        /// <summary>Raised when it starts on the tunnel, which can be heard, and again whenever its garrison sets out or turns back.</summary>
        public event Action<RivalPhase> PhaseChanged;

        /// <summary>Raised for diggers hired later, and not for the crew it starts with.</summary>
        public event Action<RivalDigger> DiggerHired;

        /// <summary>Raised when one is killed, just before it is gone.</summary>
        public event Action<RivalDigger> DiggerLost;

        /// <summary>What it is after, in order. It stops at the first thing it cannot pay for yet.</summary>
        static readonly (RoomType room, int tiles)[] Wishes =
        {
            (RoomType.Treasury, 2), (RoomType.Lair, 3), (RoomType.Hatchery, 2), (RoomType.Library, 1), (RoomType.Lair, 6),
            (RoomType.Treasury, 5), (RoomType.Lair, 9), (RoomType.Hatchery, 4), (RoomType.TrainingRoom, 2), (RoomType.Lair, 12),
            (RoomType.Treasury, 9),
        };

        public Rival(Dungeon game, bool fresh)
        {
            _game = game;
            _data = game.State.Rival;
            var plan = game.Plan;

            Rooms = game.Make<RoomManager>("Rival Rooms");
            Rooms.Configure(Grid, _data.Rooms, _data.HeartCell);
            if (fresh) Rooms.BuildPortal(_data.PortalCell, 1);
            Economy = game.Make<ResourceManager>("Rival Economy");
            Economy.Configure(Rooms, null, _data.Economy);

            if (fresh) _data.Heart.Id = Grid.NewId();
            Heart = game.Make<DungeonHeart>("Rival Heart");
            Heart.Side = Side.Rival;
            Heart.transform.position = Grid.CellToWorld(Rooms.HeartCell);
            Heart.Configure(game.Battlefield, Rooms.HeartCell, plan.HeartHealth, _data.Heart);

            Research = new Research(_data.Research, plan.Banned);
            Rooms.Vetoes.Add((_, room) => plan.Banned.Contains(room) ? "" : null);
            Rooms.Vetoes.Add(Research.Veto);
            // Neither builds on the other's floor.
            Rooms.Vetoes.Add((cell, _) => game.Rooms.GetRoom(cell) != RoomType.None || game.Defences.At(cell) != null || Near(cell, game.Rooms.HeartCell, Threshold) ? "" : null);
            string Theirs(Vector2Int cell) => Rooms.GetRoom(cell) != RoomType.None || Near(cell, Rooms.HeartCell, Threshold)
                ? T("this is the other keeper's floor", "tu rządzi rywal") : null;
            game.Rooms.Vetoes.Add((cell, _) => Theirs(cell));
            game.Defences.Veto = Theirs;
            game.Hand.Barred = cell => Near(cell, Rooms.HeartCell, Threshold + 4);

            Larder = game.Make<Larder>("Rival Larder");
            Larder.Configure(Rooms, _data.Larder);
            Creatures = game.Make<CreatureManager>("Rival Creatures");
            Creatures.Side = Side.Rival;
            Creatures.Plan = plan;
            Creatures.SpawnInterval = plan.SpawnInterval;
            Creatures.PaydayInterval = plan.PaydayInterval;
            Creatures.MaxCreatures = plan.RivalGarrison;
            if (fresh) _data.Creatures.Souls = new Dice(plan.Seed ^ 0x51AB);
            Creatures.Configure(Grid, Rooms, Economy, game.Battlefield, new JobBoard(Rooms, Economy, Research), Larder, game.Defences, _data.Creatures);

            foreach (var saved in _data.Crew) _crew.Add(Embody(saved));
            game.Make<RivalMind>("Rival").Keeper = this;
            if (!fresh) return;

            _data.Muster = Mathf.Max(3, plan.RivalGarrison - 2);
            _data.Truce = plan.RivalTruce;
            for (int i = 0; i < plan.Imps; i++) Hire();
        }

        public void Store()
        {
            foreach (var digger in _crew) digger.Store();
            foreach (var creature in Creatures.Creatures) creature.Store();
        }

        static bool Near(Vector2Int a, Vector2Int b, int distance) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y)) <= distance;

        /// <summary>Somebody or something of its own is on this tile.</summary>
        public bool IsOccupied(Vector2Int cell)
        {
            if (Rooms.GetRoom(cell) != RoomType.None) return true;
            foreach (var digger in _crew) if (digger.Cell == cell) return true;
            foreach (var creature in Creatures.Creatures) if (creature.CurrentCell == cell) return true;
            return false;
        }

        // ---------------------------------------------------------------- the crew

        RivalDigger Embody(DiggerData saved)
        {
            var digger = _game.Make<RivalDigger>("Digger");
            digger.Configure(this, Grid, _game.Battlefield, Rooms.HeartCell + new Vector2Int(_crew.Count % 3 - 1, _crew.Count % 2 == 0 ? 2 : -2), saved);
            return digger;
        }

        RivalDigger Hire()
        {
            var digger = Embody(null);
            _crew.Add(digger);
            _data.Crew.Add(digger.Store());
            return digger;
        }

        /// <summary>What an imp would cost the player.</summary>
        int PriceOfDigger => 150 + 50 * Mathf.Max(0, _crew.Count - _game.Plan.Imps);

        public bool IsTaken(Vector2Int rock)
        {
            foreach (var digger in _crew) if (digger.IsAfter(rock)) return true;
            return false;
        }

        // ---------------------------------------------------------------- thinking

        const float SecondsPerThought = 1f;

        internal void Tick(float dt)
        {
            if (!Heart.IsAlive) return;

            for (int i = _crew.Count - 1; i >= 0; i--)
            {
                var digger = _crew[i];
                if (digger.IsAlive) continue;

                // What it had on its back is anybody's.
                if (digger.Gold > 0) _game.Spillage.Drop(digger.Cell, digger.Gold);
                DiggerLost?.Invoke(digger);
                _crew.RemoveAt(i);
                _data.Crew.RemoveAt(i);
                UnityEngine.Object.Destroy(digger.gameObject);
            }

            _data.Age += dt;
            _data.ThinkTimer -= dt;
            if (_data.ThinkTimer > 0f) return;
            _data.ThinkTimer = SecondsPerThought;

            Dig();
            Spend();
            if (!Research.Knows(Topic.TrainingRoom)) Research.Choose(Topic.TrainingRoom);
            if (!Defend()) Wage();
        }

        void Order(Vector2Int cell)
        {
            if (Grid.IsDiggable(cell.x, cell.y) && Grid.GetTileState(cell.x, cell.y) != TileState.GemSeam && !Orders.Contains(cell)) Orders.Add(cell);
        }

        /// <summary>It has no wish to meet the heroes, and keeps to its own half of the rock until the truce is over.</summary>
        bool Shuns(Vector2Int cell) =>
            _game.Rooms.HasHeroGate && Near(cell, _game.Rooms.HeroGateCell, 6) || Near(cell, _game.Rooms.HeartCell, 9) ||
            _game.Rooms.HasPortal && Near(cell, _game.Rooms.PortalCell, 4) ||
            _data.Age < _data.Truce && Steps(cell, _game.Rooms.HeartCell) < Steps(cell, Rooms.HeartCell) + 4;

        static int Steps(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

        void Dig()
        {
            Orders.RemoveAll(c => !Grid.IsDiggable(c.x, c.y));
            // What a lake or granite cuts off stays on the list, and must not hold up the rest.
            if (Orders.Count > 4 && Orders.Exists(InReach)) return;

            // The portal first, and again if the roof has come down on the way to it.
            if (_data.Age > 30f && !Grid.Joined(Rooms.HeartCell, Rooms.PortalCell)) Tunnelling(c => c == Rooms.PortalCell, false);

            // Room round the heart, more of it as time goes on, and then whatever gold is nearest.
            int reach = Mathf.Min(7, 3 + (int)(_data.Age / 100f));
            for (int x = -reach; x <= reach; x++)
            for (int z = -reach; z <= reach; z++)
                Order(Rooms.HeartCell + new Vector2Int(x, z));

            // Finding none means having looked at the whole map, which is not for every second.
            if (Rooms.FreeCapacity > 0 && _data.Age >= _data.LookAgain &&
                !Tunnelling(c => Grid.GetTileState(c.x, c.y) == TileState.GoldSeam && !Orders.Contains(c), false)) _data.LookAgain = _data.Age + 10f;
        }

        bool InReach(Vector2Int rock)
        {
            foreach (var side in Tunnel.Sides) if (Grid.Joined(rock + side, Rooms.HeartCell)) return true;
            return false;
        }

        /// <summary>The player's door on that tile, or null.</summary>
        internal Defence DoorAt(Vector2Int cell) => _game.Defences.At(cell) is Defence door && door.IsDoor ? door : null;

        /// <summary>Orders the rock on the way to somewhere. False when there is no way.</summary>
        bool Tunnelling(Predicate<Vector2Int> there, bool war)
        {
            var way = Tunnel.Route(Grid, Rooms.HeartCell, there, 1, 2, war ? (Predicate<Vector2Int>)null : Shuns);
            if (way == null) return false;

            if (war) Orders.Clear();
            foreach (var cell in way) Order(cell);
            return true;
        }

        void Spend()
        {
            // Next payday comes out of the same vault.
            int kept = Mathf.Min(Creatures.WageBill, Economy.Capacity / 2);

            if (_crew.Count < Mathf.Min(MaxCrew, _game.Plan.Imps) && Economy.Gold >= PriceOfDigger + kept)
            {
                Economy.TrySpend(PriceOfDigger);
                DiggerHired?.Invoke(Hire());
                return;
            }

            foreach (var (room, tiles) in Wishes)
            {
                if (Rooms.CountOf(room) >= tiles || _game.Plan.Banned.Contains(room) || Research.Needs(room, out var topic) && !Research.Knows(topic)) continue;
                if (Economy.Gold < RoomCatalog.CostOf(room) + kept || TryBuild(room)) return;
            }
        }

        bool TryBuild(RoomType room)
        {
            for (int ring = 2; ring <= 7; ring++)
            for (int x = -ring; x <= ring; x++)
            for (int z = -ring; z <= ring; z++)
            {
                var cell = Rooms.HeartCell + new Vector2Int(x, z);
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) == ring && Grid.Joined(cell, Rooms.HeartCell) && Rooms.Build(cell.x, cell.y, room)) return true;
            }

            return false;
        }

        // ---------------------------------------------------------------- war

        /// <summary>What beating an attack off is worth.</summary>
        const float SecondsBetweenWars = 180f;

        static bool IsFit(CreatureAI who) => who.IsAlive && who.State != CreatureState.Leaving && who.Health * 2 > who.MaxHealth;

        int CountFit()
        {
            int fit = 0;
            foreach (var creature in Creatures.Creatures) if (IsFit(creature)) fit++;
            return fit;
        }

        /// <summary>Calls whoever can still stand to a spot, round it rather than on top of it.</summary>
        void Call(Vector2Int cell)
        {
            for (int i = 0; i < Creatures.Creatures.Count; i++)
            {
                var creature = Creatures.Creatures[i];
                if (!IsFit(creature) || creature.State == CreatureState.Fighting || creature.State == CreatureState.Rallying) continue;

                var spot = cell + new Vector2Int(i % 3 - 1, i / 3 % 3 - 1);
                creature.Rally(Grid.IsWalkable(spot) ? spot : cell);
            }
        }

        /// <summary>Nothing goes before its own heart.</summary>
        bool Defend()
        {
            foreach (var other in _game.Battlefield.Combatants)
            {
                if (other.Side == Side.Rival || other.IsStructure || !other.IsAlive || !Near(other.Cell, Rooms.HeartCell, Threshold)) continue;
                if (!Grid.Joined(other.Cell, Rooms.HeartCell)) continue;
                Call(other.Cell);
                return true;
            }

            return false;
        }

        void Wage()
        {
            var goal = _game.Heart.Cell;
            bool open = Grid.Joined(Rooms.HeartCell, goal);
            int fit = CountFit();

            switch (Phase)
            {
                case RivalPhase.Settling:
                    if (fit < _data.Muster || _data.Age < _data.Truce) return;
                    if (open) March(fit);
                    else if (Tunnelling(Grid.IsConnectedToBase, true)) Enter(RivalPhase.Tunnelling);
                    break;

                case RivalPhase.Tunnelling:
                    if (open)
                    {
                        // Some may have fallen meanwhile. It does not send the rest one by one.
                        if (fit >= _data.Muster * 3 / 4) March(fit);
                        else Enter(RivalPhase.Settling);
                    }
                    else if (Orders.Count == 0) Tunnelling(Grid.IsConnectedToBase, true);
                    break;

                case RivalPhase.Marching:
                    if (open && fit * 3 > _data.Marched)
                    {
                        Call(goal);
                        return;
                    }

                    _data.Muster = Mathf.Min(_game.Plan.RivalGarrison, _data.Muster + 1);
                    _data.Truce = _data.Age + SecondsBetweenWars;
                    Enter(RivalPhase.Settling);
                    break;
            }
        }

        void March(int fit)
        {
            _data.Marched = fit;
            _data.Attacks++;
            Enter(RivalPhase.Marching);
        }

        void Enter(RivalPhase phase)
        {
            _data.Phase = phase;
            PhaseChanged?.Invoke(phase);
        }
    }

    /// <summary>What gives <see cref="Rival"/> its time.</summary>
    public class RivalMind : MonoBehaviour
    {
        public Rival Keeper;

        void Update() => Keeper?.Tick(Time.deltaTime);
    }
}
