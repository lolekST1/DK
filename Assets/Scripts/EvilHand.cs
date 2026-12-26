using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>Anything on the dungeon's side the player can lift, drop and slap.</summary>
    public interface IGrabbable
    {
        int Id { get; }
        bool IsHeld { get; }
        bool CanBeGrabbed { get; }
        void PickUp();
        void DropAt(Vector2Int cell);
        void Slap();
    }

    /// <summary>
    /// The Hand of Evil's rules, without the hand: what it holds, how much, and where it may
    /// let go. This is the only direct order in the game — a creature dropped next to a hero
    /// fights, one dropped in a training room trains — so where it can reach matters.
    /// </summary>
    public class EvilHand
    {
        public const int Capacity = 5;

        readonly GridManager _grid;
        readonly List<IGrabbable> _held = new List<IGrabbable>();
        readonly List<int> _data;

        public EvilHand(GridManager grid, List<int> data = null)
        {
            _grid = grid;
            _data = data ?? new List<int>();
        }

        /// <summary>Closes round whoever it was holding when the game was saved.</summary>
        public void Resume(Func<int, IGrabbable> find)
        {
            foreach (int id in _data)
                if (find(id) is IGrabbable target) _held.Add(target);
        }

        public IReadOnlyList<IGrabbable> Held => _held;

        public bool IsEmpty => _held.Count == 0;

        public event Action<IGrabbable> Grabbed;
        public event Action<IGrabbable, Vector2Int> Dropped;
        public event Action<IGrabbable> Slapped;

        public bool TryGrab(IGrabbable target)
        {
            if (target == null || !target.CanBeGrabbed || _held.Count >= Capacity) return false;

            target.PickUp();
            _held.Add(target);
            _data.Add(target.Id);
            Grabbed?.Invoke(target);
            return true;
        }

        /// <summary>Tiles it cannot reach whatever they are joined to, or null when there are none.</summary>
        public Predicate<Vector2Int> Barred;

        /// <summary>
        /// Only onto floor joined to the heart. Dropping into a sealed cavern would strand the
        /// creature, and hand the player a free way past the rock they are meant to dig.
        /// </summary>
        public bool CanDropAt(Vector2Int cell) => _grid.IsConnectedToBase(cell) && (Barred == null || !Barred(cell));

        /// <summary>Lets go of whatever was picked up last.</summary>
        public bool TryDrop(Vector2Int cell)
        {
            if (IsEmpty || !CanDropAt(cell)) return false;

            var target = _held[_held.Count - 1];
            _held.RemoveAt(_held.Count - 1);
            _data.Remove(target.Id);
            target.DropAt(cell);
            Dropped?.Invoke(target, cell);
            return true;
        }

        public bool TrySlap(IGrabbable target)
        {
            if (target == null || !target.CanBeGrabbed) return false;

            target.Slap();
            Slapped?.Invoke(target);
            return true;
        }
    }
}
