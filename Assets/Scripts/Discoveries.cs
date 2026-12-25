using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    public enum FindKind
    {
        /// <summary>A heap of gold in a hole.</summary>
        Hoard,

        /// <summary>A room somebody else built and paid for.</summary>
        OldRoom,

        /// <summary>A creature that has been waiting for anybody at all.</summary>
        Prisoner,

        /// <summary>Gold, and the two heroes who died guarding it. They are still guarding it.</summary>
        Tomb,

        /// <summary>Where the heart is to be carried to. Known from the start.</summary>
        Refuge,
    }

    /// <summary>One thing the map hides, and what is in it.</summary>
    [Serializable]
    public class Find
    {
        public FindKind Kind;
        public Vector2Int Cell;
        public int Radius;
        public int Gold;
        public RoomType Room;
        public CreatureKind Who;
        public bool Opened;
    }

    /// <summary>
    /// What happens when the player breaks into something. Nothing says beforehand which kind
    /// it is, so opening one up is a bet: most of them pay, and one of them hits back.
    /// </summary>
    public class Discoveries
    {
        readonly GridManager _grid;
        readonly RoomManager _rooms;
        readonly LooseGold _loose;
        readonly CreatureManager _creatures;
        readonly HeroManager _heroes;
        readonly List<Find> _finds;

        /// <summary>Raised once for each, when it is opened.</summary>
        public event Action<Find> Opened;

        /// <summary>How many chambers have been broken into. Heaps of gold are not chambers.</summary>
        public int ChambersOpened
        {
            get
            {
                int count = 0;
                foreach (var find in _finds) if (find.Opened && find.Radius > 0 && find.Kind != FindKind.Refuge) count++;
                return count;
            }
        }

        public Discoveries(GridManager grid, RoomManager rooms, LooseGold loose, Exploration fog,
                           CreatureManager creatures, HeroManager heroes, List<Find> finds)
        {
            _grid = grid;
            _rooms = rooms;
            _loose = loose;
            _creatures = creatures;
            _heroes = heroes;
            _finds = finds;

            // Gold is dropped as soon as it is seen, and not before, or the total on the floor
            // would give it away. The rest waits until there is a way in.
            fog.Revealed += (x, z) => OpenAll(f => f.Kind == FindKind.Hoard && f.Cell.x == x && f.Cell.y == z);
            grid.TileDug += (_, _, _) => OpenAll(f => f.Kind != FindKind.Hoard && _grid.IsConnectedToBase(f.Cell));
        }

        void OpenAll(Predicate<Find> when)
        {
            foreach (var find in _finds)
            {
                if (find.Opened || !when(find)) continue;

                // Nobody can tell a tomb from the outside, so before the war it is only gold:
                // guards would end a run that has no creatures yet.
                if (find.Kind == FindKind.Tomb && _heroes.WavesSent == 0) find.Kind = FindKind.Hoard;

                find.Opened = true;
                Open(find);
                Opened?.Invoke(find);
            }
        }

        void Open(Find find)
        {
            if (find.Gold > 0) _loose.Drop(find.Cell, find.Gold);

            switch (find.Kind)
            {
                case FindKind.OldRoom:
                    _rooms.Inherit(find.Cell, find.Radius, find.Room);
                    break;
                case FindKind.Prisoner:
                    _creatures.Welcome(find.Who, find.Cell);
                    break;
                case FindKind.Tomb:
                    _heroes.Wake(find.Cell, HeroKind.Knight, HeroKind.Archer);
                    break;
            }
        }
    }
}
