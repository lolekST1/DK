using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// The way for somebody who can dig. <see cref="Pathfinder"/> only knows floor; this goes
    /// through rock as well, at a price, and still not through granite, liquid or gems.
    /// </summary>
    public static class Tunnel
    {
        public static readonly Vector2Int[] Sides =
            { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        /// <summary>
        /// The cheapest way to the first cell that will do, without the one it starts from, or null.
        /// It keeps off whatever is shunned.
        /// </summary>
        public static List<Vector2Int> Route(GridManager grid, Vector2Int start, Predicate<Vector2Int> there, int floor, int rock,
                                             Predicate<Vector2Int> shunned = null)
        {
            var from = new Dictionary<Vector2Int, Vector2Int>();
            var cost = new Dictionary<Vector2Int, int> { [start] = 0 };
            var open = new SortedSet<(int cost, int index)> { (0, grid.Index(start)) };

            while (open.Count > 0)
            {
                var nearest = open.Min;
                open.Remove(nearest);
                var at = new Vector2Int(nearest.index % grid.Width, nearest.index / grid.Width);

                if (there(at))
                {
                    var way = new List<Vector2Int>();
                    for (var cell = at; cell != start; cell = from[cell]) way.Add(cell);
                    way.Reverse();
                    return way;
                }

                foreach (var side in Sides)
                {
                    var next = at + side;
                    bool walkable = grid.IsWalkable(next);
                    if (!walkable && (!grid.IsDiggable(next.x, next.y) || grid.GetTileState(next.x, next.y) == TileState.GemSeam)) continue;
                    if (shunned != null && shunned(next)) continue;

                    int price = nearest.cost + (walkable ? floor : rock);
                    if (cost.TryGetValue(next, out int known))
                    {
                        if (known <= price) continue;
                        open.Remove((known, grid.Index(next)));
                    }

                    cost[next] = price;
                    from[next] = at;
                    open.Add((price, grid.Index(next)));
                }
            }

            return null;
        }
    }
}
