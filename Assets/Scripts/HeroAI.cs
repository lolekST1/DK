using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    public enum HeroState
    {
        Advancing,
        Fighting,
        Escaping,
    }

    /// <summary>
    /// A hero raiding the dungeon. It walks to the nearest vault tile with gold in it, helps
    /// itself, and carries the loot back out through the gate it came in by. Anything on the
    /// dungeon's side that gets in the way is fought on the spot.
    ///
    /// It steals rather than destroys, so a raid is a loss the player can see in the gold
    /// counter and answer by housing more creatures — no game-over state, and no separate
    /// screen to explain what just happened. Kill it before it reaches the gate and the loot
    /// falls on the floor for the imps to carry back.
    /// </summary>
    public class HeroAI : MonoBehaviour, ICombatant
    {
        public HeroState State { get; private set; } = HeroState.Advancing;

        public int Health { get; private set; }

        public int MaxHealth => _stats.Health;

        /// <summary>
        /// Alive *and* still in the dungeon. A hero that made it back through the gate stops
        /// being a target the same frame: Unity does not destroy it until the end of the
        /// frame, and defenders were otherwise still swinging at something that had left —
        /// which counted the raid as both robbed and repelled.
        /// </summary>
        public bool IsAlive => Health > 0 && !HasEscaped;

        /// <summary>Gold lifted from the vault and not yet carried out.</summary>
        public int CarriedGold { get; private set; }

        /// <summary>Set once it is back at the gate with the loot. The manager cleans it up.</summary>
        public bool HasEscaped { get; private set; }

        public HeroKind Kind { get; private set; } = HeroKind.Knight;

        /// <summary>Who this is, for as long as they live. Null for one nobody sent.</summary>
        public HeroRecord Record { get; private set; }

        /// <summary>Hurt badly enough to give the whole thing up.</summary>
        public bool IsFleeing { get; private set; }

        /// <summary>Who has hurt it and by how much, which is what it will remember.</summary>
        public IReadOnlyDictionary<CreatureAI, int> Wounds => _wounds;

        /// <summary>Where the last blow went, for the view to throw something at.</summary>
        public ICombatant Enemy => _enemy;

        public int Reach => _stats.Reach;

        /// <summary>Counts up with every prayer, and who the last one was for.</summary>
        public int Prayers { get; private set; }
        public HeroAI Blessed { get; private set; }

        Side ICombatant.Side => Side.Hero;

        Vector2Int ICombatant.Cell => CurrentCell;

        Vector3 ICombatant.Position => transform.position;

        bool ICombatant.IsStructure => false;

        GridManager _grid;
        RoomManager _rooms;
        ResourceManager _economy;
        LooseGold _loose;
        Battlefield _battlefield;
        DungeonHeart _heart;
        Defences _defences;
        GridWalker _walker;

        readonly Dictionary<CreatureAI, int> _wounds = new Dictionary<CreatureAI, int>();
        float _pace = float.MaxValue;
        float _prayer;

        HeroCatalog.Entry _stats;
        ICombatant _enemy;
        Vector2Int _gateCell;
        Vector2Int _goal;
        bool _hasGoal;
        float _swingTimer;
        float _decisionCooldown;

        /// <summary>Counts up with every swing, so the view can animate each one.</summary>
        public int Swings { get; private set; }

        public void Configure(GridManager grid, RoomManager rooms, ResourceManager economy,
                              LooseGold loose, Battlefield battlefield, DungeonHeart heart,
                              HeroKind kind, Vector2Int gateCell, float strength = 1f)
        {
            _grid = grid;
            _rooms = rooms;
            _economy = economy;
            _loose = loose;
            _battlefield = battlefield;
            _heart = heart;

            Kind = kind;
            _stats = HeroCatalog.Get(kind);
            _stats.Health = Mathf.Max(1, Mathf.RoundToInt(_stats.Health * strength));
            Health = _stats.Health;

            _gateCell = gateCell;
            transform.position = grid.CellToWorld(gateCell);

            _walker = new GridWalker(grid, transform)
            {
                MoveSpeed = _stats.MoveSpeed,
            };

            if (_battlefield != null) _battlefield.Register(this);
        }

        /// <summary>
        /// Makes it somebody, in a company. The company keeps the pace of its slowest until
        /// there is something to run from, so whoever built it to arrive together gets that.
        /// </summary>
        public void Enlist(HeroRecord record, Defences defences, Vector2Int start, float pace, float delay)
        {
            Record = record;
            _defences = defences;
            _pace = pace;
            _decisionCooldown = delay;

            _stats.Health = Mathf.RoundToInt(_stats.Health * (1f + record.Level * HeroChronicle.HealthPerLevel));
            _stats.Damage = Mathf.RoundToInt(_stats.Damage * (1f + record.Level * HeroChronicle.DamagePerLevel));
            Health = _stats.Health;
            transform.position = _grid.CellToWorld(start);
        }

        void OnDestroy()
        {
            if (_battlefield != null) _battlefield.Unregister(this);
        }

        public Vector2Int CurrentCell => _grid.WorldToCell(transform.position);

        public void TakeDamage(int amount, ICombatant from)
        {
            if (amount <= 0 || !IsAlive) return;

            Health = Mathf.Max(0, Health - amount);
            if (_battlefield != null) _battlefield.ReportHit(this, amount);

            if (from is CreatureAI creature)
            {
                _wounds.TryGetValue(creature, out int before);
                _wounds[creature] = before + amount;
            }

            // Only somebody with a tale to take home bothers to live to tell it.
            if (IsAlive && !IsFleeing && Record != null && !Record.Stubborn && !_stats.GoesForTheHeart && Health * 4 <= MaxHealth)
            {
                IsFleeing = true;
                BeginEscape();
            }

            // Turn on whatever hit it, unless it is already carrying loot — then the gate
            // matters more than the fight, and it will only stop for whatever blocks the way.
            // A thief never turns at all: catching it is the whole problem it poses.
            if (IsAlive && _stats.FightsBack && !IsFleeing && CarriedGold <= 0 && from != null && from.IsAlive)
                Engage(from);
        }

        /// <summary>The kind that did most of the damage, or null.</summary>
        public CreatureKind? Tormentor
        {
            get
            {
                var byKind = new int[CreatureCatalog.All.Length];
                CreatureKind? worst = null;

                foreach (var wound in _wounds)
                {
                    var kind = wound.Key.Kind;
                    byKind[(int)kind] += wound.Value;
                    if (worst == null || byKind[(int)kind] > byKind[(int)worst.Value]) worst = kind;
                }

                return worst;
            }
        }

        /// <summary>Takes a priest's help. Returns what went in.</summary>
        public int Mend(int amount)
        {
            int before = Health;
            if (IsAlive) Health = Mathf.Min(MaxHealth, Health + amount);
            return Health - before;
        }

        /// <summary>
        /// Everything it is carrying falls where it died, for the imps to carry back. Called by
        /// the manager, which owns the roster and the cleanup.
        /// </summary>
        public int DropLoot()
        {
            int carried = CarriedGold;
            CarriedGold = 0;

            if (carried > 0 && _loose != null) _loose.Drop(CurrentCell, carried);
            return carried;
        }

        // ---------------------------------------------------------------- loop

        void Update()
        {
            if (_grid == null || !IsAlive) return;

            float dt = Time.deltaTime;

            if (_stats.Healing > 0) TickPrayers(dt);

            _walker.MoveSpeed = State == HeroState.Advancing ? Mathf.Min(_stats.MoveSpeed, _pace) : _stats.MoveSpeed;

            // Whatever it was on its way to do, it does not get there through a closed door.
            if (_walker.HasPath && DoorAhead() && State != HeroState.Fighting) return;

            switch (State)
            {
                case HeroState.Advancing:
                    TickAdvancing(dt);
                    break;
                case HeroState.Fighting:
                    TickFighting(dt);
                    break;
                case HeroState.Escaping:
                    TickEscaping(dt);
                    break;
            }
        }

        /// <summary>Turns on the door in front of it, if there is one it cannot simply open.</summary>
        bool DoorAhead()
        {
            var next = _walker.NextCell;
            if (_defences == null || next == CurrentCell) return false;

            var door = _defences.DoorAgainst(Kind, next);
            return door != null && Engage(door);
        }

        void TickPrayers(float dt)
        {
            const int Range = 4;
            const float Seconds = 2f;

            _prayer -= dt;
            if (_prayer > 0f || _battlefield == null) return;

            HeroAI worst = null;
            foreach (var other in _battlefield.Combatants)
            {
                if (!(other is HeroAI hero) || !hero.IsAlive || hero.Health >= hero.MaxHealth) continue;
                if (!Battlefield.InReach(this, hero, Range)) continue;
                if (worst == null || hero.Health * worst.MaxHealth < worst.Health * hero.MaxHealth) worst = hero;
            }

            if (worst == null) return;

            _prayer = Seconds;
            worst.Mend(_stats.Healing);
            Blessed = worst;
            Prayers++;
        }

        void TickAdvancing(float dt)
        {
            if (TryFindFight()) return;

            if (_hasGoal && _walker.Advance(dt)) return;

            if (_hasGoal)
            {
                _hasGoal = false;

                // Arrived. Either at the heart it is besieging, or at the vault tile it came
                // for — and a tile another hero may have already emptied.
                if (_stats.GoesForTheHeart)
                {
                    if (TrySiegeHeart()) return;
                }
                else if (Rob(_goal) > 0)
                {
                    BeginEscape();
                    return;
                }
            }

            _decisionCooldown -= dt;
            if (_decisionCooldown > 0f) return;
            _decisionCooldown = 0.5f;

            if (_stats.GoesForTheHeart)
            {
                // No loot, no leaving: it came for the heart and stays until one of them is
                // finished. Standing still is right if it cannot reach it — the defenders will
                // come to it, which is the fight either way.
                TrySiegeHeart();
                return;
            }

            if (TrySelectVault()) return;

            // Nothing left worth stealing. Go home rather than stand in the corridor.
            BeginEscape();
        }

        void TickFighting(float dt)
        {
            if (_enemy == null || !_enemy.IsAlive || (_battlefield != null && !_battlefield.IsPresent(_enemy)))
            {
                _enemy = null;
                _walker.Stop();
                _hasGoal = false;
                _decisionCooldown = 0f;
                State = (CarriedGold > 0 || IsFleeing) && !_stats.GoesForTheHeart
                    ? HeroState.Escaping
                    : HeroState.Advancing;

                if (State == HeroState.Escaping) BeginEscape();
                return;
            }

            if (CanHit(_enemy))
            {
                _walker.Stop();
                _walker.FaceTowards(_enemy.Position, dt);

                _swingTimer -= dt;
                if (_swingTimer > 0f) return;

                _swingTimer = _stats.AttackInterval;
                Swings++;
                Strike(_enemy);
                return;
            }

            // The next step is a door: that has to go first.
            if (_walker.HasPath && DoorAhead()) return;
            if (_walker.Advance(dt)) return;

            if (!_walker.SetPath(_enemy.Cell))
            {
                _enemy = null;
                _decisionCooldown = 0f;
                State = HeroState.Advancing;
            }
        }

        /// <summary>Near enough, and nothing in the way of what it throws.</summary>
        bool CanHit(ICombatant enemy) =>
            Battlefield.InReach(this, enemy) ||
            _stats.Reach > 1 && Battlefield.InReach(this, enemy, _stats.Reach) &&
            Defences.ClearShot(_grid, _defences, CurrentCell, enemy.Cell);

        void Strike(ICombatant enemy)
        {
            if (enemy is Defence)
            {
                enemy.TakeDamage(_stats.Demolition, this);
                return;
            }

            var cell = enemy.Cell;
            Hit(enemy, _stats.Damage);
            if (_stats.Splash <= 0 || _battlefield == null) return;

            for (int i = _battlefield.Combatants.Count - 1; i >= 0; i--)
            {
                var other = _battlefield.Combatants[i];
                if (other.Side == Side.Hero || other.IsStructure || !other.IsAlive || ReferenceEquals(other, enemy)) continue;

                var at = other.Cell;
                if (Mathf.Abs(at.x - cell.x) + Mathf.Abs(at.y - cell.y) <= _stats.Splash) Hit(other, _stats.Damage / 2);
            }
        }

        void Hit(ICombatant enemy, int damage)
        {
            // Came armed for this one.
            if (Record != null && Record.Grudge.HasValue && enemy is CreatureAI creature && creature.Kind == Record.Grudge.Value)
                damage = Mathf.RoundToInt(damage * HeroChronicle.GrudgeDamage);

            enemy.TakeDamage(damage, this);
        }

        void TickEscaping(float dt)
        {
            // Only stops for something standing between it and the door, and running for its
            // life not even for that.
            if (_enemy == null && !IsFleeing && _battlefield != null &&
                _battlefield.TryFindNearestEnemy(this, 1, out var blocker))
            {
                Engage(blocker);
                return;
            }

            if (_walker.Advance(dt)) return;

            if (CurrentCell == _gateCell)
            {
                HasEscaped = true;
                if (_battlefield != null) _battlefield.Unregister(this);
                return;
            }

            // Could not path home — the dungeon was dug out from under it. Stand and fight.
            if (!_walker.SetPath(_gateCell) && TryFindFight()) IsFleeing = false;
        }

        // ---------------------------------------------------------------- helpers

        void BeginEscape()
        {
            State = HeroState.Escaping;
            _enemy = null;
            _hasGoal = false;
            _walker.SetPath(_gateCell);
        }

        /// <summary>
        /// Walks at the heart, and starts swinging once it is next to it. The heart is a
        /// structure, so it never turns up in an ordinary enemy search — it has to be asked
        /// for by name, and only what came for it does that.
        /// </summary>
        bool TrySiegeHeart()
        {
            if (_heart == null || !_heart.IsAlive) return false;

            if (Battlefield.InReach(this, _heart)) return Engage(_heart);
            if (!_walker.SetPath(_heart.Cell)) return false;

            _goal = _heart.Cell;
            _hasGoal = true;
            return true;
        }

        /// <summary>Nearest vault tile that actually has gold on it and can be walked to.</summary>
        bool TrySelectVault()
        {
            if (_rooms == null) return false;

            var from = CurrentCell;
            var best = new Vector2Int(-1, -1);
            int bestDistance = int.MaxValue;

            for (int x = 0; x < _grid.Width; x++)
            for (int z = 0; z < _grid.Depth; z++)
            {
                if (_rooms.GetStoredGold(x, z) <= 0) continue;

                int distance = Mathf.Abs(x - from.x) + Mathf.Abs(z - from.y);
                if (distance >= bestDistance) continue;

                bestDistance = distance;
                best = new Vector2Int(x, z);
            }

            // A thief is not proud: a heap left lying about is easier than a vault.
            if (Kind == HeroKind.Thief && _loose != null)
            {
                _loose.CollectPiles(from, null, _piles);
                foreach (var pile in _piles)
                {
                    if (_loose.AmountAt(pile) < WorthStooping) continue;

                    int distance = Mathf.Abs(pile.x - from.x) + Mathf.Abs(pile.y - from.y);
                    if (distance < bestDistance && _walker.SetPath(pile))
                    {
                        bestDistance = distance;
                        best = pile;
                    }

                    break;
                }
            }

            if (bestDistance == int.MaxValue) return false;
            if (!_walker.SetPath(best)) return false;

            _goal = best;
            _hasGoal = true;
            return true;
        }

        const int WorthStooping = 40;
        readonly List<Vector2Int> _piles = new List<Vector2Int>();

        /// <summary>Takes what it can carry off one vault tile, or off the floor.</summary>
        int Rob(Vector2Int cell)
        {
            if (Kind == HeroKind.Thief && _loose != null && _loose.AmountAt(cell) > 0)
            {
                int heap = _loose.Take(cell);
                int taken = Mathf.Min(heap, _stats.LootCapacity - CarriedGold);
                _loose.Drop(cell, heap - taken);
                CarriedGold += taken;
                return taken;
            }

            int available = _rooms != null ? _rooms.GetStoredGold(cell.x, cell.y) : 0;
            int wanted = Mathf.Min(available, _stats.LootCapacity - CarriedGold);
            if (wanted <= 0) return 0;

            // Withdraw drains the treasuries before the heart, which is not where this hero is
            // standing — but the gold is fungible and the tile it robbed is the one the player
            // watched it walk to, so the visible story and the books still agree.
            if (_economy == null || !_economy.TrySpend(wanted)) return 0;

            CarriedGold += wanted;
            return wanted;
        }

        bool TryFindFight()
        {
            if (_battlefield == null || !_stats.FightsBack) return false;
            if (!_battlefield.TryFindNearestEnemy(this, _stats.AlertRange, out var enemy)) return false;

            return Engage(enemy);
        }

        bool Engage(ICombatant enemy)
        {
            if (enemy == null || !enemy.IsAlive) return false;
            if (!CanHit(enemy) && !_walker.SetPath(enemy.Cell)) return false;

            // Stepping into a fight restarts the swing clock; switching targets inside one
            // never does. TakeDamage re-engages on whoever landed the last blow, so a hero with
            // several defenders on him used to get a free swing for every hit he took: his
            // damage output scaled with the size of the crowd, and outnumbering him made him
            // stronger. The Lord could clear a full garrison on his own that way.
            if (State != HeroState.Fighting) _swingTimer = 0f;

            _enemy = enemy;
            State = HeroState.Fighting;
            return true;
        }
    }
}
