using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// What the keeper has seen. A tile is known once it lies within sight of floor joined to
    /// the heart, and never forgotten. The portal, the hero gate and the buried caches are all
    /// carved from the first frame, so without this the map gives every one of them away.
    ///
    /// Digging into the dark is allowed: that is what exploring is.
    /// </summary>
    public class Exploration
    {
        /// <summary>How far past the last dug tile the rock can be made out.</summary>
        public const int Sight = 2;

        readonly GridManager _grid;
        readonly bool[,] _explored;
        readonly HashSet<Vector2Int> _falseMarks = new HashSet<Vector2Int>();

        public Exploration(GridManager grid)
        {
            _grid = grid;
            _explored = new bool[grid.Width, grid.Depth];
            grid.TileDug += (x, z, was) => Refresh();
            Refresh();
        }

        /// <summary>Raised for each tile the first time it is seen.</summary>
        public event Action<int, int> Revealed;

        public bool IsExplored(int x, int z) => _grid.InBounds(x, z) && _explored[x, z];

        public bool IsExplored(Vector2Int cell) => IsExplored(cell.x, cell.y);

        /// <summary>Raised when a mark over an unseen cavern is made or taken back.</summary>
        public event Action<int, int> FalseMarkChanged;

        /// <summary>
        /// A cavern nobody has seen takes a mark like any rock would. Refusing one would draw
        /// the portal, the gate and every cache on the map for whoever drags across the dark.
        /// Nothing is queued: there is nothing to dig, and the mark goes once the place is seen.
        /// </summary>
        public void SetFalseMark(Vector2Int cell, bool on)
        {
            if (IsExplored(cell) || !_grid.IsWalkable(cell.x, cell.y)) return;
            if (on ? _falseMarks.Add(cell) : _falseMarks.Remove(cell)) FalseMarkChanged?.Invoke(cell.x, cell.y);
        }

        /// <summary>Marked for digging, as far as the player can tell.</summary>
        public bool LooksMarked(int x, int z) =>
            _grid.IsMarkedForDigging(x, z) || !IsExplored(x, z) && _falseMarks.Contains(new Vector2Int(x, z));

        void Refresh()
        {
            for (int x = 0; x < _grid.Width; x++)
            for (int z = 0; z < _grid.Depth; z++)
                if (_grid.IsConnectedToBase(x, z)) LookAround(x, z);
        }

        void LookAround(int cx, int cz)
        {
            for (int x = cx - Sight; x <= cx + Sight; x++)
            for (int z = cz - Sight; z <= cz + Sight; z++)
            {
                if (!_grid.InBounds(x, z) || _explored[x, z]) continue;

                _explored[x, z] = true;
                Revealed?.Invoke(x, z);
            }
        }
    }
}
