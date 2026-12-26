using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    public enum DiggerState
    {
        Idle,
        Walking,
        Digging,
        Hauling,
    }

    /// <summary>
    /// The other keeper's imp. It digs at an imp's pace and carries every seam home before the
    /// next, so its gold is as much work as the player's. Unlike an imp it can be killed: whoever
    /// gets at the crew stops the digging, the gold and the tunnel that is on its way.
    /// </summary>
    public class RivalDigger : MonoBehaviour, ICombatant
    {
        public const int MaxHealth = 30;
        const int DoorDamage = 10;
        const float DigSeconds = 1.2f, SecondsBetweenLooks = 0.25f;

        DiggerData _data;
        GridManager _grid;
        GridWalker _walker;
        Rival _keeper;
        Battlefield _battlefield;

        readonly List<Vector2Int> _vaults = new List<Vector2Int>();

        public void Configure(Rival keeper, GridManager grid, Battlefield battlefield, Vector2Int cell, DiggerData saved = null)
        {
            _keeper = keeper;
            _grid = grid;
            _battlefield = battlefield;
            _data = saved ?? new DiggerData { Id = grid.NewId(), Health = MaxHealth };
            _walker = new GridWalker(grid, transform, _data);
            if (saved != null) _data.Place(transform);
            else transform.position = grid.CellToWorld(cell);
            battlefield.Register(this);
        }

        public DiggerData Store()
        {
            _data.Store(transform);
            return _data;
        }

        void OnDestroy() => _battlefield.Unregister(this);

        public int Id => _data.Id;
        public Side Side => Side.Rival;
        public Vector2Int Cell => _grid.WorldToCell(transform.position);
        public Vector3 Position => transform.position;
        public int Health => _data.Health;
        public bool IsAlive => _data.Health > 0;
        public bool IsStructure => false;
        public int Gold => _data.Gold;
        public DiggerState State => _data.State;

        /// <summary>Whether this rock is already somebody's.</summary>
        public bool IsAfter(Vector2Int cell) => (State == DiggerState.Walking || State == DiggerState.Digging) && _data.Target == cell;

        public void TakeDamage(int amount, ICombatant from)
        {
            if (amount <= 0 || !IsAlive) return;

            _data.Health = Mathf.Max(0, _data.Health - amount);
            _battlefield.ReportHit(this, amount);
        }

        void Update()
        {
            if (_grid == null || !IsAlive) return;

            float dt = Time.deltaTime;
            switch (State)
            {
                case DiggerState.Idle:
                    _data.Timer -= dt;
                    if (_data.Timer > 0f) return;
                    _data.Timer = SecondsBetweenLooks;
                    Decide();
                    break;

                case DiggerState.Walking:
                    if (!_grid.IsDiggable(_data.Target.x, _data.Target.y)) Stop();
                    else if (!Walk(dt))
                    {
                        _data.Timer = 0f;
                        _data.State = Beside(_data.Target) ? DiggerState.Digging : DiggerState.Idle;
                    }

                    break;

                case DiggerState.Digging:
                    if (!_grid.IsDiggable(_data.Target.x, _data.Target.y))
                    {
                        Stop();
                        break;
                    }

                    _walker.FaceTowards(_grid.CellToWorld(_data.Target), dt);
                    _data.Timer += dt;
                    if (_data.Timer < DigSeconds) break;

                    _data.Gold += _grid.DigOut(_data.Target.x, _data.Target.y);
                    Stop();
                    break;

                case DiggerState.Hauling:
                    if (Walk(dt)) break;
                    _data.Gold -= _keeper.Economy.Bank(Cell, _data.Gold);
                    Stop();
                    break;
            }
        }

        /// <summary>A door is one more thing to put a pick through. False once it has arrived.</summary>
        bool Walk(float dt)
        {
            var door = _keeper.DoorAt(_walker.NextCell);
            if (door == null || door.Cell == Cell) return _walker.Advance(dt);

            _walker.FaceTowards(door.Position, dt);
            _data.Timer += dt;
            if (_data.Timer < DigSeconds) return true;

            _data.Timer = 0f;
            door.TakeDamage(DoorDamage, this);
            return true;
        }

        void Stop()
        {
            _walker.Stop();
            _data.Timer = 0f;
            _data.State = DiggerState.Idle;
        }

        bool Beside(Vector2Int cell) => Mathf.Abs(cell.x - Cell.x) + Mathf.Abs(cell.y - Cell.y) == 1;

        void Decide()
        {
            Pathfinder.Flood(_grid, Cell);

            if (_data.Gold > 0)
            {
                _keeper.Rooms.CollectDepositCells(Cell, _vaults);
                if (TryNearest(_vaults, out var vault) && _walker.SetPath(vault))
                {
                    _data.State = DiggerState.Hauling;
                    return;
                }

                // Nowhere to put it. What is on its back stays there, and digging goes on.
            }

            int best = int.MaxValue;
            var stand = default(Vector2Int);
            foreach (var rock in _keeper.Orders)
            {
                if (!_grid.IsDiggable(rock.x, rock.y) || _keeper.IsTaken(rock)) continue;

                foreach (var side in Tunnel.Sides)
                {
                    int distance = Pathfinder.FloodDistance(rock + side);
                    if (distance < 0 || distance >= best) continue;

                    best = distance;
                    stand = rock + side;
                    _data.Target = rock;
                }
            }

            if (best != int.MaxValue && _walker.SetPath(stand)) _data.State = DiggerState.Walking;
            else if (best == int.MaxValue && !_grid.Joined(Cell, _keeper.Rooms.HeartCell)) _keeper.Orders.Insert(0, Homewards());
        }

        /// <summary>The roof came down behind it, so it digs itself out.</summary>
        Vector2Int Homewards()
        {
            var way = Tunnel.Route(_grid, Cell, c => _grid.Joined(c, _keeper.Rooms.HeartCell), 1, 1);
            if (way != null) foreach (var cell in way) if (!_grid.IsWalkable(cell)) return cell;
            return Cell;
        }

        bool TryNearest(List<Vector2Int> cells, out Vector2Int nearest)
        {
            nearest = default;
            int best = int.MaxValue;
            foreach (var cell in cells)
            {
                int distance = Pathfinder.FloodDistance(cell);
                if (distance < 0 || distance >= best) continue;

                best = distance;
                nearest = cell;
            }

            return best != int.MaxValue;
        }
    }
}
