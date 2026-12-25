using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// Turns a <see cref="MapPlan"/> into ground. Runs once, on a new map; a loaded one brings
    /// its ground along.
    ///
    /// The portal and the gate go in opposite corners, so the two things the player digs
    /// towards pull in different directions and one of them bites. Which corners, and where
    /// exactly, changes with the seed. Both are carved but sealed: they exist from the first
    /// frame, and finding them is the first thing there is to do.
    /// </summary>
    public class MapMaker
    {
        const int Radius = 1;

        /// <summary>From a heart to its portal along either side, on a map with two of each.</summary>
        const int RivalPortal = 8;

        static readonly Vector2Int[] Sides =
            { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        readonly MapPlan _plan;
        readonly GridManager _grid;
        readonly RoomManager _rooms;
        readonly List<Find> _finds;
        readonly RivalData _rival;

        // Places nothing may be put on top of, and that have to stay within reach.
        readonly List<Vector2Int> _landmarks = new List<Vector2Int>();

        public static void LayOut(MapPlan plan, GridManager grid, RoomManager rooms, List<Find> finds, RivalData rival) =>
            new MapMaker(plan, grid, rooms, finds, rival).LayOut();

        MapMaker(MapPlan plan, GridManager grid, RoomManager rooms, List<Find> finds, RivalData rival)
        {
            _rival = rival;
            _plan = plan;
            _grid = grid;
            _rooms = rooms;
            _finds = finds;
        }

        void LayOut()
        {
            var random = new System.Random(_plan.Seed);
            bool east = random.Next(2) == 0, north = random.Next(2) == 0;

            Vector2Int Corner(bool e, bool n) => new Vector2Int(
                _grid.Width * (e ? 3 : 1) / 4 + random.Next(-2, 3),
                _grid.Depth * (n ? 3 : 1) / 4 + random.Next(-2, 3));

            var portal = Corner(east, north);
            // Two keepers start level, so both have their portal just as near.
            if (_plan.Rival) portal = _grid.BaseCell + new Vector2Int(east ? RivalPortal : -RivalPortal, north ? RivalPortal : -RivalPortal);
            if (!_plan.NoPortal)
            {
                _grid.CarveChamber(portal, Radius);
                _rooms.BuildPortal(portal, Radius);
            }

            var gate = Corner(!east, !north);
            _grid.CarveChamber(gate, Radius);
            _rooms.BuildHeroGate(gate, Radius);

            // Gems never run out, so they lie as far from everything as the map goes: in the
            // corner behind the portal, where whoever digs them has to be looked after.
            var gems = new Vector2Int(east ? 3 : _grid.Width - 4, north ? _grid.Depth - 4 : 3);
            if (!_plan.NoGems)
            {
                _grid.PlaceGems(gems);
                _grid.PlaceGems(gems + new Vector2Int(1, 0));
                _grid.PlaceGems(gems + new Vector2Int(0, 1));
            }

            _landmarks.AddRange(new[] { portal, gate, gems });
            if (_plan.Goal == Goal.MoveHeart)
            {
                // As far from the gate as from the portal, so the way there is a way of its own.
                var refuge = Corner(east, !north);
                _grid.CarveChamber(refuge, Radius);
                _finds.Add(new Find { Kind = FindKind.Refuge, Cell = refuge, Radius = Radius });
                _landmarks.Add(refuge);
            }

            if (_plan.Rival)
            {
                // Off the way to the player's portal and to the gate, with its own portal behind it.
                _rival.HeartCell = Corner(east, !north);
                _rival.PortalCell = _rival.HeartCell + new Vector2Int(east ? RivalPortal : -RivalPortal, north ? -RivalPortal : RivalPortal);
                _grid.CarveChamber(_rival.HeartCell, _plan.StartingChamber);
                _grid.CarveChamber(_rival.PortalCell, Radius);
                _landmarks.Add(_rival.HeartCell);
                _landmarks.Add(_rival.PortalCell);
            }

            for (int i = 0; i < _plan.Caches; i++)
                Bury(random, 0, new Find { Kind = FindKind.Hoard, Gold = _plan.CacheGold });

            // From here on a stream of its own, so that what a map has in it does not move the
            // portal of the same seed on a map that has not.
            random = new System.Random(_plan.Seed ^ 0x7E44A1);
            for (int i = 0; i < _plan.Ruins; i++) Bury(random, 1, Ruin(random, i));
            for (int i = 0; i < _plan.Ridges; i++) Spill(random, TileState.Granite, _plan.RidgeSize);
            for (int i = 0; i < _plan.Lakes; i++) Spill(random, TileState.Water, _plan.LakeSize);
            for (int i = 0; i < _plan.LavaPools; i++) Spill(random, TileState.Lava, _plan.LavaSize);
        }

        // ---------------------------------------------------------------- chambers

        Find Ruin(System.Random random, int index)
        {
            // In turn and not at random, so that no map is all tombs.
            switch (_plan.Prisoners ? 2 : index % 3)
            {
                case 0:
                    var left = new List<RoomType> { RoomType.Library, RoomType.Hatchery, RoomType.TrainingRoom, RoomType.GuardPost };
                    left.RemoveAll(_plan.Banned.Contains);
                    return new Find { Kind = FindKind.OldRoom, Room = _plan.Goal == Goal.Scholar ? RoomType.Library : left[random.Next(left.Count)] };
                case 1:
                    return new Find { Kind = FindKind.Tomb, Gold = 250 };
                default:
                    return new Find { Kind = FindKind.Prisoner, Who = CreatureCatalog.All[random.Next(CreatureCatalog.All.Length)] };
            }
        }

        /// <summary>Bounded, so an unlucky seed ends up with fewer of them and not with a hang.</summary>
        void Bury(System.Random random, int radius, Find find)
        {
            for (int tries = 0; tries < 200; tries++)
            {
                int edge = 2 + radius;
                var cell = new Vector2Int(random.Next(edge, _grid.Width - edge), random.Next(edge, _grid.Depth - edge));
                if (Near(cell, 5 + radius) || !Apart(cell, _grid.BaseCell, 8)) continue;

                _grid.CarveChamber(cell, radius);
                find.Cell = cell;
                find.Radius = radius;
                _finds.Add(find);
                _landmarks.Add(cell);
                return;
            }
        }

        bool Near(Vector2Int cell, int distance)
        {
            foreach (var place in _landmarks)
                if (!Apart(cell, place, distance)) return true;

            return false;
        }

        static bool Apart(Vector2Int a, Vector2Int b, int distance) =>
            Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y)) >= distance;

        // ---------------------------------------------------------------- terrain

        /// <summary>
        /// Lets a patch of something grow from one tile. A patch that would cut a landmark off
        /// from the heart is taken back: water can be bridged, but a map must not depend on it.
        /// </summary>
        void Spill(System.Random random, TileState what, int size)
        {
            for (int tries = 0; tries < 30; tries++)
            {
                var seed = new Vector2Int(random.Next(1, _grid.Width - 1), random.Next(1, _grid.Depth - 1));
                if (!CanCover(seed)) continue;

                // Granite runs in ridges, liquids lie in pools.
                var drift = Sides[random.Next(Sides.Length)];
                var patch = new List<Vector2Int> { seed };
                var before = new List<TileState> { _grid.GetTileState(seed.x, seed.y) };
                _grid.Reshape(seed, what);

                for (int step = 0; step < size * 6 && patch.Count < size; step++)
                {
                    bool ridge = what == TileState.Granite;
                    var from = patch[ridge ? patch.Count - 1 - random.Next(Mathf.Min(3, patch.Count)) : random.Next(patch.Count)];
                    var next = from + (ridge && random.Next(3) > 0 ? drift : Sides[random.Next(Sides.Length)]);
                    if (!CanCover(next)) continue;

                    patch.Add(next);
                    before.Add(_grid.GetTileState(next.x, next.y));
                    _grid.Reshape(next, what);
                }

                if (patch.Count >= size / 2 && EverythingInReach()) return;
                for (int i = 0; i < patch.Count; i++) _grid.Reshape(patch[i], before[i]);
            }
        }

        bool CanCover(Vector2Int cell) =>
            _grid.IsDiggable(cell.x, cell.y) && _grid.GetTileState(cell.x, cell.y) != TileState.GemSeam &&
            Apart(cell, _grid.BaseCell, 5) && !Near(cell, 3) && !(_plan.Rival && !Apart(cell, _rival.HeartCell, 5));

        /// <summary>Whether digging alone still gets everywhere that matters.</summary>
        bool EverythingInReach()
        {
            var seen = new HashSet<Vector2Int> { _grid.BaseCell };
            var queue = new Queue<Vector2Int>(seen);
            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                foreach (var side in Sides)
                {
                    var next = cell + side;
                    if ((_grid.IsWalkable(next) || _grid.IsDiggable(next.x, next.y)) && seen.Add(next)) queue.Enqueue(next);
                }
            }

            return _landmarks.TrueForAll(seen.Contains);
        }
    }
}
