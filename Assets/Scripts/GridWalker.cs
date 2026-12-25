using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// Walks a transform along a grid route. Owns the path, the index into it, and the turning,
    /// so a state machine only has to say where it wants to go and whether it has arrived.
    ///
    /// A path is only ever valid from the cell it starts at, because <see cref="Advance"/>
    /// moves in a straight line to the next waypoint and only the grid guarantees that line is
    /// clear. <see cref="SetPath"/> therefore always routes from where the walker is standing
    /// right now, and clears the route when there is no way through — there is no way to ask
    /// this class to resume a stale one.
    /// </summary>
    public class GridWalker
    {
        public float MoveSpeed = 3f;
        public float TurnSpeed = 12f;

        readonly GridManager _grid;
        readonly Transform _transform;
        readonly ActorData _data;

        public GridWalker(GridManager grid, Transform transform, ActorData data)
        {
            _grid = grid;
            _transform = transform;
            _data = data;
        }

        public Vector2Int CurrentCell => _grid.WorldToCell(_transform.position);

        /// <summary>The tile it is about to step onto, or the one it stands on.</summary>
        public Vector2Int NextCell => HasPath ? _data.Path[_data.PathIndex] : CurrentCell;

        /// <summary>True while there are waypoints left to walk.</summary>
        public bool HasPath => _data.PathIndex < _data.Path.Count;

        /// <summary>
        /// Routes to a goal. False when there is no way through, and the route is cleared.
        ///
        /// Mid-stride it routes from the cell being walked *into*, not the one being left, and
        /// that step stays at the front. Routing from the cell behind would put its centre —
        /// a point already passed — at the head of the new route, so a chase that re-routes
        /// several times a second walks backwards as often as forwards. That is what made
        /// creatures rock on the spot in front of a hero instead of closing on it.
        /// </summary>
        public bool SetPath(Vector2Int goal)
        {
            var from = HasPath ? _data.Path[_data.PathIndex] : CurrentCell;

            _data.PathIndex = 0;
            return Pathfinder.TryFindPath(_grid, from, goal, _data.Path);
        }

        /// <summary>Whether a route exists, without committing to walking it.</summary>
        public bool CanReach(Vector2Int goal, List<Vector2Int> scratch) =>
            Pathfinder.TryFindPath(_grid, CurrentCell, goal, scratch);

        public void Stop()
        {
            _data.Path.Clear();
            _data.PathIndex = 0;
        }

        /// <summary>Advances along the route. Returns true while still moving.</summary>
        public bool Advance(float dt)
        {
            while (_data.PathIndex < _data.Path.Count)
            {
                // The roof has come down since the route was laid.
                if (!_grid.IsWalkable(_data.Path[_data.PathIndex]))
                {
                    Stop();
                    return false;
                }

                var waypoint = _grid.CellToWorld(_data.Path[_data.PathIndex]);
                var position = _transform.position;
                var flatDelta = new Vector3(waypoint.x - position.x, 0f, waypoint.z - position.z);

                if (flatDelta.sqrMagnitude <= 0.0025f)
                {
                    _data.PathIndex++;
                    continue;
                }

                float step = MoveSpeed * dt;
                if (flatDelta.magnitude <= step)
                {
                    _transform.position = new Vector3(waypoint.x, position.y, waypoint.z);
                    _data.PathIndex++;
                    continue;
                }

                _transform.position = position + flatDelta.normalized * step;
                FaceTowards(waypoint, dt);
                return true;
            }

            return false;
        }

        public void FaceTowards(Vector3 worldPoint, float dt)
        {
            var flat = new Vector3(worldPoint.x - _transform.position.x, 0f,
                                   worldPoint.z - _transform.position.z);
            if (flat.sqrMagnitude < 0.0001f) return;

            var wanted = Quaternion.LookRotation(flat, Vector3.up);
            _transform.rotation = Quaternion.Slerp(_transform.rotation, wanted, 1f - Mathf.Exp(-TurnSpeed * dt));
        }
    }
}
