using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    public enum JobKind
    {
        None,
        Train,
        Research,
        Manufacture,
        Guard,
        Jail,
    }

    /// <summary>
    /// Something a creature does standing in a room. <see cref="CreatureAI"/> walks there, stops
    /// for heroes, food and sleep, and knows nothing else about it: a new kind of work is a new
    /// one of these and not another state in the creature.
    /// </summary>
    public abstract class Job
    {
        public abstract JobKind Kind { get; }
        public abstract RoomType Room { get; }

        /// <summary>Whether this creature has any use for the work right now.</summary>
        public abstract bool Wants(CreatureAI who);

        /// <summary>Whether this tile of the room is one to work on.</summary>
        public virtual bool Suits(Vector2Int cell) => true;

        /// <summary>One frame of it. False once there is nothing left to do.</summary>
        public abstract bool Work(CreatureAI who, float dt);
    }

    /// <summary>Gold into strength: paid for on the spot, one level at a time.</summary>
    public class TrainingJob : Job
    {
        readonly ResourceManager _economy;
        readonly JobBoard _board;

        public TrainingJob(ResourceManager economy, JobBoard board)
        {
            _economy = economy;
            _board = board;
        }

        public override JobKind Kind => JobKind.Train;
        public override RoomType Room => RoomType.TrainingRoom;

        public override bool Wants(CreatureAI who) =>
            who.Level < CreatureCatalog.MaxLevel && (_economy == null || _economy.Gold >= CreatureCatalog.GoldPerLevel + _board.WageBill);

        public override bool Work(CreatureAI who, float dt)
        {
            if (who.Level >= CreatureCatalog.MaxLevel) return false;
            if (!who.Train(dt)) return true;
            if (!Wants(who)) return false;

            // A dungeon that cannot afford the level keeps the progress and the creature goes
            // off to do something else, so training stalls rather than being lost.
            if (_economy != null && !_economy.TrySpend(CreatureCatalog.GoldPerLevel)) return false;

            who.LevelUp();
            return Wants(who);
        }
    }

    public class ResearchJob : Job
    {
        readonly Research _research;

        public ResearchJob(Research research) => _research = research;

        public override JobKind Kind => JobKind.Research;
        public override RoomType Room => RoomType.Library;

        public override bool Wants(CreatureAI who) => !_research.Complete && who.PaceFor(Kind) > 0f;

        public override bool Work(CreatureAI who, float dt)
        {
            _research.Study(dt * who.PaceFor(Kind));
            return !_research.Complete;
        }
    }

    public class ManufactureJob : Job
    {
        readonly Workshop _workshop;

        public ManufactureJob(Workshop workshop) => _workshop = workshop;

        public override JobKind Kind => JobKind.Manufacture;
        public override RoomType Room => RoomType.Workshop;

        public override bool Wants(CreatureAI who) => !_workshop.IsFull && who.PaceFor(Kind) > 0f;

        public override bool Work(CreatureAI who, float dt)
        {
            _workshop.Craft(dt * who.PaceFor(Kind));
            return !_workshop.IsFull;
        }
    }

    /// <summary>
    /// Standing where the player put the post. It earns nothing; what it buys is a garrison
    /// already in the corridor when a raid comes down it, and not strung out across the map.
    /// </summary>
    public class GuardJob : Job
    {
        public override JobKind Kind => JobKind.Guard;
        public override RoomType Room => RoomType.GuardPost;
        public override bool Wants(CreatureAI who) => true;
        public override bool Work(CreatureAI who, float dt) => true;
    }

    /// <summary>
    /// Who works where. One creature to a tile, so how big a room is decides how many can use
    /// it, and a creature's favourite work is offered to it before anything else.
    /// </summary>
    public class JobBoard
    {
        readonly RoomManager _rooms;
        readonly List<Job> _jobs = new List<Job>();
        readonly Dictionary<Vector2Int, object> _seats = new Dictionary<Vector2Int, object>();

        /// <summary>
        /// What the next payday takes. Nobody starts on a level with money that is owed to the
        /// others: creatures train without being asked, and would otherwise spend the wages.
        /// </summary>
        public int WageBill;

        /// <summary>In the order creatures without a preference take them.</summary>
        public JobBoard(RoomManager rooms, ResourceManager economy, Research research = null, Workshop workshop = null, Prison prison = null)
        {
            _rooms = rooms;
            if (research != null) _jobs.Add(new ResearchJob(research));
            if (workshop != null) _jobs.Add(new ManufactureJob(workshop));
            if (prison != null) _jobs.Add(new JailJob(prison));
            _jobs.Add(new TrainingJob(economy, this));
            _jobs.Add(new GuardJob());
        }

        public bool TryAssign(CreatureAI who, out Job job, out Vector2Int seat)
        {
            for (int pass = 0; pass < 2; pass++)
            for (int i = 0; i < _jobs.Count; i++)
            {
                job = _jobs[i];
                if (job.Kind == who.Favourite != (pass == 0)) continue;
                if (job.Wants(who) && TrySeat(job, who, out seat)) return true;
            }

            job = null;
            seat = default;
            return false;
        }

        /// <summary>What it could do if it were put down on this tile, or null.</summary>
        public Job JobAt(CreatureAI who, Vector2Int cell)
        {
            var room = _rooms.GetRoom(cell);
            foreach (var job in _jobs)
                if (job.Room == room && job.Wants(who) && job.Suits(cell) && !IsTaken(cell, who)) return job;

            return null;
        }

        public Job Take(CreatureAI who, JobKind kind, Vector2Int cell)
        {
            _seats[cell] = who;
            return _jobs.Find(job => job.Kind == kind);
        }

        public void Release(CreatureAI who, Vector2Int cell)
        {
            if (_seats.TryGetValue(cell, out var holder) && ReferenceEquals(holder, who)) _seats.Remove(cell);
        }

        bool IsTaken(Vector2Int cell, CreatureAI who) =>
            _seats.TryGetValue(cell, out var holder) && !ReferenceEquals(holder, who);

        bool TrySeat(Job job, CreatureAI who, out Vector2Int seat)
        {
            seat = default;
            var from = who.CurrentCell;
            int best = int.MaxValue;

            foreach (var cell in _rooms.TilesOf(job.Room))
            {
                int distance = Mathf.Abs(cell.x - from.x) + Mathf.Abs(cell.y - from.y);
                if (distance >= best || !job.Suits(cell) || IsTaken(cell, who)) continue;

                best = distance;
                seat = cell;
            }

            return best != int.MaxValue;
        }
    }

    /// <summary>What the workshop turns out: crates of parts that doors and traps are made of.</summary>
    public class Workshop
    {
        public const float SecondsPerPart = 22f;
        public const int PartsPerTile = 3;

        readonly RoomManager _rooms;
        readonly WorkshopData _data;

        public Workshop(RoomManager rooms, WorkshopData data = null)
        {
            _rooms = rooms;
            _data = data ?? new WorkshopData();
            // Crates go with the floor they stood on.
            rooms.RoomChanged += (_, _) => Parts = Mathf.Min(Parts, Capacity);
        }

        public int Parts { get => _data.Parts; private set => _data.Parts = value; }

        /// <summary>Crates stack on the floor of the room, so a bigger one keeps more.</summary>
        public int Capacity => _rooms.CountOf(RoomType.Workshop) * PartsPerTile;

        public bool IsFull => Parts >= Capacity;

        /// <summary>Towards the next crate, 0 to 1.</summary>
        public float Progress => _data.Work / SecondsPerPart;

        public event Action PartMade;

        public void Craft(float work)
        {
            if (IsFull) return;

            _data.Work += work;
            if (_data.Work < SecondsPerPart) return;

            _data.Work -= SecondsPerPart;
            Parts++;
            PartMade?.Invoke();
        }

        /// <summary>Crates from somewhere else, for as many as there is floor.</summary>
        public void Deliver(int parts) => Parts = Mathf.Min(Capacity, Parts + parts);

        public bool TryUse(int parts)
        {
            if (Parts < parts) return false;

            Parts -= parts;
            return true;
        }
    }
}
