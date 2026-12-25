using UnityEngine;

namespace DK
{
    public enum CreatureState
    {
        Idle,
        GoingToLair,
        Sleeping,
        Wandering,
        Training,
        Fighting,
        Leaving,
        Held,
    }

    /// <summary>
    /// A creature that walked in through the portal. It does no work — it has needs, and the
    /// dungeon either meets them or watches it leave.
    ///
    /// Two needs, both slow: it wants a lair to sleep in, and it wants paying on payday.
    /// Failing either raises its anger, and a creature that runs out of patience walks back
    /// to the portal and is gone. Digging is what pays for both, which is the whole point —
    /// the creature layer is what gives the gold somewhere to go.
    /// </summary>
    public class CreatureAI : MonoBehaviour, ICombatant, IGrabbable
    {
        public CreatureKind Kind { get; private set; } = CreatureKind.Beetle;

        public CreatureState State { get; private set; } = CreatureState.Idle;

        /// <summary>0 = fresh, 1 = has to sleep.</summary>
        public float Fatigue { get; private set; }

        /// <summary>
        /// True while it wants its lair: tired, or hurt badly enough to go and mend. Wounds
        /// only close in a lair, so a beaten-up garrison heading to bed between raids is the
        /// dungeon repairing itself.
        /// </summary>
        public bool WantsRest => Fatigue >= 1f || Health * 2 <= MaxHealth;

        /// <summary>0 = content, 1 = walking out of the portal.</summary>
        public float Anger { get; private set; }

        public int MissedPaydays { get; private set; }

        /// <summary>Set once it has reached the portal and should be removed from the roster.</summary>
        public bool HasLeft { get; private set; }

        public bool HasLair => _rooms != null && _rooms.HasLair(this);

        public int Health { get; private set; }

        /// <summary>Levels taken in a training room. Each one is worth
        /// <see cref="CreatureCatalog.BonusPerLevel"/> of health and damage.</summary>
        public int Level { get; private set; }

        /// <summary>Seconds of training banked towards the next level.</summary>
        public float TrainingProgress { get; private set; }

        float LevelMultiplier => 1f + Level * CreatureCatalog.BonusPerLevel;

        public int MaxHealth => Mathf.RoundToInt(_stats.Health * LevelMultiplier);

        public int Damage => Mathf.RoundToInt(_stats.Damage * LevelMultiplier);

        public bool IsAlive => Health > 0;

        Side ICombatant.Side => Side.Dungeon;

        Vector2Int ICombatant.Cell => CurrentCell;

        Vector3 ICombatant.Position => transform.position;

        bool ICombatant.IsStructure => false;

        public float TurnSpeed = 12f;

        GridManager _grid;
        GridWalker _walker;
        Battlefield _battlefield;
        ResourceManager _economy;
        ICombatant _enemy;
        RoomManager _rooms;

        CreatureCatalog.Entry _stats;
        Vector2Int _fallbackHome;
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

        public void Configure(GridManager grid, RoomManager rooms, Battlefield battlefield,
                              ResourceManager economy, CreatureKind kind, Vector2Int spawnCell)
        {
            _grid = grid;
            _rooms = rooms;
            _battlefield = battlefield;
            _economy = economy;
            Kind = kind;
            _stats = CreatureCatalog.Get(kind);
            _fallbackHome = grid.IsWalkable(spawnCell) ? spawnCell : grid.BaseCell;
            if (_rooms != null) _rooms.RegisterWorker(this, _fallbackHome);

            _walker = new GridWalker(grid, transform)
            {
                MoveSpeed = _stats.MoveSpeed,
                TurnSpeed = TurnSpeed,
            };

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
        public Vector2Int HomeCell => _rooms != null ? _rooms.HomeFor(this) : _fallbackHome;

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
            Anger = Mathf.Clamp01(Anger + _stats.AngerPerMissedWage);
        }

        public int Wage => _stats.Wage;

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
            _walker.MoveSpeed = _stats.MoveSpeed * (_hustle > 0f ? SlapSpeed : 1f);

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
                case CreatureState.Wandering:
                    TickWandering(dt);
                    break;
                case CreatureState.Training:
                    TickTraining(dt);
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
            if (State == CreatureState.Leaving) return;

            // Wages and sleep can wait while there is a hero in the dungeon.
            if (State == CreatureState.Fighting) return;

            if (State == CreatureState.Sleeping)
                Fatigue = Mathf.Clamp01(Fatigue - _stats.RestPerSecond * dt);
            else
                Fatigue = Mathf.Clamp01(Fatigue + _stats.FatiguePerSecond * dt);

            bool housed = HasLair;
            bool paid = MissedPaydays == 0;

            if (!housed) Anger = Mathf.Clamp01(Anger + _stats.HomelessAngerPerSecond * dt);
            else if (paid) Anger = Mathf.Clamp01(Anger - _stats.CalmPerSecond * dt);

            if (Anger >= 1f) BeginLeaving();
        }

        void BeginLeaving()
        {
            if (State == CreatureState.Leaving) return;

            State = CreatureState.Leaving;
            _walker.Stop();

            if (_rooms != null && _rooms.HasPortal) _walker.SetPath(_rooms.PortalCell);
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

            // Training comes after sleep and before idling about: a creature with a bed and no
            // raid to answer has nothing better to do, and the room is what turns gold into a
            // garrison that can hold rather than merely one that is large.
            if (TrySelectTraining()) return;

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
            if (!HasLair || (Fatigue <= 0f && Health >= MaxHealth))
            {
                State = CreatureState.Idle;
                _decisionCooldown = 0f;
            }
        }

        /// <summary>
        /// Closes wounds, in whole points so the health readout stays an integer. Only ever
        /// called from a lair — a creature that cannot get to bed does not recover.
        /// </summary>
        void Mend(float dt)
        {
            if (Health >= MaxHealth) return;

            _mendPool += _stats.HealPerSecond * dt;

            int whole = Mathf.FloorToInt(_mendPool);
            if (whole <= 0) return;

            _mendPool -= whole;
            Health = Mathf.Min(MaxHealth, Health + whole);
        }

        void TickTraining(float dt)
        {
            if (TryFindFight()) return;

            // Sleep wins: a tired creature trains badly and the lair is what fixes that.
            if (Fatigue >= 1f && HasLair)
            {
                State = CreatureState.Idle;
                _decisionCooldown = 0f;
                return;
            }

            if (_walker.Advance(dt)) return;

            if (Level >= CreatureCatalog.MaxLevel || _rooms == null ||
                _rooms.GetRoom(CurrentCell) != RoomType.TrainingRoom)
            {
                State = CreatureState.Idle;
                _decisionCooldown = 0f;
                return;
            }

            TrainingProgress += dt;
            if (TrainingProgress < CreatureCatalog.SecondsPerLevel) return;

            // The level is paid for on the spot. A dungeon that cannot afford it keeps the
            // progress and tries again, so training stalls rather than being lost.
            if (_economy != null && !_economy.TrySpend(CreatureCatalog.GoldPerLevel)) return;

            TrainingProgress = 0f;
            Level++;

            // Levels raise the ceiling, not the current wound: a creature trains back to full
            // only by sleeping, which is the lair's job.
            Health = Mathf.Min(MaxHealth, Health + Mathf.RoundToInt(_stats.Health * CreatureCatalog.BonusPerLevel));
        }

        /// <summary>Heads for the nearest training room, when there is one and it is worth it.</summary>
        bool TrySelectTraining()
        {
            if (_rooms == null || Level >= CreatureCatalog.MaxLevel) return false;
            if (_economy != null && _economy.Gold < CreatureCatalog.GoldPerLevel) return false;
            if (!_rooms.TryFindTrainingTile(CurrentCell, out var cell)) return false;

            if (CurrentCell != cell && !_walker.SetPath(cell)) return false;

            State = CreatureState.Training;
            return true;
        }

        void TickWandering(float dt)
        {
            if (TryFindFight()) return;

            if (WantsRest && HasLair)
            {
                State = CreatureState.Idle;
                _decisionCooldown = 0f;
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

        void TickFighting(float dt)
        {
            if (_enemy == null || !_enemy.IsAlive || (_battlefield != null && !_battlefield.IsPresent(_enemy)))
            {
                _enemy = null;
                _walker.Stop();
                State = CreatureState.Idle;
                _decisionCooldown = 0f;
                return;
            }

            if (Battlefield.InReach(this, _enemy))
            {
                _walker.Stop();
                _walker.FaceTowards(_enemy.Position, dt);

                _swingTimer -= dt;
                if (_swingTimer > 0f) return;

                _swingTimer = _stats.AttackInterval;
                Swings++;
                _enemy.TakeDamage(Damage, this);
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
                State = CreatureState.Idle;
                _decisionCooldown = 0f;
            }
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
            if (!_battlefield.TryFindNearestEnemy(this, _stats.AlertRange, out var enemy)) return false;

            return Engage(enemy);
        }

        bool Engage(ICombatant enemy)
        {
            if (enemy == null || !enemy.IsAlive) return false;

            // Already next to it: no route needed, just start swinging.
            if (!Battlefield.InReach(this, enemy) && !_walker.SetPath(enemy.Cell)) return false;

            // Only stepping into a fight restarts the swing clock. Engage is also called from
            // TakeDamage, and resetting there let each side's hit hand the other a free swing:
            // the two fed each other every frame, so a duel meant to take seconds was decided
            // in about a tenth of one and looked like creatures vanishing on contact. Switching
            // targets inside a fight does not restart it either — see HeroAI.Engage, where the
            // same reset turned being surrounded into an advantage.
            if (State != CreatureState.Fighting) _swingTimer = 0f;
            if (!ReferenceEquals(_enemy, enemy)) _chaseRepath = 0.4f;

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

        /// <summary>How much faster it moves for a while after being slapped.</summary>
        public const float SlapSpeed = 1.5f;

        public const float SlapSeconds = 8f;

        /// <summary>Counts up with every swing, so the view can animate each one.</summary>
        public int Swings { get; private set; }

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

            State = CreatureState.Held;
            _enemy = null;
            _walker.Stop();
            if (_battlefield != null) _battlefield.Unregister(this);
        }

        /// <summary>
        /// Puts it down. It decides what to do straight away, so dropping one beside a hero is
        /// an order to fight and dropping one in a training room is an order to train.
        /// </summary>
        public void DropAt(Vector2Int cell)
        {
            if (!IsHeld) return;

            transform.position = _grid.CellToWorld(cell);
            State = CreatureState.Idle;
            _decisionCooldown = 0f;
            if (_battlefield != null) _battlefield.Register(this);
        }

        /// <summary>Hurries it along, at the cost of a little blood and a little goodwill.</summary>
        public void Slap()
        {
            if (!IsAlive || IsHeld) return;

            _hustle = SlapSeconds;
            Health = Mathf.Max(1, Health - Mathf.Max(1, MaxHealth / 20));
            Anger = Mathf.Clamp01(Anger + 0.04f);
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
