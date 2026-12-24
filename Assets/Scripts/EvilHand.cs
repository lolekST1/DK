using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>Anything on the dungeon's side the player can lift, drop and slap.</summary>
    public interface IGrabbable
    {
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

        public EvilHand(GridManager grid)
        {
            _grid = grid;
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
            Grabbed?.Invoke(target);
            return true;
        }

        /// <summary>
        /// Only onto floor joined to the heart. Dropping into a sealed cavern would strand the
        /// creature, and hand the player a free way past the rock they are meant to dig.
        /// </summary>
        public bool CanDropAt(Vector2Int cell) => _grid.IsConnectedToBase(cell);

        /// <summary>Lets go of whatever was picked up last.</summary>
        public bool TryDrop(Vector2Int cell)
        {
            if (IsEmpty || !CanDropAt(cell)) return false;

            var target = _held[_held.Count - 1];
            _held.RemoveAt(_held.Count - 1);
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
