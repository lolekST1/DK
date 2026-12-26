using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    public enum DefenceKind
    {
        None,
        WoodDoor,
        IronDoor,
        SpikeTrap,
        FireTrap,
    }

    /// <summary>One door or trap standing on one tile.</summary>
    [Serializable]
    public class Defence : ICombatant
    {
        public int Number;
        public DefenceKind Kind;
        public Vector2Int Tile;
        public Vector3 Place;

        /// <summary>Doors only.</summary>
        public int Health;

        /// <summary>Traps only: how many more times it can go off before it needs new parts.</summary>
        public int Charges;

        /// <summary>Doors only: which way the passage through it runs.</summary>
        public bool AlongX;

        /// <summary>Counts up every time a trap goes off, so the view can show each one.</summary>
        public int Sprung;

        public float Cooldown;

        public int Id => Number;
        public Vector2Int Cell => Tile;
        public Vector3 Position => Place;
        public Side Side => Side.Dungeon;
        public bool IsAlive => !IsDoor || Health > 0;
        public bool IsStructure => true;
        public bool IsDoor => Defences.IsDoor(Kind);
        public int MaxHealth => Defences.Get(Kind).Health;

        internal Action<Defence, int> Struck;

        public void TakeDamage(int amount, ICombatant from)
        {
            if (!IsDoor || amount <= 0 || Health <= 0) return;

            Health = Mathf.Max(0, Health - amount);
            Struck?.Invoke(this, amount);
        }
    }

    /// <summary>
    /// Doors and traps. Creatures of the dungeon walk through both as if they were not there.
    /// Heroes stop at a door until it is in pieces and find a trap by standing on it, so what a
    /// piece is worth is where it was put. Each has somebody it does not work on: a thief picks a
    /// wooden lock, and a sapper takes traps apart and doors down.
    /// </summary>
    public class Defences : MonoBehaviour
    {
        /// <summary>Seconds an empty trap waits before the workshop's parts go into it.</summary>
        const float RearmSeconds = 6f;

        public struct Entry
        {
            public string Name;
            public int Gold;
            public int Parts;
            public int Health;
            public int Damage;
            public int Radius;
            public int Charges;
            public float Reset;
        }

        static readonly Vector2Int[] Sides =
            { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        GridManager _grid;
        RoomManager _rooms;
        ResourceManager _economy;
        Battlefield _battlefield;
        Workshop _workshop;
        Research _research;

        DefencesData _data = new DefencesData();
        readonly Dictionary<Vector2Int, Defence> _at = new Dictionary<Vector2Int, Defence>();

        public IReadOnlyList<Defence> Pieces => _data.Pieces;

        public event Action<Defence> Placed;
        public event Action<Defence> Triggered;

        /// <summary>Broken, taken apart or sold. True when a hero did it.</summary>
        public event Action<Defence, bool> Removed;

        public static bool IsDoor(DefenceKind kind) => kind == DefenceKind.WoodDoor || kind == DefenceKind.IronDoor;

        public static Entry Get(DefenceKind kind)
        {
            switch (kind)
            {
                case DefenceKind.WoodDoor:
                    return new Entry { Name = T("Wooden door", "Drewniane drzwi"), Gold = 20, Parts = 1, Health = 130 };
                case DefenceKind.IronDoor:
                    return new Entry { Name = T("Iron door", "Żelazne drzwi"), Gold = 50, Parts = 2, Health = 380 };
                case DefenceKind.SpikeTrap:
                    return new Entry { Name = T("Spike trap", "Kolce"), Gold = 30, Parts = 1, Damage = 30, Charges = 5, Reset = 5f };
                case DefenceKind.FireTrap:
                    return new Entry { Name = T("Fire trap", "Pułapka ogniowa"), Gold = 60, Parts = 2, Damage = 26, Radius = 1, Charges = 4, Reset = 6f };
                default:
                    return default;
            }
        }

        public void Configure(GridManager grid, RoomManager rooms, ResourceManager economy, Battlefield battlefield,
                              Workshop workshop, Research research, DefencesData data = null)
        {
            _grid = grid;
            _rooms = rooms;
            _economy = economy;
            _battlefield = battlefield;
            _workshop = workshop;
            _research = research;
            _data = data ?? new DefencesData();
            foreach (var piece in _data.Pieces) Stand(piece);
            rooms.Vetoes.Add((cell, _) => At(cell) != null ? T("there is a " + Get(At(cell).Kind).Name.ToLowerInvariant() + " here", IsDoor(At(cell).Kind) ? "to pole zajmują drzwi" : "to pole zajmuje pułapka") : null);
        }

        // ---------------------------------------------------------------- queries

        /// <summary>A reason why nothing may be put on a tile, or null. For another keeper's floor.</summary>
        public Func<Vector2Int, string> Veto;

        /// <summary>Multiplies what a trap does.</summary>
        public float TrapFactor = 1f;

        public Defence At(Vector2Int cell) => _at.TryGetValue(cell, out var piece) ? piece : null;

        /// <summary>The door standing in this hero's way, or null when they can walk on.</summary>
        public Defence DoorAgainst(HeroKind kind, Vector2Int cell)
        {
            var piece = At(cell);
            if (piece == null || !piece.IsDoor) return null;
            return kind == HeroKind.Thief && piece.Kind == DefenceKind.WoodDoor ? null : piece;
        }

        public bool CanPlace(DefenceKind kind, Vector2Int cell, out string reason)
        {
            var entry = Get(kind);

            if (_research != null && Research.Needs(kind, out var topic) && !_research.Knows(topic)) reason = T("the library has not worked it out yet", "biblioteka jeszcze tego nie opracowała");
            else if (!_grid.IsConnectedToBase(cell)) reason = T("needs dug-out floor", "tu trzeba najpierw wykopać podłogę");
            else if (Veto?.Invoke(cell) is string why) reason = why;
            else if (At(cell) != null) reason = T("something stands here already", "to miejsce jest już zajęte");
            else if (HeroOn(cell)) reason = T("somebody is standing on it", "ktoś tu właśnie stoi");
            else if (_rooms.GetRoom(cell) != RoomType.None) reason = T("not inside a room", "nie da się tego postawić w pokoju");
            else if (IsDoor(kind) && !IsPassage(cell, out _)) reason = T("a door needs rock on both sides", "drzwi muszą mieć skałę po obu stronach");
            else if (_workshop.Parts < entry.Parts) reason = T("needs " + entry.Parts + (entry.Parts == 1 ? " crate" : " crates") + " from the workshop",
                "potrzeba " + entry.Parts + Plural(entry.Parts, " skrzyni", " skrzyń", " skrzyń") + " z warsztatu");
            else if (_economy.Gold < entry.Gold) reason = T($"needs {entry.Gold} gold", $"potrzeba {entry.Gold} sztuk złota");
            else reason = null;

            return reason == null;
        }

        bool IsPassage(Vector2Int cell, out bool alongX)
        {
            bool e = _grid.IsWalkable(cell.x + 1, cell.y), w = _grid.IsWalkable(cell.x - 1, cell.y);
            bool n = _grid.IsWalkable(cell.x, cell.y + 1), s = _grid.IsWalkable(cell.x, cell.y - 1);
            alongX = e && w;
            return e && w && !n && !s || n && s && !e && !w;
        }

        // ---------------------------------------------------------------- building

        public bool Place(DefenceKind kind, Vector2Int cell)
        {
            var entry = Get(kind);
            if (!CanPlace(kind, cell, out _) || !_economy.TrySpend(entry.Gold)) return false;

            _workshop.TryUse(entry.Parts);
            IsPassage(cell, out bool alongX);

            var piece = new Defence
            {
                Number = _grid.NewId(),
                Kind = kind,
                Tile = cell,
                Place = _grid.CellToWorld(cell),
                Health = entry.Health,
                Charges = entry.Charges,
                AlongX = alongX,
            };
            _data.Pieces.Add(piece);
            Stand(piece);
            Placed?.Invoke(piece);
            return true;
        }

        void Stand(Defence piece)
        {
            piece.Struck = OnStruck;
            _at[piece.Cell] = piece;
            if (piece.IsDoor) _battlefield.Register(piece);
        }

        /// <summary>Half the gold back. The parts are gone.</summary>
        public bool Sell(Vector2Int cell, out int lost)
        {
            lost = 0;
            var piece = At(cell);
            if (piece == null) return false;

            Remove(piece, false);
            int refund = Get(piece.Kind).Gold / 2;
            lost = refund - _rooms.DepositAnywhere(refund);
            return true;
        }

        void OnStruck(Defence door, int amount)
        {
            _battlefield.ReportHit(door, amount);
            if (door.Health <= 0) Remove(door, true);
        }

        void Remove(Defence piece, bool byHero)
        {
            _data.Pieces.Remove(piece);
            _at.Remove(piece.Cell);
            _battlefield.Unregister(piece);
            Removed?.Invoke(piece, byHero);
        }

        // ---------------------------------------------------------------- traps

        void Update()
        {
            if (_grid == null) return;

            float dt = Time.deltaTime;
            bool raid = _battlefield.HasEnemyOf(Side.Dungeon);

            for (int i = _data.Pieces.Count - 1; i >= 0; i--)
            {
                var trap = _data.Pieces[i];
                if (trap.IsDoor) continue;

                trap.Cooldown = Mathf.Max(0f, trap.Cooldown - dt);

                if (raid && SapperNextTo(trap.Cell)) Remove(trap, true);
                else if (trap.Charges <= 0) Rearm(trap);
                else if (raid && trap.Cooldown <= 0f && HeroOn(trap.Cell)) Trigger(trap);
            }
        }

        void Rearm(Defence trap)
        {
            if (trap.Cooldown > 0f || !(trap.Kind == DefenceKind.FireTrap && ByLava(trap.Cell)) && !_workshop.TryUse(1)) return;
            trap.Charges = Get(trap.Kind).Charges;
        }

        bool ByLava(Vector2Int cell)
        {
            foreach (var side in Sides)
                if (_grid.GetTileState(cell.x + side.x, cell.y + side.y) == TileState.Lava) return true;

            return false;
        }

        void Trigger(Defence trap)
        {
            var entry = Get(trap.Kind);
            trap.Charges--;
            trap.Sprung++;
            trap.Cooldown = trap.Charges > 0 ? entry.Reset : RearmSeconds;
            Triggered?.Invoke(trap);

            // Backwards: a hero can leave the battlefield from inside its own TakeDamage.
            for (int i = _battlefield.Combatants.Count - 1; i >= 0; i--)
            {
                var hero = _battlefield.Combatants[i];
                if (hero.Side != Side.Dungeon && !hero.IsStructure && hero.IsAlive && Distance(hero.Cell, trap.Cell) <= entry.Radius)
                    hero.TakeDamage(Mathf.RoundToInt(entry.Damage * TrapFactor), null);
            }
        }

        bool HeroOn(Vector2Int cell)
        {
            foreach (var other in _battlefield.Combatants)
                if (other.Side != Side.Dungeon && !other.IsStructure && other.IsAlive && other.Cell == cell) return true;

            return false;
        }

        bool SapperNextTo(Vector2Int cell)
        {
            foreach (var other in _battlefield.Combatants)
                if (other is HeroAI hero && hero.IsAlive && hero.Kind == HeroKind.Sapper && Distance(hero.CurrentCell, cell) <= 1)
                    return true;

            return false;
        }

        static int Distance(Vector2Int a, Vector2Int b) => Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);

        // ---------------------------------------------------------------- lines of sight

        /// <summary>
        /// Whether something thrown from one tile lands on the other: no rock in between and no
        /// closed door.
        /// </summary>
        public static bool ClearShot(GridManager grid, Defences defences, Vector2Int from, Vector2Int to)
        {
            int steps = Mathf.Max(Mathf.Abs(to.x - from.x), Mathf.Abs(to.y - from.y));
            for (int i = 1; i < steps; i++)
            {
                float t = i / (float)steps;
                var cell = new Vector2Int(Mathf.FloorToInt(from.x + (to.x - from.x) * t + 0.5f),
                                          Mathf.FloorToInt(from.y + (to.y - from.y) * t + 0.5f));
                if (!grid.IsOpen(cell.x, cell.y)) return false;
                if (defences != null && defences.At(cell) is Defence piece && piece.IsDoor) return false;
            }

            return true;
        }
    }
}
