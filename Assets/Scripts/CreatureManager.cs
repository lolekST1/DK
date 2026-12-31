using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>
    /// The portal's roster: who has walked in, who is owed wages, and who has walked out.
    ///
    /// Creatures only arrive when the dungeon has actually earned them — the portal has to be
    /// dug through to, and there has to be a free lair waiting. Payday then charges the vault
    /// for everyone on the books, so every creature is a standing cost against the gold the
    /// imps bring in rather than a free unit.
    /// </summary>
    public class CreatureManager : MonoBehaviour
    {
        /// <summary>Seconds between arrivals while the dungeon can take another creature.</summary>
        public float SpawnInterval = 20f;

        /// <summary>
        /// Seconds between wage bills. A crew mines a little over 200 gold a minute, and wages
        /// are one of five things it has to pay for: at 60 seconds a full roster took all of it,
        /// and every way of playing ended in the same bankruptcy.
        /// </summary>
        public float PaydayInterval = 90f;

        /// <summary>
        /// Hard ceiling, so a huge lair block cannot spawn an unbounded crowd. Kept above what
        /// the last stand needs, so lairs — which cost gold and floor — are the real limit.
        /// </summary>
        public int MaxCreatures = 10;

        public bool IsFull => _creatures.Count >= MaxCreatures;

        /// <summary>Heroes killed so far, or null where nobody is counting.</summary>
        public Func<int> HeroesSlain;

        /// <summary>
        /// What the portal sends next: whichever kind there is a room for and fewest of already.
        /// How big a room is decides how many it can bring, so a garrison is something the
        /// player lays out on the floor and not something that happens to them. Gnats need
        /// nothing but a bed, and fill whatever nobody better wants.
        /// </summary>
        public CreatureKind NextKind
        {
            get
            {
                var next = CreatureKind.Fly;
                int fewest = int.MaxValue;

                foreach (var kind in CreatureCatalog.All)
                {
                    int here = CountOf(kind);
                    if (kind == CreatureKind.Fly || here >= RoomFor(kind) || here >= fewest) continue;

                    fewest = here;
                    next = kind;
                }

                return next;
            }
        }

        /// <summary>How many of a kind this dungeon can bring in as it stands.</summary>
        public int RoomFor(CreatureKind kind)
        {
            if (kind == CreatureKind.Fly) return MaxCreatures;
            if (kind == CreatureKind.Wraith) return HeroesSlain != null ? HeroesSlain() / CreatureCatalog.FallenForWraith : 0;

            var entry = CreatureCatalog.Get(kind);
            return _rooms.CountOf(entry.Attraction) / entry.AttractionTiles;
        }

        public int CountOf(CreatureKind kind)
        {
            int count = 0;
            foreach (var creature in _creatures)
                if (creature != null && creature.Kind == kind) count++;

            return count;
        }

        /// <summary>Which keeper they come to work for.</summary>
        public Side Side;

        /// <summary>The rules of the map, for whoever comes to live on it.</summary>
        public MapPlan Plan = new MapPlan();

        GridManager _grid;
        RoomManager _rooms;
        ResourceManager _economy;
        Battlefield _battlefield;
        JobBoard _jobs;
        Larder _larder;
        Defences _defences;
        Transform _root;
        CreaturesData _data = new CreaturesData();
        bool _bare;

        readonly List<CreatureAI> _creatures = new List<CreatureAI>();

        public IReadOnlyList<CreatureAI> Creatures => _creatures;

        public int CreatureCount => _creatures.Count;

        /// <summary>Gold the dungeon has paid out in wages over the run.</summary>
        public int TotalWagesPaid { get => _data.TotalWagesPaid; private set => _data.TotalWagesPaid = value; }

        /// <summary>How many wage payments the vault has failed to cover.</summary>
        public int MissedPayments { get => _data.MissedPayments; private set => _data.MissedPayments = value; }

        /// <summary>Creatures that gave up and walked back out of the portal.</summary>
        public int Departed { get => _data.Departed; private set => _data.Departed = value; }

        /// <summary>Creatures killed defending the dungeon.</summary>
        public int Fallen { get => _data.Fallen; private set => _data.Fallen = value; }

        public float SecondsToPayday => Mathf.Max(0f, _data.PaydayTimer);

        /// <summary>True once a dug route joins the portal to the heart.</summary>
        public bool PortalConnected { get; private set; }

        /// <summary>Why nothing is arriving right now, or null when a creature is on its way.</summary>
        public string ArrivalBlocker { get; private set; }

        /// <summary>Raised when a creature walks in.</summary>
        public event Action<CreatureAI> CreatureArrived;

        /// <summary>Raised when one walks out. Carries the reason it gave up.</summary>
        public event Action<CreatureAI, string> CreatureLeft;

        /// <summary>Raised on payday. True when the vault covered everybody.</summary>
        public event Action<bool> Payday;

        public void Configure(GridManager grid, RoomManager rooms, ResourceManager economy,
                              Battlefield battlefield, JobBoard jobs = null, Larder larder = null,
                              Defences defences = null, CreaturesData data = null)
        {
            // Nobody gives a bare simulation souls: its checks count on every beetle being like the last.
            _bare = data == null;
            _data = data ?? new CreaturesData();
            _jobs = jobs;
            _larder = larder;
            _defences = defences;

            _grid = grid;
            _rooms = rooms;
            _economy = economy;
            _battlefield = battlefield;

            _root = new GameObject("Creatures").transform;
            _root.SetParent(transform, false);

            foreach (var saved in _data.All) _creatures.Add(Embody(saved));
            if (_jobs != null) _jobs.WageBill = WageBill;
            if (_data.Running) return;

            _data.Running = true;
            _data.PaydayTimer = PaydayInterval;
            _data.SpawnTimer = SpawnInterval;
        }

        /// <summary>The second half of a load: who was fighting whom, once everybody is back.</summary>
        public void Resume()
        {
            foreach (var creature in _creatures) creature.Resume();
        }

        void Update()
        {
            if (_grid == null) return;

            float dt = Time.deltaTime;

            PruneDeparted();
            if (_jobs != null) _jobs.WageBill = WageBill;
            TickPayday(dt);
            TickSpawning(dt);
        }

        // ---------------------------------------------------------------- payroll

        /// <summary>What everybody on the books is owed next payday.</summary>
        public int WageBill
        {
            get
            {
                int bill = 0;
                foreach (var creature in _creatures) if (creature != null) bill += creature.Wage;
                return bill;
            }
        }

        void TickPayday(float dt)
        {
            if (_creatures.Count == 0 || Plan.Gentle && Side == Side.Dungeon)
            {
                // No mouths to feed, no clock running. Otherwise the first creature to arrive
                // would be billed a fraction of a second later, which reads as a bug.
                _data.PaydayTimer = PaydayInterval;
                return;
            }

            _data.PaydayTimer -= dt;
            if (_data.PaydayTimer > 0f) return;

            _data.PaydayTimer = PaydayInterval;
            RunPayday();
        }

        /// <summary>Bills the vault for every creature on the roster. Public so tests can force it.</summary>
        public void RunPayday()
        {
            int missedBefore = MissedPayments;

            for (int i = 0; i < _creatures.Count; i++)
            {
                var creature = _creatures[i];
                if (creature == null) continue;

                int wage = creature.Wage;

                if (_economy != null && _economy.TrySpend(wage))
                {
                    TotalWagesPaid += wage;
                    creature.OnPaid();
                    continue;
                }

                MissedPayments++;
                creature.OnUnpaid();
            }

            Payday?.Invoke(MissedPayments == missedBefore);
        }

        // ---------------------------------------------------------------- arrivals

        void TickSpawning(float dt)
        {
            ArrivalBlocker = DescribeArrivalBlocker();

            if (ArrivalBlocker != null)
            {
                // Hold the timer at the full interval while blocked, so clearing the blocker
                // does not instantly dump a creature the player did not see coming.
                _data.SpawnTimer = SpawnInterval;
                return;
            }

            _data.SpawnTimer -= dt;
            if (_data.SpawnTimer > 0f) return;

            _data.SpawnTimer = SpawnInterval;
            Spawn();
        }

        string DescribeArrivalBlocker()
        {
            if (_rooms == null || !_rooms.HasPortal) return T("no portal on this map", "na tej mapie go nie ma");

            PortalConnected = IsPortalConnected();
            if (!PortalConnected) return T("portal is still sealed in rock — dig your way to it", "nadal tkwi w skale, trzeba się do niego dokopać");

            if (IsFull) return T("the dungeon is full", "w lochu nie ma już miejsca");

            if (_rooms.FreeLairCount <= 0) return T("no free lair for anyone to move into", "brakuje wolnego legowiska dla kolejnego stwora");

            return null;
        }

        bool IsPortalConnected() => _grid.Joined(_rooms.HeartCell, _rooms.PortalCell);

        /// <summary>Puts one creature on the portal tile. Public so tests do not have to wait.</summary>
        public CreatureAI Spawn() => Welcome(NextKind, _rooms.PortalCell);

        /// <summary>Takes one in wherever it is, whether there is a bed for it or not.</summary>
        public CreatureAI Welcome(CreatureKind kind, Vector2Int cell, Follower known = null)
        {
            var creature = Embody(null, kind, cell, known?.Soul, known?.Was ?? default);
            for (int i = 0; known != null && i < known.Level; i++) creature.LevelUp();
            _creatures.Add(creature);
            _data.All.Add(creature.Store());

            CreatureArrived?.Invoke(creature);
            return creature;
        }

        /// <summary>A hero who changed sides, under their own name and with everything they had learnt.</summary>
        public CreatureAI Convert(HeroRecord who, Vector2Int cell)
        {
            // Was one of ours before that, and is again.
            if (who.HasPast) return Welcome(who.Past, cell, new Follower { Kind = who.Past, Level = who.Level, Soul = new Soul(_data.Souls) { Name = who.Name } });

            var soul = new Soul(_data.Souls) { Name = who.Name };
            soul.Remember(T("Changed sides", "Zmiana stron"));
            return Welcome(CreatureKind.Turncoat, cell, new Follower { Kind = CreatureKind.Turncoat, Was = who.Kind, Level = who.Level, Soul = soul });
        }

        /// <summary>One off a save, or somebody new when there is none.</summary>
        CreatureAI Embody(CreatureData saved, CreatureKind kind = default, Vector2Int cell = default, Soul soul = null, HeroKind was = default)
        {
            var root = new GameObject("Creature");
            root.transform.SetParent(_root, false);

            var creature = root.AddComponent<CreatureAI>();
            creature.Plan = Plan;
            creature.Side = Side;
            creature.Configure(_grid, _rooms, _battlefield, kind, cell, _jobs, _larder, _defences,
                               _bare || saved != null ? null : soul ?? new Soul(_data.Souls), saved, was);
            root.name = "Creature_" + creature.Id;
            return creature;
        }

        // ---------------------------------------------------------------- departures

        void PruneDeparted()
        {
            for (int i = _creatures.Count - 1; i >= 0; i--)
            {
                var creature = _creatures[i];
                if (creature == null)
                {
                    _creatures.RemoveAt(i);
                    _data.All.RemoveAt(i);
                    continue;
                }

                if (!creature.HasLeft && creature.IsAlive) continue;

                string reason = creature.IsAlive ? creature.LeaveReason : T("killed", "śmierć");

                if (!creature.IsAlive) Fallen++;
                else Departed++;

                _creatures.RemoveAt(i);
                _data.All.RemoveAt(i);

                // Give the lair back now rather than leaving it to OnDestroy: Unity does not
                // destroy the object until the end of the frame, and a lair that stays
                // occupied until then can block the very next arrival check.
                if (_rooms != null) _rooms.UnregisterWorker(creature.Id);

                CreatureLeft?.Invoke(creature, reason);
                Destroy(creature.gameObject);
            }
        }
    }
}
