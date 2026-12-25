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

        readonly int _sight;
        readonly GridManager _grid;
        readonly ExplorationData _data;

        public Exploration(GridManager grid, ExplorationData data = null, int sight = Sight)
        {
            _sight = sight;
            _grid = grid;
            _data = data ?? new ExplorationData();
            if (_data.Seen.Length == 0)
            {
                _data.Seen = new bool[grid.Width * grid.Depth];
                _data.Fooled = new bool[grid.Width * grid.Depth];
            }

            _looked = new bool[grid.Width * grid.Depth];
            grid.TileDug += (x, z, was) => Refresh();
            Refresh();
        }

        /// <summary>Raised for each tile the first time it is seen.</summary>
        public event Action<int, int> Revealed;

        public bool IsExplored(int x, int z) => _grid.InBounds(x, z) && _data.Seen[_grid.Index(x, z)];

        public bool IsExplored(Vector2Int cell) => IsExplored(cell.x, cell.y);

        /// <summary>Raised when a mark over an unseen cavern is made or taken back.</summary>
        public event Action<int, int> FalseMarkChanged;

        /// <summary>
        /// A cavern or a lake nobody has seen takes a mark like any rock would. Refusing one would draw
        /// the portal, the gate and every cache on the map for whoever drags across the dark.
        /// Nothing is queued: there is nothing to dig, and the mark goes once the place is seen.
        /// </summary>
        public void SetFalseMark(Vector2Int cell, bool on)
        {
            if (IsExplored(cell) || !_grid.InBounds(cell.x, cell.y) || _grid.IsDiggable(cell.x, cell.y)) return;
            if (_data.Fooled[_grid.Index(cell)] == on) return;

            _data.Fooled[_grid.Index(cell)] = on;
            FalseMarkChanged?.Invoke(cell.x, cell.y);
        }

        /// <summary>Marked for digging, as far as the player can tell.</summary>
        public bool LooksMarked(int x, int z) =>
            _grid.IsMarkedForDigging(x, z) || _grid.InBounds(x, z) && !_data.Seen[_grid.Index(x, z)] && _data.Fooled[_grid.Index(x, z)];

        // Tiles already looked round from, so a dig only costs what it opened.
        readonly bool[] _looked;

        void Refresh()
        {
            for (int x = 0; x < _grid.Width; x++)
            for (int z = 0; z < _grid.Depth; z++)
            {
                int i = _grid.Index(x, z);
                if (_looked[i] || !_grid.IsConnectedToBase(x, z)) continue;

                _looked[i] = true;
                Reveal(new Vector2Int(x, z), _sight);
            }
        }

        /// <summary>Everything this near a cell is known from now on.</summary>
        public void Reveal(Vector2Int middle, int reach)
        {
            for (int x = middle.x - reach; x <= middle.x + reach; x++)
            for (int z = middle.y - reach; z <= middle.y + reach; z++)
            {
                if (!_grid.InBounds(x, z) || _data.Seen[_grid.Index(x, z)]) continue;

                _data.Seen[_grid.Index(x, z)] = true;
                Revealed?.Invoke(x, z);
            }
        }
    }
}
