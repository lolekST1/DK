using System;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// The thing there is to lose. The heart sits on the battlefield as a structure: it never
    /// moves and never swings back, it only has health, and when that runs out the run is over.
    ///
    /// Ordinary raiders ignore it — a knight is here for the gold, and hacking at the masonry
    /// while the vault stands open would make no sense. Only what came for the heart looks for
    /// it, which is what makes the High Marshal a different kind of problem rather than a
    /// knight with more health.
    /// </summary>
    public class DungeonHeart : MonoBehaviour, ICombatant
    {
        /// <summary>
        /// Enough that a lone Lord takes the best part of a minute to bring it down, so a
        /// player who has creatures anywhere on the map gets a chance to answer.
        /// </summary>
        public const int DefaultHealth = 400;

        /// <summary>Everybody on the battlefield has a number, and the player's heart always has the first.</summary>
        public const int Number = 1;

        int ICombatant.Id => _data.Id == 0 ? Number : _data.Id;

        public int MaxHealth { get => _data.MaxHealth; private set => _data.MaxHealth = value; }

        public int Health { get => _data.Health; private set => _data.Health = value; }

        public bool IsAlive => Health > 0;

        /// <summary>0 when untouched, 1 when destroyed.</summary>
        public float Damage => MaxHealth > 0 ? 1f - Health / (float)MaxHealth : 1f;

        /// <summary>Whose it is. Set before <see cref="Configure"/>.</summary>
        public Side Side { get; set; }

        /// <summary>The heart's centre tile — what a besieger walks to.</summary>
        public Vector2Int Cell => _data.Cell;

        Vector2Int ICombatant.Cell => _data.Cell;

        Vector3 ICombatant.Position => transform.position;

        bool ICombatant.IsStructure => true;

        /// <summary>Gives way to the last point and no further, and grows back. See <see cref="MapPlan.Gentle"/>.</summary>
        public bool Unbreakable;

        const float SecondsToGrowBack = 60f;
        float _grown;

        /// <summary>How near a creature has to be to count as standing up for the heart.</summary>
        const int Guarded = 6;

        /// <summary>
        /// The hero to throw even the imps at: one that is breaking the heart while there is no creature
        /// near to stop it, or while half the heart is gone already. Null whenever it is not as bad as that.
        /// </summary>
        public HeroAI Besieger
        {
            get
            {
                if (_battlefield == null || !IsAlive) return null;

                HeroAI besieger = null;
                bool guarded = false;
                foreach (var other in _battlefield.Combatants)
                {
                    if (!other.IsAlive) continue;
                    if (other is HeroAI hero)
                    {
                        if (besieger == null && hero.State == HeroState.Fighting && ReferenceEquals(hero.Enemy, this)) besieger = hero;
                    }
                    else if (other.Side == Side && !other.IsStructure && Battlefield.InReach(this, other, Guarded)) guarded = true;
                }

                return guarded && Health * 2 > MaxHealth ? null : besieger;
            }
        }

        /// <summary>Whoever struck it last.</summary>
        public ICombatant Striker { get; private set; }

        /// <summary>Raised once, when the last point of health goes.</summary>
        public event Action Destroyed;

        /// <summary>Raised on every hit. Carries (health, maxHealth).</summary>
        public event Action<int, int> Damaged;

        // ---------------------------------------------------------------- moving house

        /// <summary>Tiles a second, on the backs of whoever can be spared.</summary>
        public const float CarryingSpeed = 0.4f;

        /// <summary>Nobody carries it past a hero this near.</summary>
        const int Fright = 2;

        public bool IsMoving => _data.Moving;

        /// <summary>Held up by a hero, or by the way being shut.</summary>
        public bool IsHeldUp { get; private set; }

        /// <summary>How much of the way is behind it, in hundredths.</summary>
        public int WayDone => _data.Steps == 0 ? 0 : _data.Cell == _data.Destination ? 100
            : Mathf.Min(99, Mathf.Max(0, 100 - 100 * (_data.Path.Count - _data.PathIndex) / _data.Steps));

        /// <summary>Raised when it sets out.</summary>
        public event Action SetOut;

        GridManager _grid;
        GridWalker _walker;

        /// <summary>Gives it somewhere to go. Without this it stays where it is, as in most of the game.</summary>
        public void AllowMoving(GridManager grid, Vector2Int destination)
        {
            _grid = grid;
            _data.Destination = destination;
            _walker = new GridWalker(grid, transform, _data) { MoveSpeed = CarryingSpeed };
            if (_data.Steps > 0) _data.Place(transform);
        }

        /// <summary>Where it can be carried to, on a map where it can.</summary>
        public Vector2Int? Destination => _walker != null ? _data.Destination : (Vector2Int?)null;

        public bool CanMove => _walker != null && IsAlive && !_data.Moving && _data.Cell != _data.Destination &&
                               _grid.IsConnectedToBase(_data.Destination);

        /// <summary>There is no putting it down again on the way.</summary>
        public bool Move()
        {
            if (!CanMove || !_walker.SetPath(_data.Destination)) return false;

            _data.Moving = true;
            _data.Steps = Mathf.Max(1, _data.Path.Count);
            SetOut?.Invoke();
            return true;
        }

        public void Store()
        {
            if (_data.Steps > 0) _data.Store(transform);
        }

        void GrowBack(float dt)
        {
            if (!Unbreakable || Health >= MaxHealth) return;

            _grown += MaxHealth / SecondsToGrowBack * dt;
            int whole = Mathf.FloorToInt(_grown);
            _grown -= whole;
            Health = Mathf.Min(MaxHealth, Health + whole);
        }

        void Update()
        {
            GrowBack(Time.deltaTime);
            if (_walker == null || !_data.Moving || !IsAlive) return;

            IsHeldUp = _battlefield != null && _battlefield.TryFindNearestEnemy(this, Fright, out _) ||
                       !_walker.HasPath && !_walker.SetPath(_data.Destination);
            if (IsHeldUp) return;

            _walker.Advance(Time.deltaTime);
            _data.Cell = _walker.CurrentCell;
            if (_data.Cell == _data.Destination && !_walker.HasPath) _data.Moving = false;
        }

        Battlefield _battlefield;
        HeartData _data = new HeartData { Health = DefaultHealth, MaxHealth = DefaultHealth };

        public void Configure(Battlefield battlefield, Vector2Int cell, int maxHealth, HeartData data = null)
        {
            _battlefield = battlefield;
            _data = data ?? new HeartData();
            if (_data.MaxHealth == 0)
            {
                _data.Cell = cell;
                Health = MaxHealth = Mathf.Max(1, maxHealth);
            }

            if (_battlefield != null) _battlefield.Register(this);
        }

        void OnDestroy()
        {
            if (_battlefield != null) _battlefield.Unregister(this);
        }

        public void TakeDamage(int amount, ICombatant from)
        {
            if (amount <= 0 || !IsAlive) return;

            Striker = from;
            Health = Mathf.Max(Unbreakable ? 1 : 0, Health - amount);

            if (_battlefield != null) _battlefield.ReportHit(this, amount);
            Damaged?.Invoke(Health, MaxHealth);
            if (Health == 0) Destroyed?.Invoke();
        }
    }
}
