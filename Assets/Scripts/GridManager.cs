using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// Owns the tile grid: state, dig queue and what is joined to what. Draws nothing — the
    /// view layer listens to the events here and builds its own meshes.
    /// </summary>
    public class GridManager : MonoBehaviour
    {
        public const float TileSize = 1f;
        public const float BlockHeight = 1f;
        public const int GoldPerSeam = 50;

        /// <summary>
        /// What one bout of digging gems pays. The gold in the rock runs out half way through a
        /// long run and this does not, but it is a long walk from the vault, and one imp to a
        /// tile is all that fits.
        /// </summary>
        public const int GoldPerGem = 10;

        /// <summary>How much longer a bout of digging gems takes than a tile of rock.</summary>
        public const float GemHardness = 3f;

        /// <summary>How much of its tile a block fills. The remainder is the seam between them.</summary>
        public const float BlockInset = 0.96f;

        public int Width => _data.Width;
        public int Height => 1;
        public int Depth => _data.Depth;

        public Vector2Int BaseCell { get; private set; }

        // Its claims say which digger has taken responsibility for which queued tile. Without
        // them, every idle imp picks the same nearest tile and they all walk to it together.
        GridData _data = new GridData();

        /// <summary>Raised whenever a tile's state or dig-mark changes (x, z).</summary>
        public event Action<int, int> TileChanged;

        /// <summary>
        /// Raised when a tile stops being solid, with what it used to be. Separate from
        /// <see cref="TileChanged"/> because rubble, sound and light only care about this one.
        /// </summary>
        public event Action<int, int, TileState> TileDug;

        /// <summary>Raised each time gems are chipped out of a seam that is still standing.</summary>
        public event Action<int, int> GemsChipped;

        /// <summary>Goes up every time the floor plan changes, so routes can be cached on it.</summary>
        public int DugVersion { get; private set; }

        // Every stretch of floor has a number, and tiles with the same one are joined. 0 is no floor.
        int[] _areas;
        int[] _floodQueue;
        int _areasVersion = -1;

        /// <summary>Number of tiles currently queued for digging.</summary>
        public int QueuedCount => _data.Queue.Count;

        public IReadOnlyList<Vector2Int> QueuedTiles => _data.Queue;

        /// <summary>Where a tile sits in every flat array that covers the map.</summary>
        public int Index(int x, int z) => z * _data.Width + x;

        public int Index(Vector2Int cell) => cell.y * _data.Width + cell.x;

        /// <summary>A number for somebody new. Claims, lairs and grudges are kept under it.</summary>
        public int NewId() => ++_data.LastId;

        /// <summary>Takes up a grid that has been played on.</summary>
        public void Resume(GridData data)
        {
            _data = data;
            BaseCell = new Vector2Int(Width / 2, Depth / 2);
            DugVersion++;
        }

        /// <summary>Builds the grid. Call once, before anything else uses the grid.</summary>
        public void Configure(int width, int depth, int seed, float goldChance, int startingChamberRadius, GridData data = null)
        {
            _data = data ?? new GridData();
            _data.Width = Mathf.Max(2, width);
            _data.Depth = Mathf.Max(2, depth);
            _data.Tiles = new TileState[Width * Depth];
            _data.Marked = new bool[Width * Depth];
            _data.Claims = new int[Width * Depth];
            BaseCell = new Vector2Int(Width / 2, Depth / 2);

            Generate(seed, goldChance);
            // The imp needs somewhere to stand before anything has been dug.
            CarveChamber(BaseCell, startingChamberRadius);
        }

        void Generate(int seed, float goldChance)
        {
            var rng = new System.Random(seed);
            for (int x = 0; x < Width; x++)
            for (int z = 0; z < Depth; z++)
                _data.Tiles[Index(x, z)] = rng.NextDouble() < goldChance ? TileState.GoldSeam : TileState.Rock;
        }

        /// <summary>
        /// Digs out a square of tiles immediately, with no queue and no imp. Used for the
        /// places the map starts with rather than the ones the player earns: the opening
        /// chamber and the portal cavern.
        /// </summary>
        public void CarveChamber(Vector2Int centre, int radius)
        {
            for (int x = centre.x - radius; x <= centre.x + radius; x++)
            for (int z = centre.y - radius; z <= centre.y + radius; z++)
            {
                if (!InBounds(x, z)) continue;

                _data.Tiles[Index(x, z)] = TileState.Dug;
                Unqueue(x, z);
                DugVersion++;
                TileChanged?.Invoke(x, z);
            }
        }

        /// <summary>Lays terrain while the map is being made. Nobody is told, because nobody is there yet.</summary>
        public void Reshape(Vector2Int cell, TileState what) => _data.Tiles[Index(cell)] = what;

        /// <summary>Turns water into something that can be walked on.</summary>
        public void Bridge(int x, int z)
        {
            if (GetTileState(x, z) != TileState.Water) return;

            _data.Tiles[Index(x, z)] = TileState.Dug;
            DugVersion++;
            TileChanged?.Invoke(x, z);
            TileDug?.Invoke(x, z, TileState.Water);
        }

        /// <summary>The roof comes down, and the tile is rock again.</summary>
        public void Collapse(Vector2Int cell)
        {
            if (!IsWalkable(cell)) return;

            _data.Tiles[Index(cell)] = TileState.Rock;
            DugVersion++;
            TileChanged?.Invoke(cell.x, cell.y);
        }

        void Unqueue(int x, int z)
        {
            int index = Index(x, z);
            if (!_data.Marked[index]) return;

            _data.Marked[index] = false;
            _data.Claims[index] = 0;
            _data.Queue.Remove(new Vector2Int(x, z));
        }

        /// <summary>Puts a gem seam into solid rock. The map's doing, never the player's.</summary>
        public void PlaceGems(Vector2Int cell)
        {
            if (!IsDiggable(cell.x, cell.y)) return;

            _data.Tiles[Index(cell)] = TileState.GemSeam;
            TileChanged?.Invoke(cell.x, cell.y);
        }

        // ---------------------------------------------------------------- queries

        public bool InBounds(int x, int z) => x >= 0 && z >= 0 && x < Width && z < Depth;

        public TileState GetTileState(int x, int z) => InBounds(x, z) ? _data.Tiles[Index(x, z)] : TileState.Rock;

        /// <summary>Walkable == already dug out. Out-of-bounds is never walkable.</summary>
        public bool IsWalkable(int x, int z) => InBounds(x, z) && _data.Tiles[Index(x, z)] == TileState.Dug;

        public bool IsWalkable(Vector2Int cell) => IsWalkable(cell.x, cell.y);

        public bool IsDiggable(int x, int z)
        {
            if (!InBounds(x, z)) return false;
            var tile = _data.Tiles[Index(x, z)];
            return tile == TileState.Rock || tile == TileState.GoldSeam || tile == TileState.GemSeam;
        }

        public bool IsLiquid(int x, int z)
        {
            if (!InBounds(x, z)) return false;
            var tile = _data.Tiles[Index(x, z)];
            return tile == TileState.Water || tile == TileState.Lava;
        }

        /// <summary>No rock in the way: floor, and what lies level with it.</summary>
        public bool IsOpen(int x, int z) => IsWalkable(x, z) || IsLiquid(x, z);

        public bool IsMarkedForDigging(int x, int z) => InBounds(x, z) && _data.Marked[Index(x, z)];

        /// <summary>True when some other digger has already taken this tile.</summary>
        public bool IsClaimedByOther(Vector2Int cell, int digger) =>
            _data.Claims[Index(cell)] != 0 && _data.Claims[Index(cell)] != digger;

        public Vector3 CellToWorld(int x, int z) =>
            new Vector3((x + 0.5f) * TileSize, 0f, (z + 0.5f) * TileSize);

        public Vector3 CellToWorld(Vector2Int cell) => CellToWorld(cell.x, cell.y);

        public Vector2Int WorldToCell(Vector3 world) => new Vector2Int(
            Mathf.FloorToInt(world.x / TileSize),
            Mathf.FloorToInt(world.z / TileSize));

        public Vector3 Center => new Vector3(Width * TileSize * 0.5f, 0f, Depth * TileSize * 0.5f);

        // ---------------------------------------------------------------- mutations

        /// <summary>Queues a rock/gold tile for digging. Returns false if it was not diggable.</summary>
        public bool MarkForDigging(int x, int z)
        {
            if (!IsDiggable(x, z) || _data.Marked[Index(x, z)]) return false;

            _data.Marked[Index(x, z)] = true;
            _data.Queue.Add(new Vector2Int(x, z));
            TileChanged?.Invoke(x, z);
            return true;
        }

        public bool UnmarkForDigging(int x, int z)
        {
            if (!IsMarkedForDigging(x, z)) return false;

            Unqueue(x, z);
            TileChanged?.Invoke(x, z);
            return true;
        }

        /// <summary>
        /// Takes responsibility for digging a queued tile. Returns false when another digger
        /// holds it, or when it is no longer queued.
        /// </summary>
        public bool TryClaimTile(Vector2Int cell, int digger)
        {
            if (!IsDiggable(cell.x, cell.y) || !IsMarkedForDigging(cell.x, cell.y)) return false;

            if (IsClaimedByOther(cell, digger)) return false;

            _data.Claims[Index(cell)] = digger;
            return true;
        }

        /// <summary>Gives a claimed tile back. Claims held by others are left alone.</summary>
        public void ReleaseTile(Vector2Int cell, int digger)
        {
            if (_data.Claims[Index(cell)] == digger) _data.Claims[Index(cell)] = 0;
        }

        /// <summary>Digs a tile out. Returns the gold awarded (0 for plain rock).</summary>
        public int DigOut(int x, int z)
        {
            if (!IsDiggable(x, z)) return 0;

            var was = _data.Tiles[Index(x, z)];

            // Still there, still marked, still somebody's: only the gold comes away.
            if (was == TileState.GemSeam)
            {
                GemsChipped?.Invoke(x, z);
                return GoldPerGem;
            }

            int gold = was == TileState.GoldSeam ? GoldPerSeam : 0;

            _data.Tiles[Index(x, z)] = TileState.Dug;
            Unqueue(x, z);
            DugVersion++;

            TileChanged?.Invoke(x, z);
            TileDug?.Invoke(x, z, was);
            return gold;
        }

        // ---------------------------------------------------------------- connectivity

        /// <summary>
        /// True when a dug route joins this tile to the heart. One pass answers it for the
        /// whole map and is only repeated after something has been dug, where asking A* for the
        /// portal and the hero gate used to cost two searches every single frame.
        /// </summary>
        public bool IsConnectedToBase(int x, int z) => Joined(new Vector2Int(x, z), BaseCell);

        /// <summary>The same between any two tiles, for whoever does not live at the player's heart.</summary>
        public bool Joined(Vector2Int a, Vector2Int b)
        {
            if (!InBounds(a.x, a.y) || !InBounds(b.x, b.y)) return false;
            if (_areasVersion != DugVersion) NumberAreas();
            int area = _areas[Index(a)];
            return area != 0 && area == _areas[Index(b)];
        }

        public bool IsConnectedToBase(Vector2Int cell) => IsConnectedToBase(cell.x, cell.y);

        void NumberAreas()
        {
            int count = Width * Depth;
            if (_areas == null || _areas.Length != count)
            {
                _areas = new int[count];
                _floodQueue = new int[count];
            }

            Array.Clear(_areas, 0, count);
            _areasVersion = DugVersion;

            // No floor is visited twice, so one queue does for all of them.
            int head = 0, tail = 0, area = 0;
            for (int start = 0; start < count; start++)
            {
                if (_data.Tiles[start] != TileState.Dug || _areas[start] != 0) continue;

                area++;
                Visit(start % Width, start / Width, area, ref tail);
                while (head < tail)
                {
                    int index = _floodQueue[head++];
                    int x = index % Width, z = index / Width;
                    Visit(x + 1, z, area, ref tail);
                    Visit(x - 1, z, area, ref tail);
                    Visit(x, z + 1, area, ref tail);
                    Visit(x, z - 1, area, ref tail);
                }
            }
        }

        void Visit(int x, int z, int area, ref int tail)
        {
            if (!IsWalkable(x, z)) return;

            int index = z * Width + x;
            if (_areas[index] != 0) return;

            _areas[index] = area;
            _floodQueue[tail++] = index;
        }

        /// <summary>Tiles not dug out yet, for the F1 readout.</summary>
        public int StandingBlocks
        {
            get
            {
                int standing = 0;
                foreach (var tile in _data.Tiles)
                    if (tile != TileState.Dug) standing++;

                return standing;
            }
        }

        /// <summary>Top surface height of a tile, used for placing the hover cursor.</summary>
        public float SurfaceHeight(int x, int z) => IsWalkable(x, z) ? 0f : BlockHeight;
    }
}
