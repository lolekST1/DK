using System;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    public enum CreatureState
    {
        Idle,
        GoingToLair,
        Sleeping,
        Eating,
        Wandering,
        Working,
        Rallying,
        Fighting,
        Leaving,
        Held,
    }

    /// <summary>
    /// A creature that walked in through the portal. It has needs, and the dungeon either meets
    /// them or watches it leave: a lair of its own away from those it cannot stand, something to
    /// eat, and its wages. Whatever is left of its time goes into work, which it takes from the
    /// <see cref="JobBoard"/> and knows nothing about beyond where to stand.
    /// </summary>
    public class CreatureAI : MonoBehaviour, ICombatant, IGrabbable
    {
        public CreatureKind Kind { get; private set; } = CreatureKind.Beetle;

        public CreatureState State { get; private set; } = CreatureState.Idle;

        /// <summary>Its name, its quirk and what it has lived through. Null in a bare simulation.</summary>
        public Soul Soul { get; private set; }

        /// <summary>0 = fresh, 1 = has to sleep.</summary>
        public float Fatigue { get; private set; }

        /// <summary>0 = fed, 1 = starving.</summary>
        public float Hunger { get; private set; }

        /// <summary>
        /// True while it wants its lair: tired, or hurt badly enough to go and mend. Wounds
        /// only close in a lair, so a beaten-up garrison heading to bed between raids is the
        /// dungeon repairing itself.
        /// </summary>
        public bool WantsRest => Fatigue >= 1f || Health * 2 <= MaxHealth;

        /// <summary>Goes looking before it is starving, so a full larder never shows as a complaint.</summary>
        public bool WantsFood => _larder != null && Hunger >= 0.75f;

        /// <summary>0 = content, 1 = walking out of the portal.</summary>
        public float Anger { get; private set; }

        /// <summary>What it is angry about, or null.</summary>
        public string Complaint =>
            MissedPaydays > 0 ? T("unpaid", "zaległa wypłata") :
            !HasLair ? T("nowhere to sleep", "brak legowiska") :
            _larder != null && Hunger >= 1f ? T("nothing to eat", "brak jedzenia") :
            _feuding ? T("sleeps next to a " + CreatureCatalog.NameOf(_stats.Dislikes).ToLowerInvariant(), "legowisko obok " + OfOne(_stats.Dislikes)) : null;

        public int MissedPaydays { get; private set; }

        /// <summary>Set once it has reached the portal and should be removed from the roster.</summary>
        public bool HasLeft { get; private set; }

        /// <summary>The complaint that was one too many.</summary>
        public string LeaveReason { get; private set; }

        public bool HasLair => _rooms != null && _rooms.HasLair(this);

        public int Health { get; private set; }

        /// <summary>Levels taken in a training room. Each one is worth
        /// <see cref="CreatureCatalog.BonusPerLevel"/> of health and damage.</summary>
        public int Level { get; private set; }

        /// <summary>Seconds of training banked towards the next level.</summary>
        public float TrainingProgress { get; private set; }

        float LevelMultiplier => 1f + Level * CreatureCatalog.BonusPerLevel;

        public int MaxHealth => Mathf.RoundToInt(_stats.Health * LevelMultiplier * (Soul != null ? Soul.Health : 1f));

        public int Damage => Mathf.RoundToInt(_stats.Damage * LevelMultiplier * (Soul != null ? Soul.Damage : 1f));

        public int Wage => Mathf.RoundToInt(_stats.Wage * (Soul != null ? Soul.Wage : 1f));

        public JobKind Favourite => _stats.Favourite;

        /// <summary>What it is doing in the room it stands in, or None while it is on its way there.</summary>
        public JobKind CurrentJob => State == CreatureState.Working && !_walker.HasPath ? _job.Kind : JobKind.None;

        public bool IsAlive => Health > 0;

        Side ICombatant.Side => Side.Dungeon;

        Vector2Int ICombatant.Cell => CurrentCell;

        Vector3 ICombatant.Position => transform.position;

        bool ICombatant.IsStructure => false;

        /// <summary>How long a rallied creature holds where it was called to.</summary>
        public const float RallySeconds = 20f;

        const float MealSeconds = 2.5f;

        GridManager _grid;
        GridWalker _walker;
        Battlefield _battlefield;
        ICombatant _enemy;
        RoomManager _rooms;
        JobBoard _jobs;
        Larder _larder;
        Defences _defences;

        CreatureCatalog.Entry _stats;
        Job _job;
        Vector2Int _seat, _meal;
        Vector2Int _fallbackHome;
        bool _feuding;
        float _feudTimer;
        float _mealTimer;
        float _rallyTimer;
        float _decisionCooldown;
        float _swingTimer;
        float _chaseRepath;
        float _mendPool;
        float _hustle;
        int _wanderSeed;

        static int _spawnOrder;

        /// <summary>
        /// Called when a run restarts. The counter seeds wandering, and leaving it running
        /// across a scene reload would make two runs of the same map differ for no reason.
        /// </summary>
        public static void ResetSpawnOrder() => _spawnOrder = 0;

        /// <summary>What is left out does not exist for it: no board, no work; no larder, no hunger.</summary>
        public void Configure(GridManager grid, RoomManager rooms, Battlefield battlefield, CreatureKind kind,
                              Vector2Int spawnCell, JobBoard jobs = null, Larder larder = null,
                              Defences defences = null, Soul soul = null)
        {
            _grid = grid;
            _rooms = rooms;
            _battlefield = battlefield;
            _jobs = jobs;
            _larder = larder;
            _defences = defences;
            Soul = soul;
            Kind = kind;
            _stats = CreatureCatalog.Get(kind);
            _fallbackHome = grid.IsWalkable(spawnCell) ? spawnCell : grid.BaseCell;
            if (_rooms != null) _rooms.RegisterWorker(this, _fallbackHome);

            _walker = new GridWalker(grid, transform) { MoveSpeed = _stats.MoveSpeed };

            Health = MaxHealth;
            if (_battlefield != null) _battlefield.Register(this);

            // Derived from the spawn, not from GetHashCode. Object hash codes are not
            // guaranteed to repeat between runs, and the headless suite leans on the whole
            // simulation being reproducible — a wander that differs run to run turns a timing
            // assertion into a coin toss.
            _wanderSeed = 9781 + (++_spawnOrder) * 6151 + spawnCell.x * 8191 + spawnCell.y * 131071;
            transform.position = grid.CellToWorld(_fallbackHome);
        }

        void OnDestroy()
        {
            LeaveWork();
            if (_rooms != null) _rooms.UnregisterWorker(this);
            if (_battlefield != null) _battlefield.Unregister(this);
        }

        /// <summary>Takes a hit. A creature that dies is cleaned up by the manager.</summary>
        public void TakeDamage(int amount, ICombatant from)
        {
            if (amount <= 0 || !IsAlive) return;

            Health = Mathf.Max(0, Health - amount);
            if (_battlefield != null) _battlefield.ReportHit(this, amount);

            // Being hit is reason enough to stop sleeping and turn round.
            if (IsAlive && State != CreatureState.Leaving && from != null && from.IsAlive)
                Engage(from);
        }

        public Vector2Int CurrentCell => _grid.WorldToCell(transform.position);

        /// <summary>Where it sleeps: its lair if it has claimed one, otherwise the portal.</summary>
        public Vector2Int HomeCell => _rooms != null ? _rooms.HomeFor(this, IsPeaceful) : _fallbackHome;

        // ---------------------------------------------------------------- payroll

        /// <summary>Payday came and the vault covered it.</summary>
        public void OnPaid()
        {
            MissedPaydays = 0;
        }

        /// <summary>Payday came and the vault did not cover it.</summary>
        public void OnUnpaid()
        {
            MissedPaydays++;
            Annoy(CreatureCatalog.AngerPerMissedWage);
            if (MissedPaydays == 1 && Soul != null) Soul.Remember(T("Went unpaid", "Dzień bez wypłaty"));
        }

        void Annoy(float amount) => Anger = Mathf.Clamp01(Anger + amount * (Soul != null ? Soul.Temper : 1f));

        // ---------------------------------------------------------------- loop

        void Update()
        {
            if (_grid == null) return;

            // A dead creature stops on the spot, the way HeroAI does. The manager clears it
            // out on its next pass, and Unity's Destroy only takes effect at the end of the
            // frame — without this it keeps swinging from beyond the grave in between.
            if (!IsAlive || State == CreatureState.Held) return;

            float dt = Time.deltaTime;

            _hustle = Mathf.Max(0f, _hustle - dt);
            _walker.MoveSpeed = _stats.MoveSpeed * Hustle;

            UpdateNeeds(dt);

            switch (State)
            {
                case CreatureState.Idle:
                    TickIdle();
                    break;
                case CreatureState.GoingToLair:
                    TickGoingToLair(dt);
                    break;
                case CreatureState.Sleeping:
                    TickSleeping(dt);
                    break;
                case CreatureState.Eating:
                    TickEating(dt);
                    break;
                case CreatureState.Wandering:
                    TickWandering(dt);
                    break;
                case CreatureState.Working:
                    TickWorking(dt);
                    break;
                case CreatureState.Rallying:
                    TickRallying(dt);
                    break;
                case CreatureState.Fighting:
                    TickFighting(dt);
                    break;
                case CreatureState.Leaving:
                    TickLeaving(dt);
                    break;
            }
        }

        void UpdateNeeds(float dt)
        {
            // Wages, food and sleep can wait while there is a hero in the dungeon.
            if (State == CreatureState.Leaving || State == CreatureState.Fighting) return;

            if (State == CreatureState.Sleeping)
                Fatigue = Mathf.Clamp01(Fatigue - _stats.RestPerSecond * dt);
            else
                Fatigue = Mathf.Clamp01(Fatigue + _stats.FatiguePerSecond * (Soul != null ? Soul.Fatigue : 1f) * dt);

            if (_larder != null && State != CreatureState.Sleeping)
                Hunger = Mathf.Clamp01(Hunger + _stats.HungerPerSecond * (Soul != null ? Soul.Hunger : 1f) * dt);

            _feudTimer -= dt;
            if (_feudTimer <= 0f)
            {
                _feudTimer = 2f;
                // Asking is what claims a free lair, and a creature at work never gets round to it.
                var home = HomeCell;
                _feuding = HasLair && Near(home, other => other.Kind == _stats.Dislikes);

                // It moves out by itself if there is anywhere better. Whether there is comes
                // down to the player having put lairs in more than one place.
                if (_feuding && _rooms.TryMoveHome(this, IsPeaceful))
                {
                    _feuding = false;
                    if (State == CreatureState.Sleeping || State == CreatureState.GoingToLair) Rethink();
                }
            }

            bool starving = _larder != null && Hunger >= 1f;
            if (!HasLair) Annoy(CreatureCatalog.HomelessAngerPerSecond * dt);
            if (starving) Annoy(CreatureCatalog.StarvingAngerPerSecond * dt);
            if (_feuding) Annoy(CreatureCatalog.FeudAngerPerSecond * dt);
            if (HasLair && !starving && !_feuding && MissedPaydays == 0)
                Anger = Mathf.Clamp01(Anger - CreatureCatalog.CalmPerSecond * dt);

            if (Anger >= 1f) BeginLeaving();
        }

        /// <summary>A lair with nobody near it who would mind, on either side.</summary>
        bool IsPeaceful(Vector2Int lair) => !Near(lair, other =>
            other.Kind == _stats.Dislikes || CreatureCatalog.Get(other.Kind).Dislikes == Kind);

        bool Near(Vector2Int lair, Predicate<CreatureAI> who)
        {
            const int Range = CreatureCatalog.FeudRange;

            for (int x = -Range; x <= Range; x++)
            for (int z = -Range; z <= Range; z++)
                if (_rooms.LairOwner(new Vector2Int(lair.x + x, lair.y + z)) is CreatureAI other && other != this && who(other))
                    return true;

            return false;
        }

        void BeginLeaving()
        {
            LeaveReason = Complaint ?? T("had enough", "wyczerpana cierpliwość");
            LeaveWork();
            State = CreatureState.Leaving;
            _walker.Stop();

            if (_rooms != null && _rooms.HasPortal) _walker.SetPath(_rooms.PortalCell);
        }

        /// <summary>Back to deciding, straight away.</summary>
        void Rethink()
        {
            LeaveWork();
            State = CreatureState.Idle;
            _decisionCooldown = 0f;
        }

        void TickIdle()
        {
            // Ahead of the cooldown on purpose. Idling is paced so creatures do not re-plan
            // every frame, but a hero in the dungeon is not something to get round to in a
            // second and a bit — that pause read as creatures standing about during a raid.
            if (TryFindFight()) return;

            _decisionCooldown -= Time.deltaTime;
            if (_decisionCooldown > 0f) return;
            _decisionCooldown = 0.4f;

            // Reading home is also what moves a creature into a lair the player just built.
            var home = HomeCell;

            if (WantsRest && HasLair)
            {
                if (CurrentCell == home)
                {
                    State = CreatureState.Sleeping;
                    return;
                }

                if (_walker.SetPath(home))
                {
                    State = CreatureState.GoingToLair;
                    return;
                }
            }

            if (WantsFood && _larder.TryFindMeal(CurrentCell, out _meal) && _walker.SetPath(_meal))
            {
                _mealTimer = 0f;
                State = CreatureState.Eating;
                return;
            }

            // Work comes after sleep and food and before idling about.
            if (_jobs != null && _jobs.TryAssign(this, out var job, out var seat) && StartWork(job, seat)) return;

            if (TryPickWanderTarget()) State = CreatureState.Wandering;
        }

        void TickGoingToLair(float dt)
        {
            if (TryFindFight()) return;

            if (!HasLair)
            {
                State = CreatureState.Idle;
                return;
            }

            if (_walker.Advance(dt)) return;

            State = CurrentCell == HomeCell ? CreatureState.Sleeping : CreatureState.Idle;
        }

        void TickSleeping(float dt)
        {
            // Worth waking up for.
            if (TryFindFight()) return;

            Mend(dt);

            // A lair sold out from under it wakes it up, which is the player's problem.
            if (!HasLair || (Fatigue <= 0f && Health >= MaxHealth)) Rethink();
        }

        /// <summary>
        /// Closes wounds, in whole points so the health readout stays an integer. Only ever
        /// called from a lair — a creature that cannot get to bed does not recover.
        /// </summary>
        void Mend(float dt)
        {
            if (Health >= MaxHealth) return;

            _mendPool += _stats.HealPerSecond * (Soul != null ? Soul.Mending : 1f) * dt;

            int whole = Mathf.FloorToInt(_mendPool);
            if (whole <= 0) return;

            _mendPool -= whole;
            Health = Mathf.Min(MaxHealth, Health + whole);
        }

        void TickEating(float dt)
        {
            if (TryFindFight()) return;
            if (_walker.Advance(dt)) return;

            // Somebody may have cleaned the tile out while it was on its way.
            if (_larder.StockAt(_meal) < 1)
            {
                Rethink();
                return;
            }

            _mealTimer += dt;
            if (_mealTimer < MealSeconds) return;

            if (_larder.TryEat(_meal)) Hunger = 0f;
            Rethink();
        }

        void TickWandering(float dt)
        {
            if (TryFindFight()) return;

            if (WantsRest && HasLair)
            {
                Rethink();
                return;
            }

            if (_walker.Advance(dt)) return;

            State = CreatureState.Idle;
            _decisionCooldown = 1.2f;
        }

        void TickLeaving(float dt)
        {
            if (_walker.Advance(dt)) return;

            // Reached the portal, or could not path to it at all. Either way it is done here:
            // a creature stuck forever in a walled-off dungeon would just accumulate.
            HasLeft = true;
        }

        // ---------------------------------------------------------------- work

        /// <summary>How fast it gets through this kind of work. Zero when it cannot do it at all.</summary>
        public float PaceFor(JobKind job)
        {
            float skill = job == JobKind.Research ? _stats.Wits : job == JobKind.Manufacture ? _stats.Craft : 1f;
            return skill * Hustle * (Soul != null ? Soul.Pace : 1f);
        }

        /// <summary>A stretch of practice. True when there is enough of it for a level.</summary>
        public bool Train(float dt)
        {
            TrainingProgress += dt * PaceFor(JobKind.Train);
            return TrainingProgress >= CreatureCatalog.SecondsPerLevel;
        }

        public void LevelUp()
        {
            TrainingProgress = 0f;
            Level++;

            // Levels raise the ceiling, not the current wound: a creature trains back to full
            // only by sleeping, which is the lair's job.
            Health = Mathf.Min(MaxHealth, Health + Mathf.RoundToInt(_stats.Health * CreatureCatalog.BonusPerLevel));
        }

        bool StartWork(Job job, Vector2Int seat)
        {
            if (CurrentCell != seat && !_walker.SetPath(seat)) return false;

            _job = job;
            _seat = seat;
            _jobs.Take(this, seat);
            State = CreatureState.Working;
            return true;
        }

        void LeaveWork()
        {
            if (_job == null) return;

            _job = null;
            _jobs.Release(this, _seat);
        }

        void TickWorking(float dt)
        {
            if (TryFindFight()) return;

            // Sleep and food win: a tired creature works badly, and both have a room of their own.
            if (Fatigue >= 1f && HasLair || WantsFood && _larder.TryFindMeal(CurrentCell, out _))
            {
                Rethink();
                return;
            }

            if (_walker.Advance(dt)) return;

            if (_rooms.GetRoom(CurrentCell) != _job.Room || !_job.Work(this, dt)) Rethink();
        }

        /// <summary>
        /// Called to a spot. It goes, waits there a while and only looks up at heroes who come
        /// close, which is how a garrison meets a raid together and not one by one.
        /// </summary>
        public void Rally(Vector2Int cell)
        {
            if (!IsAlive || State == CreatureState.Leaving || State == CreatureState.Held) return;
            if (State == CreatureState.Fighting && _enemy != null && _enemy.IsAlive && CanHit(_enemy)) return;
            if (!_walker.SetPath(cell)) return;

            LeaveWork();
            _enemy = null;
            _rallyTimer = RallySeconds;
            State = CreatureState.Rallying;
        }

        void TickRallying(float dt)
        {
            if (TryFindFight()) return;

            _rallyTimer -= dt;
            if (!_walker.Advance(dt) && _rallyTimer <= 0f) Rethink();
        }

        // ---------------------------------------------------------------- fighting

        /// <summary>Near enough, and nothing in the way of what it throws.</summary>
        bool CanHit(ICombatant enemy) =>
            Battlefield.InReach(this, enemy) ||
            _stats.Reach > 1 && Battlefield.InReach(this, enemy, _stats.Reach) &&
            Defences.ClearShot(_grid, _defences, CurrentCell, enemy.Cell);

        void TickFighting(float dt)
        {
            if (_enemy == null || !_enemy.IsAlive || (_battlefield != null && !_battlefield.IsPresent(_enemy)))
            {
                _enemy = null;
                _walker.Stop();
                Rethink();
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

            if (_walker.Advance(dt))
            {
                // The hero is walking too, so a route laid once goes stale. Re-lay it a couple
                // of times a second rather than only on arrival, or the chase trails behind.
                _chaseRepath -= dt;
                if (_chaseRepath <= 0f)
                {
                    _chaseRepath = 0.4f;
                    _walker.SetPath(_enemy.Cell);
                }

                return;
            }

            // It moved. Chase it, and give up if it got somewhere we cannot follow.
            if (!_walker.SetPath(_enemy.Cell))
            {
                _enemy = null;
                Rethink();
            }
        }

        void Strike(ICombatant enemy)
        {
            var record = enemy is HeroAI hero ? hero.Record : null;
            bool oldFoe = Soul != null && Soul.Knows(record);

            enemy.TakeDamage(oldFoe ? Mathf.RoundToInt(Damage * Soul.OldFoeBonus) : Damage, this);
            if (Soul != null && Health > 0 && enemy is HeroAI fallen && fallen.Health <= 0) Soul.Slew(record);
        }

        /// <summary>
        /// Looks for a hero worth walking to, and commits to it if there is one. Costs a list
        /// scan and nothing else while no raid is in progress, which is nearly all the time,
        /// so it is safe to call every frame from every state that is not already fighting.
        /// </summary>
        bool TryFindFight()
        {
            if (_battlefield == null || State == CreatureState.Leaving) return false;
            if (_battlefield.CountOf(Side.Hero) == 0) return false;

            bool holding = State == CreatureState.Rallying || _job != null && _job.Kind == JobKind.Guard;
            int range = holding ? CreatureCatalog.GuardRange : CreatureCatalog.AlertRange;
            return _battlefield.TryFindNearestEnemy(this, range, out var enemy) && Engage(enemy);
        }

        bool Engage(ICombatant enemy)
        {
            if (enemy == null || !enemy.IsAlive) return false;

            // Already next to it: no route needed, just start swinging.
            if (!CanHit(enemy) && !_walker.SetPath(enemy.Cell)) return false;

            // Only stepping into a fight restarts the swing clock. Engage is also called from
            // TakeDamage, and resetting there let each side's hit hand the other a free swing:
            // the two fed each other every frame, so a duel meant to take seconds was decided
            // in about a tenth of one and looked like creatures vanishing on contact. Switching
            // targets inside a fight does not restart it either — see HeroAI.Engage, where the
            // same reset turned being surrounded into an advantage.
            if (State != CreatureState.Fighting) _swingTimer = 0f;
            if (!ReferenceEquals(_enemy, enemy)) _chaseRepath = 0.4f;

            LeaveWork();
            _enemy = enemy;
            State = CreatureState.Fighting;
            return true;
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>
        /// Picks a nearby dug tile to amble to. Purely cosmetic, but a dungeon of statues
        /// reads as broken, and this is far cheaper than idle animation.
        /// </summary>
        bool TryPickWanderTarget()
        {
            var from = CurrentCell;

            for (int attempt = 0; attempt < 8; attempt++)
            {
                _wanderSeed = _wanderSeed * 1103515245 + 12345;
                int offsetX = (_wanderSeed >> 16) % 9 - 4;
                _wanderSeed = _wanderSeed * 1103515245 + 12345;
                int offsetZ = (_wanderSeed >> 16) % 9 - 4;

                var candidate = new Vector2Int(from.x + offsetX, from.y + offsetZ);
                if (candidate == from) continue;
                if (!_grid.IsWalkable(candidate)) continue;
                if (!_walker.SetPath(candidate)) continue;

                return true;
            }

            return false;
        }

        // ---------------------------------------------------------------- the player's hand

        /// <summary>How much faster it moves and works for a while after being slapped.</summary>
        public const float SlapSpeed = 1.5f;

        public const float SlapSeconds = 8f;

        float Hustle => _hustle > 0f ? SlapSpeed : 1f;

        /// <summary>Counts up with every swing, so the view can animate each one.</summary>
        public int Swings { get; private set; }

        /// <summary>Where the last blow went, for the view to throw something at.</summary>
        public ICombatant Enemy => _enemy;

        public int Reach => _stats.Reach;

        public bool IsHeld => State == CreatureState.Held;

        /// <summary>One that has given up and is walking out cannot be talked round by force.</summary>
        public bool CanBeGrabbed => IsAlive && !HasLeft && State != CreatureState.Leaving && !IsHeld;

        /// <summary>
        /// Lifts it off the floor. It comes off the battlefield too, so a hero mid-swing loses
        /// its target instead of chasing something that is no longer there.
        /// </summary>
        public void PickUp()
        {
            if (!CanBeGrabbed) return;

            LeaveWork();
            State = CreatureState.Held;
            _enemy = null;
            _walker.Stop();
            if (_battlefield != null) _battlefield.Unregister(this);
        }

        /// <summary>
        /// Puts it down. Dropping one in a room is an order to work there, and dropping one
        /// beside a hero is an order to fight; anywhere else it decides for itself.
        /// </summary>
        public void DropAt(Vector2Int cell)
        {
            if (!IsHeld) return;

            transform.position = _grid.CellToWorld(cell);
            Rethink();
            if (_battlefield != null) _battlefield.Register(this);

            var job = _jobs != null ? _jobs.JobAt(this, cell) : null;
            if (job != null) StartWork(job, cell);
        }

        /// <summary>Hurries it along, at the cost of a little blood and a little goodwill.</summary>
        public void Slap()
        {
            if (!IsAlive || IsHeld) return;

            _hustle = SlapSeconds;
            Health = Mathf.Max(1, Health - Mathf.Max(1, MaxHealth / 20));
            Annoy(0.04f);
            if (State == CreatureState.Sleeping) State = CreatureState.Idle;
        }

        /// <summary>Closes wounds outside a lair. Returns how many points actually went in.</summary>
        public int Heal(int amount)
        {
            if (!IsAlive || amount <= 0) return 0;

            int before = Health;
            Health = Mathf.Min(MaxHealth, Health + amount);
            return Health - before;
        }
    }
}
