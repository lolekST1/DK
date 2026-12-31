using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// The grubs in the hatcheries. Each tile breeds them slowly and keeps a few, so what feeds a
    /// garrison is floor space: a hatchery too small for the mouths in the dungeon is eaten bare
    /// and stays that way.
    /// </summary>
    public class Larder : MonoBehaviour
    {
        public const int GrubsPerTile = 3;
        public const float SecondsPerGrub = 16f;

        RoomManager _rooms;
        LarderData _data = new LarderData();

        /// <summary>Raised when the number of grubs on a tile changed.</summary>
        public event Action<Vector2Int> Changed;

        public int Grubs
        {
            get
            {
                int total = 0;
                foreach (float stock in _data.Stock) total += Mathf.FloorToInt(stock);
                return total;
            }
        }

        public void Configure(RoomManager rooms, LarderData data = null)
        {
            _rooms = rooms;
            _data = data ?? new LarderData();
            if (_data.Stock.Length == 0) _data.Stock = new float[rooms.Grid.Width * rooms.Grid.Depth];
            rooms.RoomChanged += OnRoomChanged;
        }

        void OnDestroy()
        {
            if (_rooms != null) _rooms.RoomChanged -= OnRoomChanged;
        }

        void OnRoomChanged(int x, int z)
        {
            var cell = new Vector2Int(x, z);
            if (_rooms.GetRoom(cell) != RoomType.Hatchery)
            {
                _data.Stock[_rooms.Grid.Index(cell)] = 0f;
                return;
            }

            // A new one comes with its first grub, or the first creature starves waiting for it.
            _data.Stock[_rooms.Grid.Index(cell)] = 1f;
            Changed?.Invoke(cell);
        }

        void Update()
        {
            if (_rooms == null) return;

            foreach (var cell in _rooms.TilesOf(RoomType.Hatchery))
            {
                int index = _rooms.Grid.Index(cell);
                float before = _data.Stock[index];
                if (before >= GrubsPerTile) continue;

                float after = Mathf.Min(GrubsPerTile, before + Time.deltaTime / SecondsPerGrub);
                _data.Stock[index] = after;
                if (Mathf.FloorToInt(after) != Mathf.FloorToInt(before)) Changed?.Invoke(cell);
            }
        }

        public int StockAt(Vector2Int cell) =>
            _rooms != null && _rooms.Grid.InBounds(cell.x, cell.y) ? Mathf.FloorToInt(_data.Stock[_rooms.Grid.Index(cell)]) : 0;

        /// <summary>The nearest tile with something on it.</summary>
        public bool TryFindMeal(Vector2Int from, out Vector2Int cell)
        {
            cell = default;
            int best = int.MaxValue;

            foreach (var tile in _rooms.TilesOf(RoomType.Hatchery))
            {
                if (StockAt(tile) < 1) continue;

                int distance = Mathf.Abs(tile.x - from.x) + Mathf.Abs(tile.y - from.y);
                if (distance >= best) continue;

                best = distance;
                cell = tile;
            }

            return best != int.MaxValue;
        }

        /// <summary>Grubs from somewhere else, for as many as there is room. Returns how many that was.</summary>
        public int Restock(int grubs)
        {
            int put = 0;
            foreach (var cell in _rooms.TilesOf(RoomType.Hatchery))
            {
                int more = Mathf.Min(grubs - put, GrubsPerTile - StockAt(cell));
                if (more <= 0) continue;

                int index = _rooms.Grid.Index(cell);
                _data.Stock[index] = Mathf.Min(GrubsPerTile, _data.Stock[index] + more);
                put += more;
                Changed?.Invoke(cell);
            }

            return put;
        }

        /// <summary>False when somebody else got there first.</summary>
        public bool TryEat(Vector2Int cell)
        {
            if (StockAt(cell) < 1) return false;

            _data.Stock[_rooms.Grid.Index(cell)] -= 1f;
            Changed?.Invoke(cell);
            return true;
        }
    }
}
