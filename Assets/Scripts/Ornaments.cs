using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    [Serializable]
    public class OrnamentPiece
    {
        public Ornament Kind;
        public Vector2Int Cell;
    }

    [Serializable]
    public class OrnamentsData
    {
        /// <summary>By <see cref="Ornament"/>: how many are waiting to be put somewhere.</summary>
        public int[] Stock = new int[OutingCatalog.Ornaments.Length];
        public List<OrnamentPiece> Pieces = new List<OrnamentPiece>();
    }

    /// <summary>
    /// What was brought from above to look at. It stands on plain floor, is in nobody's way and
    /// is worth nothing to anybody but the player. Whatever is put on the same tile afterwards
    /// has the right of way, and the ornament goes back on the shelf instead of being lost.
    /// </summary>
    public class Ornaments
    {
        readonly GridManager _grid;
        readonly RoomManager _rooms;
        readonly Defences _defences;
        readonly OrnamentsData _data;

        public IReadOnlyList<OrnamentPiece> Pieces => _data.Pieces;

        /// <summary>Something was placed, taken back or brought in.</summary>
        public event Action Changed;

        public Ornaments(GridManager grid, RoomManager rooms, Defences defences, OrnamentsData data)
        {
            _grid = grid;
            _rooms = rooms;
            _defences = defences;
            _data = data;
            grid.TileChanged += (x, z) => MakeWay(new Vector2Int(x, z));
            rooms.RoomChanged += (x, z) => MakeWay(new Vector2Int(x, z));
            defences.Placed += piece => MakeWay(piece.Cell);
        }

        public OrnamentPiece At(Vector2Int cell) => _data.Pieces.Find(p => p.Cell == cell);

        public int InStock(Ornament kind) => _data.Stock[(int)kind];

        /// <summary>On the shelf and on the floor together.</summary>
        public int Owned(Ornament kind) => InStock(kind) + _data.Pieces.FindAll(p => p.Kind == kind).Count;

        public bool HasAny => _data.Pieces.Count > 0 || Array.Exists(_data.Stock, n => n > 0);

        public void Receive(Ornament kind)
        {
            _data.Stock[(int)kind]++;
            Changed?.Invoke();
        }

        bool IsFree(Vector2Int cell) => _grid.IsWalkable(cell) && _rooms.GetRoom(cell) == RoomType.None && _defences.At(cell) == null;

        public bool CanPlace(Ornament kind, Vector2Int cell, out string reason)
        {
            reason = InStock(kind) == 0 ? T("none left: another outing may bring one", "żadnej już nie ma, ale kolejna wyprawa może coś przynieść")
                : !_grid.IsWalkable(cell) || !_grid.IsConnectedToBase(cell) ? T("needs dug-out floor", "tu trzeba najpierw wykopać podłogę")
                : !IsFree(cell) || At(cell) != null ? T("only on empty floor", "ozdoba zmieści się tylko na pustej podłodze") : null;
            return reason == null;
        }

        public bool Place(Ornament kind, Vector2Int cell)
        {
            if (!CanPlace(kind, cell, out _)) return false;

            _data.Stock[(int)kind]--;
            _data.Pieces.Add(new OrnamentPiece { Kind = kind, Cell = cell });
            Changed?.Invoke();
            return true;
        }

        /// <summary>Back on the shelf with it.</summary>
        public bool Take(Vector2Int cell)
        {
            var piece = At(cell);
            if (piece == null) return false;

            _data.Pieces.Remove(piece);
            _data.Stock[(int)piece.Kind]++;
            Changed?.Invoke();
            return true;
        }

        void MakeWay(Vector2Int cell)
        {
            if (_data.Pieces.Count > 0 && !IsFree(cell)) Take(cell);
        }
    }
}
