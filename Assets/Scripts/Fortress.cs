using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>Where a castle stands and what it has left. Empty unless <see cref="MapPlan.Castle"/>.</summary>
    [Serializable]
    public class FortressData
    {
        public Vector2Int Centre;

        /// <summary>Straight on from the keeper's heart, and across that. Everything in the castle is laid out along them.</summary>
        public Vector2Int Ahead, Across;
        public HeartData Bell = new HeartData();

        /// <summary>How much digging near the walls is still in their ears, in tiles.</summary>
        public float Noise;

        /// <summary>Seconds until somebody new takes an empty post.</summary>
        public float Relief;
        public int Patrols;
        public Dice Dice = new Dice();

        public Vector2Int At(int ahead, int across) =>
            new Vector2Int(Centre.x + Ahead.x * ahead + Across.x * across, Centre.y + Ahead.y * ahead + Across.y * across);
    }

    /// <summary>
    /// A castle on the keeper's map, for once with the heroes at home in it. Their bell is what
    /// the heart is to the keeper. The garrison keeps to its posts, looks into whatever it hears
    /// at the walls, and runs to the bell when that is struck. Sallies are not its business:
    /// those are raids like any other, only that the gate they come out of stands in the yard.
    /// </summary>
    public class Fortress
    {
        /// <summary>From the middle to the wall, and how far out from there digging can be heard.</summary>
        public const int Wall = 7, Earshot = 3;

        /// <summary>This many tiles dug in one go bring somebody out to look. A straight tunnel one tile wide takes fewer.</summary>
        public const float Loud = 5f;
        const float ForgottenPerSecond = 0.1f;

        const int InPatrol = 2;
        public const float SecondsToRelieve = 80f;
        const int NearTheCastle = Wall + 3;

        /// <summary>Tiles ahead and across from the middle. Two in the yard behind the gate for every one at the bell.</summary>
        static readonly (int ahead, int across, HeroKind kind)[] Posts =
        {
            (-5, -1, HeroKind.Knight), (-4, 1, HeroKind.Archer), (2, 2, HeroKind.Knight),
            (-5, 1, HeroKind.Knight), (-3, 3, HeroKind.Priest), (4, -2, HeroKind.Archer),
            (-4, -1, HeroKind.Wizard), (-5, 3, HeroKind.Knight), (1, -2, HeroKind.Knight),
            (-3, 0, HeroKind.Archer), (-4, 4, HeroKind.Knight), (4, 2, HeroKind.Priest),
        };

        public static int MostGuards => Posts.Length;

        /// <summary>Where the bell hangs, ahead of the middle.</summary>
        public const int BellAhead = 3;

        readonly Dungeon _game;
        readonly FortressData _data;
        readonly int _strength;

        public DungeonHeart Bell { get; }
        public Vector2Int Centre => _data.Centre;
        public int Patrols => _data.Patrols;

        /// <summary>From 0 to 1, where at 1 somebody comes to look.</summary>
        public float Noise => _data.Noise / Loud;

        /// <summary>The way in that everybody knows about.</summary>
        public Vector2Int Gate => _data.At(-Wall, 0);

        /// <summary>Raised when somebody goes to look into a noise, with where it came from.</summary>
        public event Action<Vector2Int> Heard;

        public Fortress(Dungeon game, bool fresh)
        {
            _game = game;
            _data = game.State.Fortress;
            var plan = game.Plan;
            _strength = Mathf.Min(plan.Guards, Posts.Length);

            Bell = game.Make<DungeonHeart>("Bell");
            Bell.Side = Side.Hero;
            var place = _data.At(BellAhead, 0);
            Bell.transform.position = game.Grid.CellToWorld(place);
            if (fresh) _data.Bell.Id = game.Grid.NewId();
            Bell.Configure(game.Battlefield, place, plan.BellHealth, _data.Bell);
            Bell.Damaged += (_, _) => Rally();

            string Theirs(Vector2Int cell) => Within(cell, Wall) ? T("this ground belongs to the castle", "to teren zamku") : null;
            game.Rooms.Vetoes.Add((cell, room) => room == RoomType.Bridge ? null : Theirs(cell));
            game.Defences.Veto = Theirs;
            game.Hand.Barred = cell => Within(cell, NearTheCastle);
            game.Grid.TileDug += Listen;
            game.Make<FortressClock>("Fortress").Keep = this;

            // Everybody knows where a castle is. What it is like behind the gate is another matter.
            game.Fog.Reveal(_data.At(-Wall - 1, 0), 2);
            if (!fresh) return;

            _data.Dice = new Dice(plan.Seed ^ 0x0CA57E);
            _data.Relief = SecondsToRelieve;
            // Those who have been in a dungeon before and got out again come first.
            for (int i = 0; i < _strength; i++)
                game.Heroes.Garrison(i < plan.Defenders.Count ? plan.Defenders[i] : HeroChronicle.Recruit(Posts[i].kind, _data.Dice), PostAt(i));
        }

        Vector2Int PostAt(int i) => _data.At(Posts[i].ahead, Posts[i].across);

        public bool Within(Vector2Int cell, int reach) =>
            Mathf.Max(Mathf.Abs(cell.x - _data.Centre.x), Mathf.Abs(cell.y - _data.Centre.y)) <= reach;

        // ---------------------------------------------------------------- what they hear

        void Listen(int x, int z, TileState was)
        {
            // A bridge is laid and not dug, and nobody hears that.
            if (was == TileState.Water || !Within(new Vector2Int(x, z), Wall + Earshot)) return;

            _data.Noise += 1f;
            if (_data.Noise < Loud) return;

            _data.Noise = 0f;
            Investigate(new Vector2Int(x, z));
        }

        void Investigate(Vector2Int noise)
        {
            var free = new List<HeroAI>();
            foreach (var hero in _game.Heroes.Heroes)
                if (hero.IsGuard && hero.IsAlive && !hero.IsCalled && hero.State != HeroState.Fighting) free.Add(hero);
            if (free.Count == 0) return;

            int Steps(HeroAI who) => Mathf.Abs(who.CurrentCell.x - noise.x) + Mathf.Abs(who.CurrentCell.y - noise.y);
            free.Sort((a, b) => Steps(a) != Steps(b) ? Steps(a).CompareTo(Steps(b)) : a.Id.CompareTo(b.Id));
            for (int i = 0; i < free.Count && i < InPatrol; i++) free[i].Call(NearestTo(noise, free[i].CurrentCell));

            _data.Patrols++;
            Heard?.Invoke(noise);
        }

        /// <summary>As near to a noise as somebody can get on foot, which with rock in between is the inside of the wall.</summary>
        Vector2Int NearestTo(Vector2Int noise, Vector2Int from)
        {
            var best = from;
            int nearest = int.MaxValue;
            for (int x = noise.x - Wall; x <= noise.x + Wall; x++)
            for (int z = noise.y - Wall; z <= noise.y + Wall; z++)
            {
                var cell = new Vector2Int(x, z);
                int steps = Mathf.Abs(x - noise.x) + Mathf.Abs(z - noise.y);
                if (steps >= nearest || !_game.Grid.Joined(cell, from)) continue;
                nearest = steps;
                best = cell;
            }

            return best;
        }

        /// <summary>Everybody to the bell.</summary>
        void Rally()
        {
            int place = 0;
            foreach (var hero in _game.Heroes.Heroes)
                if (hero.IsGuard) hero.Call(_data.At(BellAhead + place % 3 - 1, place++ / 3 % 3 - 1));
        }

        // ---------------------------------------------------------------- time

        internal void Tick(float dt)
        {
            if (!Bell.IsAlive) return;

            _data.Noise = Mathf.Max(0f, _data.Noise - ForgottenPerSecond * dt);

            int post = EmptyPost();
            if (post < 0 || IsStormed()) return;

            _data.Relief -= dt;
            if (_data.Relief > 0f) return;

            _data.Relief = SecondsToRelieve;
            _game.Heroes.Garrison(HeroChronicle.Recruit(Posts[post].kind, _data.Dice), PostAt(post), _game.Rooms.HeroGateCell);
        }

        /// <summary>The first one nobody has, or -1.</summary>
        int EmptyPost()
        {
            for (int i = 0; i < _strength; i++)
            {
                var post = PostAt(i);
                bool taken = false;
                foreach (var hero in _game.Heroes.Heroes) taken |= hero.IsGuard && hero.Post == post;
                if (!taken) return i;
            }

            return -1;
        }

        /// <summary>Whether the keeper has anybody inside the walls. Whoever is in the hand is nowhere.</summary>
        public bool IsStormed()
        {
            foreach (var creature in _game.Creatures.Creatures)
                if (creature.IsAlive && !creature.IsAway && !creature.IsHeld && Within(creature.CurrentCell, Wall)) return true;

            return false;
        }
    }

    /// <summary>Unity will only call something of its own.</summary>
    public class FortressClock : MonoBehaviour
    {
        internal Fortress Keep;

        void Update() => Keep?.Tick(Time.deltaTime);
    }
}
