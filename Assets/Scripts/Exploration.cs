using System;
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
