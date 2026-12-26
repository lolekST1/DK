using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>A hero who was beaten and not killed, and where they are kept.</summary>
    [Serializable]
    public class Captive
    {
        public HeroRecord Who = new HeroRecord();
        public Vector2Int Cell;

        /// <summary>Seconds of a jailer's time spent on changing their mind.</summary>
        public float Worked;
    }

    [Serializable]
    public class PrisonData
    {
        public List<Captive> Captives = new List<Captive>();
        public int Taken, Turned, Ransomed, Freed;
    }

    public enum Fate
    {
        Taken,
        Turned,
        Ransomed,
        Freed,
    }

    /// <summary>
    /// The cells. Whoever falls to the garrison while there is a tile free ends up on it, and is
    /// then worth something in one of two ways: gold now, for somebody who will be back the
    /// better for it, or a creature later, for a jailer who could have been doing something else.
    /// Others come for their own, so a prison also decides where a raid goes first.
    /// </summary>
    public class Prison
    {
        public const float SecondsToTurn = 45f;
        public const int RansomPerLevel = 60;

        readonly RoomManager _rooms;
        readonly PrisonData _data;
        CreatureManager _creatures;
        HeroManager _heroes;
        LooseGold _loose;

        public Prison(RoomManager rooms, PrisonData data = null)
        {
            _rooms = rooms;
            _data = data ?? new PrisonData();
        }

        /// <summary>Who fills the cells and who is let out of them. They need the prison first, so they come after it.</summary>
        public void Connect(CreatureManager creatures, HeroManager heroes, LooseGold loose)
        {
            _creatures = creatures;
            _heroes = heroes;
            _loose = loose;
            _rooms.RoomChanged += (x, z) =>
            {
                var cell = new Vector2Int(x, z);
                if (_rooms.GetRoom(cell) != RoomType.Prison) Free(cell);
            };

            // Whoever changed sides once and is not treated well does it again.
            creatures.CreatureLeft += (who, _) =>
            {
                if (who.Kind == CreatureKind.Turncoat && who.IsAlive)
                    heroes.Chronicle.OnEscaped(new HeroRecord { Name = who.Soul.Name, Kind = who.Was, Level = who.Level }, null, 0);
            };
        }

        public IReadOnlyList<Captive> Captives => _data.Captives;
        public int Taken => _data.Taken;
        public int Turned => _data.Turned;
        public int Ransomed => _data.Ransomed;
        public int Freed => _data.Freed;

        /// <summary>One tile always stays empty, for whoever does the talking to stand on.</summary>
        public int Capacity => Mathf.Max(0, _rooms.CountOf(RoomType.Prison) - 1);

        public event Action<Captive, Fate> Changed;

        public Captive CaptiveAt(Vector2Int cell) => _data.Captives.Find(c => c.Cell == cell);

        public static float SecondsFor(Captive captive) => SecondsToTurn * (1f + captive.Who.Level * 0.5f);

        public static int RansomOf(Captive captive) => RansomPerLevel * (1 + captive.Who.Level);

        // ---------------------------------------------------------------- in

        /// <summary>Takes somebody who has just been beaten. False when there is nowhere to put them.</summary>
        public bool TryTake(HeroRecord who)
        {
            // Nobody holds a commander.
            if (who == null || HeroCatalog.Commands(who.Kind) || _data.Captives.Count >= Capacity) return false;

            foreach (var cell in _rooms.TilesOf(RoomType.Prison))
            {
                if (CaptiveAt(cell) != null) continue;

                var captive = new Captive { Who = who, Cell = cell };
                _data.Captives.Add(captive);
                _data.Taken++;
                Changed?.Invoke(captive, Fate.Taken);
                return true;
            }

            return false;
        }

        // ---------------------------------------------------------------- out

        /// <summary>
        /// Whether there is anybody to talk round, and a bed for them once they are. How many
        /// the portal may send does not come into it: this one never came through the portal.
        /// </summary>
        public bool HasWork => _data.Captives.Count > 0 && _rooms.FreeLairCount > 0;

        /// <summary>On whoever has been here longest, so that two jailers are done with one sooner.</summary>
        public void Persuade(float work)
        {
            var captive = _data.Captives[0];
            captive.Worked += work;
            if (captive.Worked < SecondsFor(captive)) return;

            _data.Turned++;
            Leave(captive, Fate.Turned);
            _creatures.Convert(captive.Who, captive.Cell);
        }

        /// <summary>Sent home for gold. They come back, and have learnt something.</summary>
        public bool Ransom(Vector2Int cell)
        {
            var captive = CaptiveAt(cell);
            if (captive == null) return false;

            int owed = RansomOf(captive);
            int over = owed - _rooms.DepositAnywhere(owed);
            if (over > 0) _loose.Drop(cell, over);

            _data.Ransomed++;
            Leave(captive, Fate.Ransomed);
            _heroes.Chronicle.OnEscaped(captive.Who, null, 0);
            return true;
        }

        /// <summary>Let out by a friend, or by a keeper who sold the floor under them.</summary>
        public void Free(Vector2Int cell)
        {
            var captive = CaptiveAt(cell);
            if (captive == null) return;

            _data.Freed++;
            Leave(captive, Fate.Freed);
            _heroes.Release(captive.Who, cell);
        }

        void Leave(Captive captive, Fate fate)
        {
            _data.Captives.Remove(captive);
            Changed?.Invoke(captive, fate);
        }
    }

    /// <summary>Talking a captive round. Anybody can do it, and nobody would rather.</summary>
    public class JailJob : Job
    {
        readonly Prison _prison;

        public JailJob(Prison prison) => _prison = prison;

        public override JobKind Kind => JobKind.Jail;
        public override RoomType Room => RoomType.Prison;
        public override bool Wants(CreatureAI who) => _prison.HasWork;
        public override bool Suits(Vector2Int cell) => _prison.CaptiveAt(cell) == null;

        public override bool Work(CreatureAI who, float dt)
        {
            if (!_prison.HasWork || !Suits(who.CurrentCell)) return false;

            _prison.Persuade(dt * who.PaceFor(Kind));
            return _prison.HasWork;
        }
    }
}
