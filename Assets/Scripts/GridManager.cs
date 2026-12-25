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

        // Layout is a 3D array with a single Y layer for now; verticality is out of scope,
        // but the storage shape means adding layers later does not change the data model.
        public int Width { get; private set; } = 20;
        public int Height { get; private set; } = 1;
        public int Depth { get; private set; } = 20;

        public Vector2Int BaseCell { get; private set; }

        TileState[,,] _states;
        bool[,,] _marked;
        readonly HashSet<Vector2Int> _queued = new HashSet<Vector2Int>();

        // Which digger has taken responsibility for which queued tile. Without this, every
        // idle imp picks the same nearest tile and they all walk to it together.
        readonly Dictionary<Vector2Int, object> _claims = new Dictionary<Vector2Int, object>();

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

        bool[] _connected;
        int[] _floodQueue;
        int _connectedVersion = -1;

        /// <summary>Number of tiles currently queued for digging.</summary>
        public int QueuedCount => _queued.Count;

        public IReadOnlyCollection<Vector2Int> QueuedTiles => _queued;

        /// <summary>Builds the grid. Call once, before anything else uses the grid.</summary>
        public void Configure(int width, int depth, int seed, float goldChance, int startingChamberRadius)
        {
            Width = Mathf.Max(2, width);
            Depth = Mathf.Max(2, depth);
            Height = 1;

            _states = new TileState[Width, Height, Depth];
            _marked = new bool[Width, Height, Depth];
            BaseCell = new Vector2Int(Width / 2, Depth / 2);

            Generate(seed, goldChance);
            CarveStartingChamber(startingChamberRadius);
        }

        void Generate(int seed, float goldChance)
        {
            var rng = new System.Random(seed);
            for (int x = 0; x < Width; x++)
            for (int z = 0; z < Depth; z++)
                _states[x, 0, z] = rng.NextDouble() < goldChance ? TileState.GoldSeam : TileState.Rock;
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

                _states[x, 0, z] = TileState.Dug;
                _marked[x, 0, z] = false;
                _queued.Remove(new Vector2Int(x, z));
                _claims.Remove(new Vector2Int(x, z));
                DugVersion++;
                TileChanged?.Invoke(x, z);
            }
        }

        /// <summary>Puts a gem seam into solid rock. The map's doing, never the player's.</summary>
        public void PlaceGems(Vector2Int cell)
        {
            if (!IsDiggable(cell.x, cell.y)) return;

            _states[cell.x, 0, cell.y] = TileState.GemSeam;
            TileChanged?.Invoke(cell.x, cell.y);
        }

        void CarveStartingChamber(int radius)
        {
            // The imp needs somewhere to stand before anything has been dug.
            for (int x = BaseCell.x - radius; x <= BaseCell.x + radius; x++)
            for (int z = BaseCell.y - radius; z <= BaseCell.y + radius; z++)
            {
                if (!InBounds(x, z)) continue;
                _states[x, 0, z] = TileState.Dug;
                _marked[x, 0, z] = false;
                DugVersion++;
                TileChanged?.Invoke(x, z);
            }
        }

        // ---------------------------------------------------------------- queries

        public bool InBounds(int x, int z) => x >= 0 && z >= 0 && x < Width && z < Depth;

        public TileState GetTileState(int x, int z) => InBounds(x, z) ? _states[x, 0, z] : TileState.Rock;

        public TileState GetTileState(int x, int y, int z) =>
            InBounds(x, z) && y >= 0 && y < Height ? _states[x, y, z] : TileState.Rock;

        /// <summary>Walkable == already dug out. Out-of-bounds is never walkable.</summary>
        public bool IsWalkable(int x, int z) => InBounds(x, z) && _states[x, 0, z] == TileState.Dug;

        public bool IsWalkable(Vector2Int cell) => IsWalkable(cell.x, cell.y);

        public bool IsDiggable(int x, int z) => InBounds(x, z) && _states[x, 0, z] != TileState.Dug;

        public bool IsMarkedForDigging(int x, int z) => InBounds(x, z) && _marked[x, 0, z];

        /// <summary>True when some other digger has already taken this tile.</summary>
        public bool IsClaimedByOther(Vector2Int cell, object digger) =>
            _claims.TryGetValue(cell, out var holder) && !ReferenceEquals(holder, digger);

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
            if (!IsDiggable(x, z) || _marked[x, 0, z]) return false;

            _marked[x, 0, z] = true;
            _queued.Add(new Vector2Int(x, z));
            TileChanged?.Invoke(x, z);
            return true;
        }

        public bool UnmarkForDigging(int x, int z)
        {
            if (!InBounds(x, z) || !_marked[x, 0, z]) return false;

            _marked[x, 0, z] = false;
            _queued.Remove(new Vector2Int(x, z));
            _claims.Remove(new Vector2Int(x, z));
            TileChanged?.Invoke(x, z);
            return true;
        }

        /// <summary>
        /// Takes responsibility for digging a queued tile. Returns false when another digger
        /// holds it, or when it is no longer queued.
        /// </summary>
        public bool TryClaimTile(Vector2Int cell, object digger)
        {
            if (!IsDiggable(cell.x, cell.y) || !IsMarkedForDigging(cell.x, cell.y)) return false;

            if (_claims.TryGetValue(cell, out var holder)) return ReferenceEquals(holder, digger);

            _claims[cell] = digger;
            return true;
        }

        /// <summary>Gives a claimed tile back. Claims held by others are left alone.</summary>
        public void ReleaseTile(Vector2Int cell, object digger)
        {
            if (_claims.TryGetValue(cell, out var holder) && ReferenceEquals(holder, digger))
                _claims.Remove(cell);
        }

        /// <summary>Digs a tile out. Returns the gold awarded (0 for plain rock).</summary>
        public int DigOut(int x, int z)
        {
            if (!IsDiggable(x, z)) return 0;

            var was = _states[x, 0, z];

            // Still there, still marked, still somebody's: only the gold comes away.
            if (was == TileState.GemSeam)
            {
                GemsChipped?.Invoke(x, z);
                return GoldPerGem;
            }

            int gold = was == TileState.GoldSeam ? GoldPerSeam : 0;

            _states[x, 0, z] = TileState.Dug;
            _marked[x, 0, z] = false;
            _queued.Remove(new Vector2Int(x, z));
            _claims.Remove(new Vector2Int(x, z));
            DugVersion++;

            TileChanged?.Invoke(x, z);
            TileDug?.Invoke(x, z, was);
            return gold;
        }

        // ---------------------------------------------------------------- connectivity

        /// <summary>
        /// True when a dug route joins this tile to the heart. One flood answers it for the
        /// whole map and is only repeated after something has been dug, where asking A* for the
        /// portal and the hero gate used to cost two searches every single frame.
        /// </summary>
        public bool IsConnectedToBase(int x, int z)
        {
            if (!InBounds(x, z)) return false;
            if (_connectedVersion != DugVersion) FloodFromBase();
            return _connected[z * Width + x];
        }

        public bool IsConnectedToBase(Vector2Int cell) => IsConnectedToBase(cell.x, cell.y);

        void FloodFromBase()
        {
            int count = Width * Depth;
            if (_connected == null || _connected.Length != count)
            {
                _connected = new bool[count];
                _floodQueue = new int[count];
            }

            Array.Clear(_connected, 0, count);
            _connectedVersion = DugVersion;
            if (!IsWalkable(BaseCell)) return;

            int head = 0, tail = 0;
            _connected[BaseCell.y * Width + BaseCell.x] = true;
            _floodQueue[tail++] = BaseCell.y * Width + BaseCell.x;

            while (head < tail)
            {
                int index = _floodQueue[head++];
                int x = index % Width, z = index / Width;
                Visit(x + 1, z, ref tail);
                Visit(x - 1, z, ref tail);
                Visit(x, z + 1, ref tail);
                Visit(x, z - 1, ref tail);
            }
        }

        void Visit(int x, int z, ref int tail)
        {
            if (!IsWalkable(x, z)) return;

            int index = z * Width + x;
            if (_connected[index]) return;

            _connected[index] = true;
            _floodQueue[tail++] = index;
        }

        /// <summary>Tiles not dug out yet, for the F1 readout.</summary>
        public int StandingBlocks
        {
            get
            {
                int standing = 0;
                for (int x = 0; x < Width; x++)
                for (int z = 0; z < Depth; z++)
                    if (_states[x, 0, z] != TileState.Dug) standing++;

                return standing;
            }
        }

        /// <summary>Top surface height of a tile, used for placing the hover cursor.</summary>
        public float SurfaceHeight(int x, int z) => IsWalkable(x, z) ? 0f : BlockHeight;
    }
}
