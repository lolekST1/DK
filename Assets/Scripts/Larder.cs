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
        readonly Dictionary<Vector2Int, float> _stock = new Dictionary<Vector2Int, float>();

        /// <summary>Raised when the number of grubs on a tile changed.</summary>
        public event Action<Vector2Int> Changed;

        public int Grubs
        {
            get
            {
                int total = 0;
                foreach (var stock in _stock.Values) total += Mathf.FloorToInt(stock);
                return total;
            }
        }

        public void Configure(RoomManager rooms)
        {
            _rooms = rooms;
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
                _stock.Remove(cell);
                return;
            }

            // A new one comes with its first grub, or the first creature starves waiting for it.
            _stock[cell] = 1f;
            Changed?.Invoke(cell);
        }

        void Update()
        {
            if (_rooms == null) return;

            foreach (var cell in _rooms.TilesOf(RoomType.Hatchery))
            {
                float before = _stock[cell];
                if (before >= GrubsPerTile) continue;

                float after = Mathf.Min(GrubsPerTile, before + Time.deltaTime / SecondsPerGrub);
                _stock[cell] = after;
                if (Mathf.FloorToInt(after) != Mathf.FloorToInt(before)) Changed?.Invoke(cell);
            }
        }

        public int StockAt(Vector2Int cell) => _stock.TryGetValue(cell, out float stock) ? Mathf.FloorToInt(stock) : 0;

        /// <summary>The nearest tile with something on it.</summary>
        public bool TryFindMeal(Vector2Int from, out Vector2Int cell)
        {
            cell = default;
            int best = int.MaxValue;

            foreach (var entry in _stock)
            {
                if (entry.Value < 1f) continue;

                int distance = Mathf.Abs(entry.Key.x - from.x) + Mathf.Abs(entry.Key.y - from.y);
                if (distance >= best) continue;

                best = distance;
                cell = entry.Key;
            }

            return best != int.MaxValue;
        }

        /// <summary>False when somebody else got there first.</summary>
        public bool TryEat(Vector2Int cell)
        {
            if (StockAt(cell) < 1) return false;

            _stock[cell] -= 1f;
            Changed?.Invoke(cell);
            return true;
        }
    }
}
