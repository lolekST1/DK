using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// Gold lying on the dungeon floor. An imp that mined a seam it could not bank drops its
    /// load here rather than deleting it, and any imp will come back for it once there is
    /// vault space again.
    ///
    /// Neither terrain nor a room, so it is neither <see cref="GridManager"/>'s nor
    /// <see cref="RoomManager"/>'s to own: a pile sits on a dug tile regardless of what has
    /// been built there, and it disappears the moment somebody picks it up.
    /// </summary>
    public class LooseGold : MonoBehaviour
    {
        GridManager _grid;

        // One imp per pile, so a spill does not pull the whole crew across the map.
        LooseData _data = new LooseData();
        /// <summary>Gold on the floor right now, across every pile.</summary>
        public int Total { get => _data.Total; private set => _data.Total = value; }

        public int PileCount => _data.Piles.Count;

        /// <summary>Raised when a pile appeared, grew or was picked up. Carries the new total.</summary>
        public event Action<int> Changed;

        /// <summary>Raised with the tile whose pile appeared, grew or went.</summary>
        public event Action<Vector2Int> PileChanged;

        public void Configure(GridManager grid, LooseData data = null)
        {
            _grid = grid;
            _data = data ?? new LooseData();
            if (_data.Amounts.Length > 0) return;

            _data.Amounts = new int[grid.Width * grid.Depth];
            _data.Claims = new int[grid.Width * grid.Depth];
        }

        // ---------------------------------------------------------------- queries

        public int AmountAt(Vector2Int cell) =>
            _grid != null && _grid.InBounds(cell.x, cell.y) ? _data.Amounts[_grid.Index(cell)] : 0;

        public bool IsClaimedByOther(Vector2Int cell, int imp) =>
            _data.Claims[_grid.Index(cell)] != 0 && _data.Claims[_grid.Index(cell)] != imp;

        /// <summary>Every pile nobody else has claimed, nearest first.</summary>
        public void CollectPiles(Vector2Int from, int imp, List<Vector2Int> result)
        {
            result.Clear();

            for (int i = 0; i < _data.Piles.Count; i++)
            {
                var cell = _data.Piles[i];
                if (IsClaimedByOther(cell, imp)) continue;

                result.Add(cell);
            }

            result.Sort((a, b) =>
                (Mathf.Abs(a.x - from.x) + Mathf.Abs(a.y - from.y))
                .CompareTo(Mathf.Abs(b.x - from.x) + Mathf.Abs(b.y - from.y)));
        }

        // ---------------------------------------------------------------- moving gold

        /// <summary>Dumps gold on a tile. Piles merge, so a bad patch does not litter the floor.</summary>
        public void Drop(Vector2Int cell, int amount)
        {
            if (amount <= 0 || _grid == null || !_grid.InBounds(cell.x, cell.y)) return;

            if (AmountAt(cell) == 0) _data.Piles.Add(cell);

            _data.Amounts[_grid.Index(cell)] += amount;
            Total += amount;

            PileChanged?.Invoke(cell);
            Changed?.Invoke(Total);
        }

        /// <summary>Picks a pile up whole. Returns what was actually there.</summary>
        public int Take(Vector2Int cell)
        {
            int amount = AmountAt(cell);
            if (amount <= 0) return 0;

            _data.Amounts[_grid.Index(cell)] = 0;
            _data.Claims[_grid.Index(cell)] = 0;
            _data.Piles.Remove(cell);
            Total -= amount;

            PileChanged?.Invoke(cell);
            Changed?.Invoke(Total);
            return amount;
        }

        // ---------------------------------------------------------------- claims

        public bool TryClaim(Vector2Int cell, int imp)
        {
            if (AmountAt(cell) <= 0 || IsClaimedByOther(cell, imp)) return false;

            _data.Claims[_grid.Index(cell)] = imp;
            return true;
        }

        public void Release(Vector2Int cell, int imp)
        {
            if (_data.Claims[_grid.Index(cell)] == imp) _data.Claims[_grid.Index(cell)] = 0;
        }
    }
}
