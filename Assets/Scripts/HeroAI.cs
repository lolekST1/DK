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
        public HeroState State { get => _data.State; private set => _data.State = value; }

        public int Health { get => _data.Health; private set => _data.Health = value; }

        public int MaxHealth => _data.MaxHealth;

        /// <summary>
        /// Alive *and* still in the dungeon. A hero that made it back through the gate stops
        /// being a target the same frame: Unity does not destroy it until the end of the
        /// frame, and defenders were otherwise still swinging at something that had left —
        /// which counted the raid as both robbed and repelled.
        /// </summary>
        public bool IsAlive => Health > 0 && !HasEscaped;

        /// <summary>Gold lifted from the vault and not yet carried out.</summary>
        public int CarriedGold { get => _data.CarriedGold; private set => _data.CarriedGold = value; }

        /// <summary>Set once it is back at the gate with the loot. The manager cleans it up.</summary>
        public bool HasEscaped { get => _data.HasEscaped; private set => _data.HasEscaped = value; }

        public HeroKind Kind { get => _data.Kind; private set => _data.Kind = value; }

        /// <summary>Who this is, for as long as they live. Null for one nobody sent.</summary>
        public HeroRecord Record => _data.HasRecord ? _data.Record : null;

        /// <summary>Hurt badly enough to give the whole thing up.</summary>
        public bool IsFleeing { get => _data.IsFleeing; private set => _data.IsFleeing = value; }

        /// <summary>Who has hurt it and by how much, which is what it will remember.</summary>
        public IReadOnlyList<Wound> Wounds => _data.Wounds;

        /// <summary>Where the last blow went, for the view to throw something at.</summary>
        public ICombatant Enemy => _enemy;

        public int Reach => _stats.Reach;

        /// <summary>Counts up with every prayer, and who the last one was for.</summary>
        public int Prayers { get => _data.Prayers; private set => _data.Prayers = value; }
        public HeroAI Blessed { get; private set; }

        Side ICombatant.Side => Side.Hero;

        Vector2Int ICombatant.Cell => CurrentCell;

        Vector3 ICombatant.Position => transform.position;

        bool ICombatant.IsStructure => false;

        public int Id => _data.Id;

        HeroData _data = new HeroData();

        /// <summary>Where its friends may be. Set before <see cref="Configure"/>.</summary>
        public Prison Prison;

        GridManager _grid;
        RoomManager _rooms;
        ResourceManager _economy;
        LooseGold _loose;
        Battlefield _battlefield;
        DungeonHeart _heart;
        Defences _defences;
        GridWalker _walker;

        HeroCatalog.Entry _stats;
        ICombatant _enemy;

        /// <summary>Counts up with every swing, so the view can animate each one.</summary>
        public int Swings { get => _data.Swings; private set => _data.Swings = value; }

        public void Configure(GridManager grid, RoomManager rooms, ResourceManager economy,
                              LooseGold loose, Battlefield battlefield, DungeonHeart heart,
                              HeroKind kind, Vector2Int gateCell, float strength = 1f,
                              Defences defences = null, HeroData saved = null)
        {
            _grid = grid;
            _rooms = rooms;
            _economy = economy;
            _loose = loose;
            _battlefield = battlefield;
            _heart = heart;
            _defences = defences;

            _data = saved ?? new HeroData { Id = grid.NewId(), Kind = kind, Gate = gateCell };
            _stats = HeroCatalog.Get(Kind);
            _walker = new GridWalker(grid, transform, _data)
            {
                MoveSpeed = _stats.MoveSpeed,
            };

            if (saved != null) _data.Place(transform);
            else
            {
                _data.MaxHealth = Mathf.Max(1, Mathf.RoundToInt(_stats.Health * strength));
                _data.Damage = _stats.Damage;
                Health = MaxHealth;
                transform.position = grid.CellToWorld(gateCell);
            }

            if (_battlefield != null && !HasEscaped) _battlefield.Register(this);
        }

        /// <summary>Finds whoever it was fighting, once everybody is back.</summary>
        public void Resume() => _enemy = _battlefield.Find(_data.Enemy);

        /// <summary>What it is in the state of the game, with where it stands brought up to date.</summary>
        public HeroData Store()
        {
            _data.Store(transform);
            _data.Enemy = _enemy != null && _enemy.IsAlive ? _enemy.Id : 0;
            return _data;
        }

        /// <summary>
        /// Makes it somebody, in a company. The company keeps the pace of its slowest until
        /// there is something to run from, so whoever built it to arrive together gets that.
        /// </summary>
        public void Enlist(HeroRecord record, Vector2Int start, float pace, float delay)
        {
            _data.Record = record;
            _data.HasRecord = true;
            _data.Pace = pace;
            _data.DecisionCooldown = delay;

            _data.MaxHealth = Mathf.RoundToInt(_data.MaxHealth * (1f + record.Level * HeroChronicle.HealthPerLevel));
            _data.Damage = Mathf.RoundToInt(_data.Damage * (1f + record.Level * HeroChronicle.DamagePerLevel));
            Health = MaxHealth;
            transform.position = _grid.CellToWorld(start);
        }

        /// <summary>What it was given to come with, against what it should have been.</summary>
        public void Equip(float blade, float sack)
        {
            _data.Damage = Mathf.Max(1, Mathf.RoundToInt(_data.Damage * blade));
            _data.Sack = sack;
        }

        int LootCapacity => Mathf.RoundToInt(_stats.LootCapacity * _data.Sack);

        /// <summary>Just out of a cell, with nothing in mind but the way home.</summary>
        public void Flee()
        {
            Health = Mathf.Max(1, MaxHealth / 3);
            IsFleeing = true;
            BeginEscape();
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
                var wound = _data.Wounds.Find(w => w.By == creature.Id);
                if (wound == null) _data.Wounds.Add(wound = new Wound { By = creature.Id, Kind = creature.Kind });
                wound.Damage += amount;
            }

            // Only somebody with a tale to take home bothers to live to tell it.
            if (IsAlive && !IsFleeing && Record != null && !Record.Stubborn && Order.MayLeave && Health * 4 <= MaxHealth)
            {
                IsFleeing = true;
                BeginEscape();
            }

            if (IsAlive && from != null && from.IsAlive) Order.Struck(this, from);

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
                var byKind = new int[(int)CreatureKind.Turncoat + 1];
                CreatureKind? worst = null;

                foreach (var wound in _data.Wounds)
                {
                    var kind = wound.Kind;
                    byKind[(int)kind] += wound.Damage;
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
            if (_stats.Leaps || _stats.Bribes) TickTricks(dt);

            _walker.MoveSpeed = State == HeroState.Advancing ? Mathf.Min(_stats.MoveSpeed, _data.Pace) : _stats.MoveSpeed;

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

            _data.Prayer -= dt;
            if (_data.Prayer > 0f || _battlefield == null) return;

            HeroAI worst = null;
            foreach (var other in _battlefield.Combatants)
            {
                if (!(other is HeroAI hero) || !hero.IsAlive || hero.Health >= hero.MaxHealth) continue;
                if (!Battlefield.InReach(this, hero, Range)) continue;
                if (worst == null || hero.Health * worst.MaxHealth < worst.Health * hero.MaxHealth) worst = hero;
            }

            if (worst == null) return;

            _data.Prayer = Seconds;
            worst.Mend(_stats.Healing);
            Blessed = worst;
            Prayers++;
        }

        /// <summary>What it is here for, which can change on the way.</summary>
        HeroOrder Order => _data.OnGuard ? HeroOrder.Guard : _stats.GoesForTheHeart || _data.Cornered || _data.Storming ? HeroOrder.Siege : HeroOrder.Robbery;

        public bool IsStorming => _data.Storming;

        /// <summary>Sends it for the heart instead of the gold. Whoever already has some goes home with it.</summary>
        public void Storm() => _data.Storming = CarriedGold <= 0 && !IsFleeing;

        // ---------------------------------------------------------------- keeping a post

        /// <summary>Belongs to a castle, and not to a raid. See <see cref="GuardOrder"/>.</summary>
        public bool IsGuard => _data.OnGuard;

        /// <summary>Where it stands when nothing is the matter.</summary>
        public Vector2Int Post => _data.Post;

        /// <summary>Somewhere else than at its post, for a reason.</summary>
        public bool IsCalled => _data.Called;

        /// <summary>Where it should be right now.</summary>
        internal Vector2Int Station => _data.Called ? _data.Call : _data.Post;

        const float SecondsOnWatch = 12f;

        public void Guard(Vector2Int post)
        {
            _data.OnGuard = true;
            _data.Post = post;
        }

        /// <summary>Sends it to a spot to see what is going on there. It comes back by itself.</summary>
        public void Call(Vector2Int cell)
        {
            _data.Watch = SecondsOnWatch;
            if (_data.Called && _data.Call == cell) return;

            _data.Called = true;
            _data.Call = cell;
            if (State == HeroState.Fighting) return;
            _walker.Stop();
            _data.HasGoal = false;
            _data.DecisionCooldown = 0f;
        }

        /// <summary>On its way to where it should be. False once there, or when there is no way.</summary>
        internal bool TryReturn()
        {
            if (CurrentCell == Station || !_walker.SetPath(Station)) return false;

            _data.Goal = Station;
            _data.HasGoal = true;
            return true;
        }

        internal void KeepWatch()
        {
            _data.Watch -= SecondsPerDecision;
            if (_data.Watch <= 0f) _data.Called = false;
        }

        /// <summary>Everybody who is about, whichever side they are on.</summary>
        internal IReadOnlyList<ICombatant> Company => _battlefield.Combatants;

        internal bool Sees(ICombatant enemy) => Defences.ClearShot(_grid, _defences, CurrentCell, enemy.Cell);

        internal bool CanGetAt(ICombatant enemy) => CanHit(enemy) || _grid.Joined(CurrentCell, enemy.Cell);

        // ---------------------------------------------------------------- what only commanders do

        /// <summary>Counts up with every jump or bribe, and who was bribed last.</summary>
        public int Tricks => _data.Tricks;
        public CreatureAI Bribed { get; private set; }

        /// <summary>At work on the rock in front of it.</summary>
        public bool IsTunnelling => _data.DigTimer > 0f;

        public const float SecondsBetweenLeaps = 7f, SecondsBetweenBribes = 8f, SecondsPerRock = 1.5f;
        const int BribeRange = 5;

        /// <summary>
        /// Clear of whoever got next to it, along floor it could have walked. With nobody
        /// letting it past there is nowhere to jump, which is how it is caught.
        /// </summary>
        bool TryLeap()
        {
            if (_battlefield == null || !_battlefield.TryFindNearestEnemy(this, 1, out _)) return false;

            const int Furthest = 4;
            var here = CurrentCell;
            var best = here;
            int widest = 2;
            var steps = new Dictionary<Vector2Int, int> { [here] = 0 };
            var open = new Queue<Vector2Int>(steps.Keys);
            while (open.Count > 0)
            {
                var at = open.Dequeue();
                int room = NearestEnemy(at);
                if (room > widest)
                {
                    widest = room;
                    best = at;
                }

                if (steps[at] == Furthest) continue;
                foreach (var side in Tunnel.Sides)
                {
                    var next = at + side;
                    if (steps.ContainsKey(next) || !_grid.IsWalkable(next) || NearestEnemy(next) == 0) continue;
                    if (_defences != null && _defences.DoorAgainst(Kind, next) != null) continue;
                    steps[next] = steps[at] + 1;
                    open.Enqueue(next);
                }
            }

            if (best == here) return false;

            _walker.Stop();
            transform.position = _grid.CellToWorld(best);
            _data.Tricks++;
            return true;
        }

        int NearestEnemy(Vector2Int cell)
        {
            int nearest = int.MaxValue;
            foreach (var other in _battlefield.Combatants)
                if (other.Side != Side.Hero && !other.IsStructure && other.IsAlive)
                    nearest = Mathf.Min(nearest, Mathf.Abs(other.Cell.x - cell.x) + Mathf.Abs(other.Cell.y - cell.y));

            return nearest;
        }

        bool TryBribe()
        {
            if (_battlefield == null) return false;

            foreach (var other in _battlefield.Combatants)
            {
                if (!(other is CreatureAI creature) || !Battlefield.InReach(this, creature, BribeRange) || !creature.TakeBribe()) continue;

                Bribed = creature;
                _data.Tricks++;
                return true;
            }

            return false;
        }

        void TickTricks(float dt)
        {
            _data.TrickTimer -= dt;
            if (_data.TrickTimer > 0f) return;

            if (_stats.Leaps && TryLeap()) _data.TrickTimer = SecondsBetweenLeaps;
            else if (_stats.Bribes && TryBribe()) _data.TrickTimer = SecondsBetweenBribes;
        }

        /// <summary>
        /// One stretch of the straightest way to the heart: along the floor as far as it goes,
        /// or through one tile of rock, which he likes better. Worked out afresh every time, so what the keeper builds
        /// or floods on the way is taken into account.
        /// </summary>
        bool TryTunnel()
        {
            const int Floor = 3, Rock = 2;
            var way = Tunnel.Route(_grid, CurrentCell, cell => cell == _heart.Cell, Floor, Rock);
            if (way == null || way.Count == 0) return false;

            int floor = 0;
            while (floor < way.Count && _grid.IsWalkable(way[floor])) floor++;
            if (floor > 0)
            {
                if (!_walker.SetPath(way[floor - 1])) return false;
                _data.Goal = way[floor - 1];
                _data.HasGoal = true;
                return true;
            }

            _data.Goal = way[0];
            _data.DigTimer = SecondsPerRock;
            Swings++;
            return true;
        }

        void TickTunnel(float dt)
        {
            _walker.FaceTowards(_grid.CellToWorld(_data.Goal), dt);
            _data.DigTimer -= dt;
            if (_data.DigTimer > 0f) return;

            _data.DecisionCooldown = 0f;
            if (!_grid.IsDiggable(_data.Goal.x, _data.Goal.y)) return;

            int gold = _grid.DigOut(_data.Goal.x, _data.Goal.y);
            if (gold > 0 && _loose != null) _loose.Drop(_data.Goal, gold);
        }

        const float SecondsPerDecision = 0.5f;

        void TickAdvancing(float dt)
        {
            if (TryFindFight()) return;

            if (IsTunnelling)
            {
                TickTunnel(dt);
                return;
            }

            if (_data.HasGoal && _walker.Advance(dt)) return;

            if (_data.HasGoal)
            {
                _data.HasGoal = false;
                if (Order.Arrive(this)) return;
            }

            _data.DecisionCooldown -= dt;
            if (_data.DecisionCooldown > 0f) return;
            _data.DecisionCooldown = SecondsPerDecision;

            Order.Decide(this);
        }

        void TickFighting(float dt)
        {
            if (_enemy == null || !_enemy.IsAlive || (_battlefield != null && !_battlefield.IsPresent(_enemy)) || !Order.Minds(this, _enemy))
            {
                _enemy = null;
                _walker.Stop();
                _data.HasGoal = false;
                _data.DecisionCooldown = 0f;
                State = (CarriedGold > 0 || IsFleeing) && Order.MayLeave
                    ? HeroState.Escaping
                    : HeroState.Advancing;

                if (State == HeroState.Escaping) BeginEscape();
                return;
            }

            if (CanHit(_enemy))
            {
                _walker.Stop();
                _walker.FaceTowards(_enemy.Position, dt);

                _data.SwingTimer -= dt;
                if (_data.SwingTimer > 0f) return;

                _data.SwingTimer = _stats.AttackInterval;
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
                _data.DecisionCooldown = 0f;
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
            Hit(enemy, _data.Damage);
            if (_stats.Splash <= 0 || _battlefield == null) return;

            for (int i = _battlefield.Combatants.Count - 1; i >= 0; i--)
            {
                var other = _battlefield.Combatants[i];
                if (other.Side == Side.Hero || other.IsStructure || !other.IsAlive || ReferenceEquals(other, enemy)) continue;

                var at = other.Cell;
                if (Mathf.Abs(at.x - cell.x) + Mathf.Abs(at.y - cell.y) <= _stats.Splash) Hit(other, _data.Damage / 2);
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

            if (CurrentCell == _data.Gate)
            {
                HasEscaped = true;
                if (_battlefield != null) _battlefield.Unregister(this);
                return;
            }

            // No way home: the roof came down behind it, or it was in here before the gate was.
            // It will not wait to starve.
            if (_walker.SetPath(_data.Gate)) return;
            _data.Cornered = true;
            IsFleeing = false;
            State = HeroState.Advancing;
        }

        // ---------------------------------------------------------------- helpers

        internal void BeginEscape()
        {
            State = HeroState.Escaping;
            _enemy = null;
            _data.HasGoal = false;
            _walker.SetPath(_data.Gate);
        }

        /// <summary>The way home it had no hope of is open again.</summary>
        internal bool TryLeaveCorner()
        {
            if (!_data.Cornered || !_walker.SetPath(_data.Gate)) return false;

            _data.Cornered = false;
            BeginEscape();
            return true;
        }

        internal bool TryFreeCaptive()
        {
            if (CurrentCell != _data.Goal || Prison == null || Prison.CaptiveAt(_data.Goal) == null) return false;

            Prison.Free(_data.Goal);
            return true;
        }

        /// <summary>Helps itself where it stands, and is off with it. Another may have been here first.</summary>
        internal bool TryRob()
        {
            if (CurrentCell != _data.Goal || Rob(_data.Goal) <= 0) return false;

            BeginEscape();
            return true;
        }

        /// <summary>
        /// Walks at the heart, and starts swinging once it is next to it. The heart is a
        /// structure, so it never turns up in an ordinary enemy search — it has to be asked
        /// for by name, and only what came for it does that.
        /// </summary>
        internal bool TrySiegeHeart()
        {
            if (_heart == null || !_heart.IsAlive) return false;

            if (Battlefield.InReach(this, _heart)) return Engage(_heart);
            if (_stats.Tunnels) return TryTunnel();
            if (!_walker.SetPath(_heart.Cell)) return false;

            _data.Goal = _heart.Cell;
            _data.HasGoal = true;
            return true;
        }

        /// <summary>Friends before gold, for everybody who has any. A thief works alone.</summary>
        internal bool TrySelectCaptive()
        {
            if (Prison == null || !_stats.FightsBack) return false;

            foreach (var captive in Prison.Captives)
            {
                if (!_walker.SetPath(captive.Cell)) continue;
                _data.Goal = captive.Cell;
                _data.HasGoal = true;
                return true;
            }

            return false;
        }

        /// <summary>Nearest vault tile that actually has gold on it and can be walked to.</summary>
        internal bool TrySelectVault()
        {
            if (_rooms == null) return false;

            var from = CurrentCell;
            var best = new Vector2Int(-1, -1);
            int bestDistance = int.MaxValue;

            foreach (var tile in _rooms.StorageTiles)
            {
                if (_rooms.GetStoredGold(tile.x, tile.y) <= 0) continue;

                int distance = Mathf.Abs(tile.x - from.x) + Mathf.Abs(tile.y - from.y);
                if (distance >= bestDistance) continue;

                bestDistance = distance;
                best = tile;
            }

            // A thief is not proud: a heap left lying about is easier than a vault.
            if (Kind == HeroKind.Thief && _loose != null)
            {
                _loose.CollectPiles(from, 0, _piles);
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

            _data.Goal = best;
            _data.HasGoal = true;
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
                int taken = Mathf.Min(heap, LootCapacity - CarriedGold);
                _loose.Drop(cell, heap - taken);
                CarriedGold += taken;
                return taken;
            }

            int available = _rooms != null ? _rooms.GetStoredGold(cell.x, cell.y) : 0;
            int wanted = Mathf.Min(available, LootCapacity - CarriedGold);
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
            _minds ??= other => Order.Minds(this, other);
            if (!_battlefield.TryFindNearestEnemy(this, _stats.AlertRange, false, out var enemy, _minds)) return false;

            return Engage(enemy);
        }

        // Kept, because it is asked about every frame.
        System.Predicate<ICombatant> _minds;

        bool Engage(ICombatant enemy)
        {
            if (enemy == null || !enemy.IsAlive) return false;
            if (!CanHit(enemy) && !_walker.SetPath(enemy.Cell)) return false;

            // Stepping into a fight restarts the swing clock; switching targets inside one
            // never does. TakeDamage re-engages on whoever landed the last blow, so a hero with
            // several defenders on him used to get a free swing for every hit he took: his
            // damage output scaled with the size of the crowd, and outnumbering him made him
            // stronger. The Lord could clear a full garrison on his own that way.
            if (State != HeroState.Fighting) _data.SwingTimer = 0f;

            _data.DigTimer = 0f;
            _enemy = enemy;
            State = HeroState.Fighting;
            return true;
        }
    }
}
