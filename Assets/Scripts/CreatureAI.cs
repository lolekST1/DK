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

        /// <summary>The player is in there, see <see cref="Possession"/>.</summary>
        Possessed,

        /// <summary>On its way to the hero gate, see <see cref="Outings"/>.</summary>
        SettingOut,

        /// <summary>Up there. On the books and nowhere on the map.</summary>
        Away,
    }

    /// <summary>
    /// A creature that walked in through the portal. It has needs, and the dungeon either meets
    /// them or watches it leave: a lair of its own away from those it cannot stand, something to
    /// eat, and its wages. Whatever is left of its time goes into work, which it takes from the
    /// <see cref="JobBoard"/> and knows nothing about beyond where to stand.
    /// </summary>
    public class CreatureAI : MonoBehaviour, ICombatant, IPossessable
    {
        public CreatureKind Kind { get => _data.Kind; private set => _data.Kind = value; }

        /// <summary>What a turncoat used to be.</summary>
        public HeroKind Was => _data.Was;

        /// <summary>What to call one like it.</summary>
        public string KindName => _stats.Name;

        public CreatureState State { get => _data.State; private set => _data.State = value; }

        /// <summary>Its name, its quirk and what it has lived through. Null in a bare simulation.</summary>
        public Soul Soul => _data.HasSoul ? _data.Soul : null;

        /// <summary>0 = fresh, 1 = has to sleep.</summary>
        public float Fatigue { get => _data.Fatigue; private set => _data.Fatigue = value; }

        /// <summary>0 = fed, 1 = starving.</summary>
        public float Hunger { get => _data.Hunger; private set => _data.Hunger = value; }

        /// <summary>
        /// True while it wants its lair: tired, or hurt badly enough to go and mend. Wounds
        /// only close in a lair, so a beaten-up garrison heading to bed between raids is the
        /// dungeon repairing itself.
        /// </summary>
        public bool WantsRest => Fatigue >= 1f || Health * 2 <= MaxHealth;

        /// <summary>Goes looking before it is starving, so a full larder never shows as a complaint.</summary>
        public bool WantsFood => _larder != null && Hunger >= 0.75f;

        /// <summary>0 = content, 1 = walking out of the portal.</summary>
        public float Anger { get => _data.Anger; private set => _data.Anger = value; }

        /// <summary>What it is angry about, or null.</summary>
        public string Complaint =>
            MissedPaydays > 0 ? T("unpaid", "zaległa wypłata") :
            !HasLair ? T("nowhere to sleep", "brak legowiska") :
            _larder != null && Hunger >= 1f ? T("nothing to eat", "brak jedzenia") :
            _data.Feuding ? T("sleeps next to a " + CreatureCatalog.NameOf(_stats.Dislikes).ToLowerInvariant(), "legowisko obok " + OfOne(_stats.Dislikes)) : null;

        public int MissedPaydays { get => _data.MissedPaydays; private set => _data.MissedPaydays = value; }

        /// <summary>Set once it has reached the portal and should be removed from the roster.</summary>
        public bool HasLeft { get => _data.HasLeft; private set => _data.HasLeft = value; }

        /// <summary>The complaint that was one too many.</summary>
        public string LeaveReason { get => _data.LeaveReason; private set => _data.LeaveReason = value; }

        public bool HasLair => _rooms != null && _rooms.HasLair(Id);

        public int Health { get => _data.Health; private set => _data.Health = value; }

        /// <summary>Levels taken in a training room. Each one is worth
        /// <see cref="CreatureCatalog.BonusPerLevel"/> of health and damage.</summary>
        public int Level { get => _data.Level; private set => _data.Level = value; }

        /// <summary>Seconds of training banked towards the next level.</summary>
        public float TrainingProgress { get => _data.TrainingProgress; private set => _data.TrainingProgress = value; }

        float LevelMultiplier => 1f + Level * CreatureCatalog.BonusPerLevel;

        public int MaxHealth => Mathf.RoundToInt(_stats.Health * LevelMultiplier * (Soul != null ? Soul.Health : 1f));

        public int Damage => Mathf.RoundToInt(_stats.Damage * LevelMultiplier * (Soul != null ? Soul.Damage : 1f));

        /// <summary>Works for the player on a map where nothing is lost for good, see <see cref="MapPlan.Gentle"/>.</summary>
        bool Sheltered => Plan.Gentle && Side == Side.Dungeon;

        /// <summary>Beaten, and out of everybody's reach until it has slept it off.</summary>
        public bool IsResting => _data.Resting;

        public int Wage => Sheltered ? 0 : Mathf.RoundToInt(_stats.Wage * Plan.WageFactor * (Soul != null ? Soul.Wage : 1f));

        public JobKind Favourite => _stats.Favourite;

        /// <summary>What it is doing in the room it stands in, or None while it is on its way there.</summary>
        public JobKind CurrentJob => State == CreatureState.Working && !_walker.HasPath ? _job.Kind : JobKind.None;

        public bool IsAlive => Health > 0;

        /// <summary>Which keeper it works for. Set before <see cref="Configure"/>.</summary>
        public Side Side { get; set; }

        Vector2Int ICombatant.Cell => CurrentCell;

        Vector3 ICombatant.Position => transform.position;

        bool ICombatant.IsStructure => false;

        /// <summary>How long a rallied creature holds where it was called to.</summary>
        public const float RallySeconds = 20f;

        const float MealSeconds = 2.5f;

        public int Id => _data.Id;

        /// <summary>The figures of its kind, before anything it has learnt.</summary>
        public CreatureCatalog.Entry Stats => _stats;

        /// <summary>What it is worth in a fight as it stands, wounds and all.</summary>
        public float Might => Mathf.Sqrt(Health * Damage / _stats.AttackInterval);

        CreatureData _data = new CreatureData();

        /// <summary>The rules of the map it lives on. Set before <see cref="Configure"/>.</summary>
        public MapPlan Plan = new MapPlan();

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

        /// <summary>What is left out does not exist for it: no board, no work; no larder, no hunger.</summary>
        public void Configure(GridManager grid, RoomManager rooms, Battlefield battlefield, CreatureKind kind,
                              Vector2Int spawnCell, JobBoard jobs = null, Larder larder = null,
                              Defences defences = null, Soul soul = null, CreatureData saved = null, HeroKind was = default)
        {
            _grid = grid;
            _rooms = rooms;
            _battlefield = battlefield;
            _jobs = jobs;
            _larder = larder;
            _defences = defences;
            _data = saved ?? new CreatureData { Id = grid.NewId(), Kind = kind, Was = was, HasSoul = soul != null };
            _stats = Kind == CreatureKind.Turncoat ? CreatureCatalog.Turned(Was) : CreatureCatalog.Get(Kind);
            _walker = new GridWalker(grid, transform, _data) { MoveSpeed = _stats.MoveSpeed };
            _canGetAt = CanGetAt;

            if (saved == null) Arrive(spawnCell, soul);
            else
            {
                _data.Place(transform);
                // Whoever was inside it was the player before the save, not after it.
                if (State == CreatureState.Possessed) State = CreatureState.Idle;
                if (IsResting) State = CreatureState.Sleeping;
                if (_data.Job != JobKind.None) _job = _jobs.Take(this, _data.Job, _data.Seat);
            }

            if (_rooms != null) _rooms.RegisterWorker(Id, this, _data.Home);
            if (_battlefield != null && !IsHeld && !IsResting && !IsAway) _battlefield.Register(this);
        }

        void Arrive(Vector2Int spawnCell, Soul soul)
        {
            if (soul != null) _data.Soul = soul;
            _data.Home = _grid.IsWalkable(spawnCell) ? spawnCell : _rooms != null ? _rooms.HeartCell : _grid.BaseCell;
            Health = MaxHealth;

            // Derived from the spawn, not from GetHashCode. Object hash codes are not
            // guaranteed to repeat between runs, and the headless suite leans on the whole
            // simulation being reproducible — a wander that differs run to run turns a timing
            // assertion into a coin toss.
            _data.WanderSeed = 9781 + Id * 6151 + spawnCell.x * 8191 + spawnCell.y * 131071;
            transform.position = _grid.CellToWorld(_data.Home);
        }

        /// <summary>Finds whoever it was fighting, once everybody is back.</summary>
        public void Resume() => _enemy = _battlefield.Find(_data.Enemy);

        /// <summary>What it is in the state of the game, with where it stands brought up to date.</summary>
        public CreatureData Store()
        {
            _data.Store(transform);
            _data.Enemy = _enemy != null && _enemy.IsAlive ? _enemy.Id : 0;
            return _data;
        }

        void OnDestroy()
        {
            LeaveWork();
            if (_rooms != null) _rooms.UnregisterWorker(Id);
            if (_battlefield != null) _battlefield.Unregister(this);
        }

        /// <summary>Takes a hit. A creature that dies is cleaned up by the manager.</summary>
        public void TakeDamage(int amount, ICombatant from)
        {
            if (amount <= 0 || !IsAlive) return;

            // Only marked here: whoever swings may be going through everybody on the battlefield.
            if (Sheltered && amount >= Health) _data.Resting = true;
            Health = Mathf.Max(Sheltered ? 1 : 0, Health - amount);
            if (_battlefield != null) _battlefield.ReportHit(this, amount);
            if (IsResting) return;

            // Being hit is reason enough to stop sleeping and turn round.
            if (IsAlive && State != CreatureState.Leaving && State != CreatureState.Possessed && from != null && from.IsAlive)
                Engage(from);
        }

        public Vector2Int CurrentCell => _grid.WorldToCell(transform.position);

        /// <summary>Where it sleeps: its lair if it has claimed one, otherwise the portal.</summary>
        public Vector2Int HomeCell => _rooms != null ? _rooms.HomeFor(Id, IsPeaceful) : _data.Home;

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

        void Annoy(float amount) => Anger = Sheltered ? 0f : Mathf.Clamp01(Anger + amount * (Soul != null ? Soul.Temper : 1f));

        // ---------------------------------------------------------------- loop

        void Update()
        {
            if (_grid == null) return;

            // A dead creature stops on the spot, the way HeroAI does. The manager clears it
            // out on its next pass, and Unity's Destroy only takes effect at the end of the
            // frame — without this it keeps swinging from beyond the grave in between.
            if (!IsAlive || State == CreatureState.Held || IsAway) return;

            float dt = Time.deltaTime;
            if (IsResting && _battlefield != null && _battlefield.IsPresent(this)) GoToRest();

            _data.Hustle = Mathf.Max(0f, _data.Hustle - dt);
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
                case CreatureState.Possessed:
                    _data.SwingTimer -= dt;
                    break;
                case CreatureState.SettingOut:
                    TickSettingOut(dt);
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

            _data.FeudTimer -= dt;
            if (_data.FeudTimer <= 0f)
            {
                _data.FeudTimer = 2f;
                // Asking is what claims a free lair, and a creature at work never gets round to it.
                var home = HomeCell;
                _data.Feuding = !Sheltered && HasLair && Near(home, other => other.Kind == _stats.Dislikes);

                // It moves out by itself if there is anywhere better. Whether there is comes
                // down to the player having put lairs in more than one place.
                if (_data.Feuding && _rooms.TryMoveHome(Id, IsPeaceful))
                {
                    _data.Feuding = false;
                    if (State == CreatureState.Sleeping || State == CreatureState.GoingToLair) Rethink();
                }
            }

            bool starving = _larder != null && Hunger >= 1f;
            if (!HasLair) Annoy(CreatureCatalog.HomelessAngerPerSecond * dt);
            if (starving) Annoy(CreatureCatalog.StarvingAngerPerSecond * dt);
            if (_data.Feuding) Annoy(CreatureCatalog.FeudAngerPerSecond * dt);
            if (HasLair && !starving && !_data.Feuding && MissedPaydays == 0)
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

        /// <summary>Only a grudge is for sale: whoever is paid, fed and housed is not listening.</summary>
        public bool TakeBribe()
        {
            const float Tempted = 0.25f;
            if (!IsAlive || Sheltered || IsAway || State == CreatureState.Leaving) return false;
            if (MissedPaydays == 0 && Anger < Tempted && (Soul == null || Soul.Trait != Trait.Greedy)) return false;

            BeginLeaving();
            LeaveReason = T("bought by the Crown", "przekupstwo Korony");
            return true;
        }

        void BeginLeaving()
        {
            LeaveReason = Complaint ?? T("had enough", "wyczerpana cierpliwość");
            LeaveWork();
            State = CreatureState.Leaving;
            _walker.Stop();

            if (_rooms != null && _rooms.HasPortal) _walker.SetPath(_rooms.PortalCell);
        }

        /// <summary>
        /// One frame of its way. The doors on the map are the player's: their own creatures walk
        /// through, and the other keeper's have to break them down first.
        /// </summary>
        bool Walk(float dt)
        {
            var door = Side == Side.Rival && _defences != null ? _defences.At(_walker.NextCell) : null;
            if (door == null || !door.IsDoor || door.Cell == CurrentCell) return _walker.Advance(dt);

            _walker.FaceTowards(door.Position, dt);
            _data.SwingTimer -= dt;
            if (_data.SwingTimer > 0f) return true;

            _data.SwingTimer = _stats.AttackInterval;
            Swings++;
            door.TakeDamage(Damage, this);
            return true;
        }

        /// <summary>Back to deciding, straight away.</summary>
        void Rethink()
        {
            LeaveWork();
            State = CreatureState.Idle;
            _data.DecisionCooldown = 0f;
        }

        void TickIdle()
        {
            // Ahead of the cooldown on purpose. Idling is paced so creatures do not re-plan
            // every frame, but a hero in the dungeon is not something to get round to in a
            // second and a bit — that pause read as creatures standing about during a raid.
            if (TryFindFight()) return;

            _data.DecisionCooldown -= Time.deltaTime;
            if (_data.DecisionCooldown > 0f) return;
            _data.DecisionCooldown = 0.4f;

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

            if (WantsFood && _larder.TryFindMeal(CurrentCell, out _data.Meal) && _walker.SetPath(_data.Meal))
            {
                _data.MealTimer = 0f;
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

            if (Walk(dt)) return;

            State = CurrentCell == HomeCell ? CreatureState.Sleeping : CreatureState.Idle;
        }

        /// <summary>Straight to bed, or to the portal when it has none. Nobody can follow it there.</summary>
        void GoToRest()
        {
            LeaveWork();
            _enemy = null;
            _walker.Stop();
            _battlefield.Unregister(this);
            transform.position = _grid.CellToWorld(HomeCell);
            State = CreatureState.Sleeping;
        }

        void TickSleeping(float dt)
        {
            if (IsResting)
            {
                Mend(dt);
                if (Health < MaxHealth) return;

                _data.Resting = false;
                if (_battlefield != null) _battlefield.Register(this);
                Rethink();
                return;
            }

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

            _data.MendPool += _stats.HealPerSecond * Plan.MendFactor * (Soul != null ? Soul.Mending : 1f) * dt;

            int whole = Mathf.FloorToInt(_data.MendPool);
            if (whole <= 0) return;

            _data.MendPool -= whole;
            Health = Mathf.Min(MaxHealth, Health + whole);
        }

        void TickEating(float dt)
        {
            if (TryFindFight()) return;
            if (Walk(dt)) return;

            // Somebody may have cleaned the tile out while it was on its way.
            if (_larder.StockAt(_data.Meal) < 1 || CurrentCell != _data.Meal)
            {
                Rethink();
                return;
            }

            _data.MealTimer += dt;
            if (_data.MealTimer < MealSeconds) return;

            if (_larder.TryEat(_data.Meal)) Hunger = 0f;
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

            if (Walk(dt)) return;

            State = CreatureState.Idle;
            _data.DecisionCooldown = 1.2f;
        }

        void TickLeaving(float dt)
        {
            if (Walk(dt)) return;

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

            _data.Job = job.Kind;
            _data.Seat = seat;
            _job = _jobs.Take(this, job.Kind, seat);
            State = CreatureState.Working;
            return true;
        }

        void LeaveWork()
        {
            if (_job == null) return;

            _job = null;
            _data.Job = JobKind.None;
            _jobs.Release(this, _data.Seat);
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

            if (Walk(dt)) return;

            if (_rooms.GetRoom(CurrentCell) != _job.Room || !_job.Work(this, dt)) Rethink();
        }

        /// <summary>
        /// Called to a spot. It goes, waits there a while and only looks up at heroes who come
        /// close, which is how a garrison meets a raid together and not one by one.
        /// </summary>
        public void Rally(Vector2Int cell)
        {
            if (!IsAlive || IsResting || IsAway || State == CreatureState.Leaving || State == CreatureState.Held || State == CreatureState.Possessed) return;
            if (State == CreatureState.Fighting && _enemy != null && _enemy.IsAlive && CanHit(_enemy)) return;
            if (!_walker.SetPath(cell)) return;

            LeaveWork();
            _enemy = null;
            _data.RallyTimer = RallySeconds;
            State = CreatureState.Rallying;
        }

        void TickRallying(float dt)
        {
            if (TryFindFight()) return;

            _data.RallyTimer -= dt;
            if (!Walk(dt) && _data.RallyTimer <= 0f) Rethink();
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

                _data.SwingTimer -= dt;
                if (_data.SwingTimer > 0f) return;

                _data.SwingTimer = _stats.AttackInterval;
                Swings++;
                Strike(_enemy);
                return;
            }

            if (Walk(dt))
            {
                // The hero is walking too, so a route laid once goes stale. Re-lay it a couple
                // of times a second rather than only on arrival, or the chase trails behind.
                _data.ChaseRepath -= dt;
                if (_data.ChaseRepath <= 0f)
                {
                    _data.ChaseRepath = 0.4f;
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

        void Strike(ICombatant enemy, float force = 1f)
        {
            var record = enemy is HeroAI hero ? hero.Record : null;
            bool oldFoe = Soul != null && Soul.Knows(record);

            enemy.TakeDamage(Mathf.RoundToInt(Damage * force * (oldFoe ? Soul.OldFoeBonus : 1f)), this);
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
            if (!_battlefield.HasEnemyOf(Side)) return false;

            bool holding = State == CreatureState.Rallying || _job != null && _job.Kind == JobKind.Guard;
            int range = holding ? CreatureCatalog.GuardRange : Plan.Dark ? CreatureCatalog.DarkRange : CreatureCatalog.AlertRange;
            if (_battlefield.TryFindNearestEnemy(this, range, false, out var enemy, _canGetAt)) return Engage(enemy);
            if (Plan.Dark && !holding && TryFindLit(out enemy)) return Engage(enemy);

            return TryFindHeart(out enemy) && Engage(enemy);
        }

        // Kept, because it is asked about every frame.
        Predicate<ICombatant> _canGetAt;

        /// <summary>A garrison at home in its castle is left alone until somebody is sent there, like another keeper's.</summary>
        bool CanGetAt(ICombatant enemy) => CanHit(enemy) ||
            _grid.Joined(CurrentCell, enemy.Cell) && !(enemy is HeroAI { IsGuard: true } && !Battlefield.InReach(this, enemy, Battlefield.FeudRange));

        /// <summary>
        /// With nobody left in the way, another keeper's heart is next. The other keeper's
        /// creatures wait to be sent, or a war would start with somebody out for a walk.
        /// </summary>
        bool TryFindHeart(out ICombatant heart)
        {
            heart = null;
            if (Side == Side.Rival && State != CreatureState.Rallying) return false;

            foreach (var other in _battlefield.Combatants)
                if (other is DungeonHeart && other.Side != Side && other.IsAlive &&
                    Battlefield.InReach(this, other, Battlefield.FeudRange) && CanGetAt(other)) heart = other;

            return heart != null;
        }

        /// <summary>In the dark everybody still sees whoever walks into the light of a guard post or of the heart.</summary>
        bool TryFindLit(out ICombatant enemy)
        {
            enemy = null;
            if (_rooms == null) return false;

            foreach (var other in _battlefield.Combatants)
                if (other.Side == Side.Hero && other.IsAlive && _rooms.IsLit(other.Cell)) enemy = other;

            return enemy != null;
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
            if (State != CreatureState.Fighting) _data.SwingTimer = 0f;
            if (!ReferenceEquals(_enemy, enemy)) _data.ChaseRepath = 0.4f;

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
                _data.WanderSeed = _data.WanderSeed * 1103515245 + 12345;
                int offsetX = (_data.WanderSeed >> 16) % 9 - 4;
                _data.WanderSeed = _data.WanderSeed * 1103515245 + 12345;
                int offsetZ = (_data.WanderSeed >> 16) % 9 - 4;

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

        float Hustle => _data.Hustle > 0f ? SlapSpeed : 1f;

        /// <summary>Counts up with every swing, so the view can animate each one.</summary>
        public int Swings { get => _data.Swings; private set => _data.Swings = value; }

        /// <summary>Where the last blow went, for the view to throw something at.</summary>
        public ICombatant Enemy => _enemy;

        public int Reach => _stats.Reach;

        public bool IsHeld => State == CreatureState.Held;

        /// <summary>One that has given up and is walking out cannot be talked round by force.</summary>
        public bool CanBeGrabbed => Side == Side.Dungeon && IsAlive && !IsResting && !HasLeft && State != CreatureState.Leaving && State != CreatureState.Possessed && !IsHeld && !IsAway;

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
            if (!IsAlive || IsHeld || IsResting || IsAway) return;

            _data.Hustle = SlapSeconds;
            if (!Sheltered) Health = Mathf.Max(1, Health - Mathf.Max(1, MaxHealth / 20));
            Annoy(0.04f);
            if (State == CreatureState.Sleeping) State = CreatureState.Idle;
        }

        // ---------------------------------------------------------------- up there

        public bool IsAway => State == CreatureState.Away;

        /// <summary>Anybody the hand could lift can be sent, as long as it is not busy fighting.</summary>
        public bool CanSetOut => CanBeGrabbed && State != CreatureState.SettingOut && State != CreatureState.Fighting;

        public bool SetOut(Vector2Int gate)
        {
            if (!CanSetOut || !_walker.SetPath(gate)) return false;

            LeaveWork();
            _data.Seat = gate;
            State = CreatureState.SettingOut;
            return true;
        }

        void TickSettingOut(float dt)
        {
            if (Walk(dt)) return;

            // The roof came down in front of it.
            if (CurrentCell != _data.Seat)
            {
                Rethink();
                return;
            }

            _enemy = null;
            _walker.Stop();
            if (_battlefield != null) _battlefield.Unregister(this);
            State = CreatureState.Away;
        }

        /// <summary>Not going after all.</summary>
        public void StandDown()
        {
            if (State == CreatureState.SettingOut) Rethink();
        }

        /// <summary>Home again, with whatever it got up there. Wounds alone never kill it.</summary>
        public void ComeBack(Vector2Int cell, int wounds)
        {
            if (!IsAway) return;

            transform.position = _grid.CellToWorld(cell);
            Health = Mathf.Max(1, Health - wounds);
            Rethink();
            if (_battlefield != null) _battlefield.Register(this);
        }

        /// <summary>It stayed up there. The manager strikes it off like anybody else who fell.</summary>
        public void Perish()
        {
            if (IsAway) Health = 0;
        }

        /// <summary>Alive, and in somebody else's cell up there. Off the books like anybody else who left.</summary>
        public void FallCaptive()
        {
            if (!IsAway) return;

            LeaveReason = T("taken prisoner", "niewola");
            HasLeft = true;
        }

        // ---------------------------------------------------------------- the player inside

        public void Possess()
        {
            LeaveWork();
            _walker.Stop();
            _enemy = null;
            _data.SwingTimer = 0f;
            State = CreatureState.Possessed;
        }

        public void Release()
        {
            if (State == CreatureState.Possessed) Rethink();
        }

        public bool IsPossessed => IsAlive && State == CreatureState.Possessed;

        public void Steer(Vector2 move, float yaw, float dt)
        {
            if (State == CreatureState.Possessed) Possession.Walk(_grid, transform, move, yaw, _stats.MoveSpeed * Hustle * dt);
        }

        /// <summary>Hits the nearest of whatever it is looking at and can reach. True when there was anybody.</summary>
        public bool StrikeAhead(float force)
        {
            if (State != CreatureState.Possessed || _data.SwingTimer > 0f) return false;

            ICombatant target = null;
            float nearest = float.MaxValue;
            foreach (var other in _battlefield.Combatants)
            {
                if (other.Side == Side || !other.IsAlive || !CanHit(other)) continue;

                var to = other.Position - transform.position;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance >= nearest || distance > 0.5f && Vector3.Dot(to.normalized, transform.forward) < 0.6f) continue;

                nearest = distance;
                target = other;
            }

            // An arrow needs somebody to go to. A fist does not.
            if (target == null && _stats.Reach > 1) return false;

            _data.SwingTimer = _stats.AttackInterval;
            _enemy = target;
            Swings++;
            if (target != null) Strike(target, force);
            return target != null;
        }

        /// <summary>Closes wounds outside a lair. Returns how many points actually went in.</summary>
        public int Heal(int amount)
        {
            if (!IsAlive || IsAway || amount <= 0) return 0;

            int before = Health;
            Health = Mathf.Min(MaxHealth, Health + amount);
            return Health - before;
        }
    }
}
