using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>
    /// The dungeon layer sitting on top of dug-out floor: which tiles have been turned into
    /// rooms, how much gold each storage tile holds, and which imp sleeps where.
    ///
    /// Terrain stays <see cref="GridManager"/>'s job. A room only ever exists on a tile that
    /// is already <see cref="TileState.Dug"/>, and dug tiles never revert, so the two layers
    /// never have to reconcile.
    ///
    /// Gold does not teleport into a counter any more: an imp carries what it mined here and
    /// drops it on a storage tile, so the vault is a physical place with a physical limit.
    /// </summary>
    public class RoomManager : MonoBehaviour
    {
        /// <summary>
        /// Gold the dungeon heart starts stocked with. Exactly two treasury tiles' worth, so
        /// the opening move is obvious without being free.
        /// </summary>
        public const int StartingGold = 100;

        /// <summary>Heart half-extent in tiles: 1 gives the classic 3x3.</summary>
        public const int HeartRadius = 1;

        GridManager _grid;

        RoomType[,] _rooms;
        int[,] _stored;

        readonly List<Vector2Int> _storageTiles = new List<Vector2Int>();

        // By room, in the order they were built.
        readonly List<Vector2Int>[] _tiles = NewTileLists();

        static List<Vector2Int>[] NewTileLists()
        {
            var lists = new List<Vector2Int>[Enum.GetValues(typeof(RoomType)).Length];
            for (int i = 0; i < lists.Length; i++) lists[i] = new List<Vector2Int>();
            return lists;
        }

        // Lair ownership is two-way so selling a tile can evict exactly one imp.
        readonly Dictionary<Vector2Int, object> _lairOwner = new Dictionary<Vector2Int, object>();
        readonly Dictionary<object, Vector2Int> _workerLair = new Dictionary<object, Vector2Int>();
        readonly Dictionary<object, Vector2Int> _workerFallback = new Dictionary<object, Vector2Int>();

        int _gold;
        int _capacity;

        /// <summary>Gold sitting in storage right now.</summary>
        public int StoredGold => _gold;

        /// <summary>Total gold every storage tile could hold.</summary>
        public int StorageCapacity => _capacity;

        public int FreeCapacity => Mathf.Max(0, _capacity - _gold);

        public Vector2Int HeartCell => _grid != null ? _grid.BaseCell : default;

        /// <summary>Where creatures walk in. Only meaningful once <see cref="HasPortal"/>.</summary>
        public Vector2Int PortalCell { get; private set; }

        public bool HasPortal => CountOf(RoomType.Portal) > 0;

        /// <summary>Where heroes come in. Only meaningful once <see cref="HasHeroGate"/>.</summary>
        public Vector2Int HeroGateCell { get; private set; }

        public bool HasHeroGate => CountOf(RoomType.HeroGate) > 0;

        /// <summary>
        /// Asked before anything is built: a reason why not, or null. What the library knows and
        /// what already stands on the floor are other classes' business, and this is how they
        /// get a say without the rooms knowing about either.
        /// </summary>
        public readonly List<Func<Vector2Int, RoomType, string>> Vetoes = new List<Func<Vector2Int, RoomType, string>>();

        /// <summary>Raised when gold or capacity moved. Carries (stored, capacity).</summary>
        public event Action<int, int> StorageChanged;

        /// <summary>Raised when a tile's room changed (x, z).</summary>
        public event Action<int, int> RoomChanged;

        /// <summary>Raised when the gold lying on one storage tile changed (x, z).</summary>
        public event Action<int, int> TileGoldChanged;

        // ---------------------------------------------------------------- setup

        public void Configure(GridManager grid)
        {
            _grid = grid;

            _rooms = new RoomType[grid.Width, grid.Depth];
            _stored = new int[grid.Width, grid.Depth];
            BuildHeart();
        }

        void BuildHeart()
        {
            var centre = _grid.BaseCell;

            for (int x = centre.x - HeartRadius; x <= centre.x + HeartRadius; x++)
            for (int z = centre.y - HeartRadius; z <= centre.y + HeartRadius; z++)
            {
                if (!_grid.IsWalkable(x, z)) continue;
                SetRoom(x, z, RoomType.DungeonHeart);
            }

            // Seed capital lives in the heart like everything else, so the HUD reads honestly
            // from the very first frame.
            DepositAnywhere(StartingGold);
        }

        /// <summary>
        /// Places the portal on already-carved floor. The map does this, not the player: the
        /// cavern starts sealed in rock, so reaching it is the first thing worth digging for.
        /// </summary>
        public void BuildPortal(Vector2Int centre, int radius)
        {
            for (int x = centre.x - radius; x <= centre.x + radius; x++)
            for (int z = centre.y - radius; z <= centre.y + radius; z++)
            {
                if (!_grid.IsWalkable(x, z)) continue;
                SetRoom(x, z, RoomType.Portal);
            }

            if (!HasPortal) return;

            PortalCell = _grid.IsWalkable(centre.x, centre.y) ? centre : TilesOf(RoomType.Portal)[0];
        }

        /// <summary>
        /// Places the hero gate on already-carved floor, the same way the portal goes down.
        /// Sealed in rock to begin with, so raids are something the player digs their way into.
        /// </summary>
        public void BuildHeroGate(Vector2Int centre, int radius)
        {
            for (int x = centre.x - radius; x <= centre.x + radius; x++)
            for (int z = centre.y - radius; z <= centre.y + radius; z++)
            {
                if (!_grid.IsWalkable(x, z)) continue;
                SetRoom(x, z, RoomType.HeroGate);
            }

            if (!HasHeroGate) return;

            HeroGateCell = _grid.IsWalkable(centre.x, centre.y) ? centre : TilesOf(RoomType.HeroGate)[0];
        }

        // ---------------------------------------------------------------- queries

        public RoomType GetRoom(int x, int z) =>
            _rooms != null && _grid.InBounds(x, z) ? _rooms[x, z] : RoomType.None;

        public RoomType GetRoom(Vector2Int cell) => GetRoom(cell.x, cell.y);

        public IReadOnlyList<Vector2Int> TilesOf(RoomType type) => _tiles[(int)type];

        public int CountOf(RoomType type) => _tiles[(int)type].Count;

        public int GetStoredGold(int x, int z) =>
            _stored != null && _grid.InBounds(x, z) ? _stored[x, z] : 0;

        /// <summary>Whether the player could paint this room here, and why not when they cannot.</summary>
        public bool CanBuild(int x, int z, RoomType type, out string reason)
        {
            var entry = RoomCatalog.Get(type);

            if (!entry.PlayerBuildable)
            {
                reason = T($"{entry.Name} cannot be built by hand", "tego nie da się zbudować");
                return false;
            }

            if (!_grid.InBounds(x, z))
            {
                reason = T("off the map", "to już poza mapą");
                return false;
            }

            if (!_grid.IsWalkable(x, z))
            {
                reason = T("needs dug-out floor", "tu trzeba najpierw wykopać podłogę");
                return false;
            }

            if (_rooms[x, z] != RoomType.None)
            {
                reason = T($"already {RoomCatalog.NameOf(_rooms[x, z])}", $"to miejsce jest już zajęte ({RoomCatalog.NameOf(_rooms[x, z]).ToLowerInvariant()})");
                return false;
            }

            foreach (var veto in Vetoes)
            {
                reason = veto(new Vector2Int(x, z), type);
                if (reason != null) return false;
            }

            if (_gold < entry.CostPerTile)
            {
                reason = T($"needs {entry.CostPerTile} gold", $"potrzeba {entry.CostPerTile} sztuk złota");
                return false;
            }

            reason = null;
            return true;
        }

        public bool CanBuild(int x, int z, RoomType type) => CanBuild(x, z, type, out _);

        /// <summary>Whether this tile holds a room the player is allowed to tear out.</summary>
        public bool CanSell(int x, int z)
        {
            var type = GetRoom(x, z);
            return type != RoomType.None && RoomCatalog.Get(type).PlayerBuildable;
        }

        // ---------------------------------------------------------------- building

        /// <summary>Pays for and places one room tile. Returns false when it was not allowed.</summary>
        public bool Build(int x, int z, RoomType type)
        {
            if (!CanBuild(x, z, type, out _)) return false;
            if (!TryWithdraw(RoomCatalog.CostOf(type))) return false;

            SetRoom(x, z, type);
            return true;
        }

        /// <summary>
        /// Tears one room tile out, refunding half its cost. Gold stored on the tile is pushed
        /// into whatever storage is left; anything that does not fit is lost, which is the
        /// player's problem for selling a full vault.
        /// </summary>
        public bool Sell(int x, int z, out int lost)
        {
            lost = 0;
            if (!CanSell(x, z)) return false;

            var type = _rooms[x, z];

            int loose = _stored[x, z];
            _stored[x, z] = 0;
            _gold -= loose;

            SetRoom(x, z, RoomType.None);

            int owed = loose + RoomCatalog.RefundOf(type);
            lost = owed - DepositAnywhere(owed);
            return true;
        }

        public bool Sell(int x, int z) => Sell(x, z, out _);

        void SetRoom(int x, int z, RoomType type)
        {
            var cell = new Vector2Int(x, z);
            var previous = _rooms[x, z];
            if (previous == type) return;

            if (RoomCatalog.CapacityOf(previous) > 0)
            {
                _storageTiles.Remove(cell);
                _capacity -= RoomCatalog.CapacityOf(previous);
            }

            if (previous == RoomType.Lair) ReleaseLair(cell);

            _rooms[x, z] = type;

            if (RoomCatalog.CapacityOf(type) > 0)
            {
                _storageTiles.Add(cell);
                _capacity += RoomCatalog.CapacityOf(type);
            }

            _tiles[(int)previous].Remove(cell);
            if (type != RoomType.None) _tiles[(int)type].Add(cell);

            TileGoldChanged?.Invoke(x, z);
            RoomChanged?.Invoke(x, z);
            RaiseStorageChanged();
        }

        // ---------------------------------------------------------------- gold

        /// <summary>Drops gold on one specific storage tile. Returns how much actually fit.</summary>
        public int Deposit(Vector2Int cell, int amount)
        {
            if (amount <= 0 || !_grid.InBounds(cell.x, cell.y)) return 0;

            int capacity = RoomCatalog.CapacityOf(_rooms[cell.x, cell.y]);
            int free = capacity - _stored[cell.x, cell.y];
            if (free <= 0) return 0;

            int put = Mathf.Min(free, amount);
            _stored[cell.x, cell.y] += put;
            _gold += put;

            TileGoldChanged?.Invoke(cell.x, cell.y);
            RaiseStorageChanged();
            return put;
        }

        /// <summary>
        /// Spreads gold over any storage with room, nearest-to-the-heart first. Used for
        /// refunds and for the seed capital — imps always use <see cref="Deposit"/> instead,
        /// because they have to walk there.
        /// </summary>
        public int DepositAnywhere(int amount)
        {
            int left = amount;

            for (int i = 0; i < _storageTiles.Count && left > 0; i++)
                left -= Deposit(_storageTiles[i], left);

            return amount - left;
        }

        /// <summary>Takes gold out of storage. All or nothing — returns false if short.</summary>
        public bool TryWithdraw(int amount)
        {
            if (amount <= 0) return true;
            if (_gold < amount) return false;

            // Treasuries drain before the heart: the heart is the reserve of last resort, so a
            // player who built a vault does not find their starting capital gone first.
            int left = amount;
            left = DrainTiles(left, heart: false);
            left = DrainTiles(left, heart: true);

            _gold -= amount - left;
            RaiseStorageChanged();
            return left == 0;
        }

        int DrainTiles(int amount, bool heart)
        {
            for (int i = 0; i < _storageTiles.Count && amount > 0; i++)
            {
                var cell = _storageTiles[i];
                bool isHeart = _rooms[cell.x, cell.y] == RoomType.DungeonHeart;
                if (isHeart != heart) continue;

                int taken = Mathf.Min(_stored[cell.x, cell.y], amount);
                if (taken == 0) continue;

                _stored[cell.x, cell.y] -= taken;
                amount -= taken;
                TileGoldChanged?.Invoke(cell.x, cell.y);
            }

            return amount;
        }

        /// <summary>
        /// Nearest storage tile with space left, by manhattan distance. The caller still has to
        /// prove it can path there — this only narrows the search.
        /// </summary>
        public bool TryFindDepositCell(Vector2Int from, out Vector2Int cell)
        {
            cell = default;
            int best = int.MaxValue;

            for (int i = 0; i < _storageTiles.Count; i++)
            {
                var candidate = _storageTiles[i];
                if (_stored[candidate.x, candidate.y] >= RoomCatalog.CapacityOf(_rooms[candidate.x, candidate.y]))
                    continue;

                int distance = Mathf.Abs(candidate.x - from.x) + Mathf.Abs(candidate.y - from.y);
                if (distance >= best) continue;

                best = distance;
                cell = candidate;
            }

            return best != int.MaxValue;
        }

        /// <summary>Every storage tile with free space, nearest first. Used when the closest is unreachable.</summary>
        public void CollectDepositCells(Vector2Int from, List<Vector2Int> result)
        {
            result.Clear();

            for (int i = 0; i < _storageTiles.Count; i++)
            {
                var candidate = _storageTiles[i];
                if (_stored[candidate.x, candidate.y] < RoomCatalog.CapacityOf(_rooms[candidate.x, candidate.y]))
                    result.Add(candidate);
            }

            result.Sort((a, b) =>
                (Mathf.Abs(a.x - from.x) + Mathf.Abs(a.y - from.y))
                .CompareTo(Mathf.Abs(b.x - from.x) + Mathf.Abs(b.y - from.y)));
        }

        void RaiseStorageChanged() => StorageChanged?.Invoke(_gold, _capacity);

        // ---------------------------------------------------------------- lairs

        /// <summary>Tells the dungeon a creature exists, and where it stands when it has no lair.</summary>
        public void RegisterWorker(object worker, Vector2Int fallbackHome)
        {
            _workerFallback[worker] = fallbackHome;
        }

        public void UnregisterWorker(object worker)
        {
            if (_workerLair.TryGetValue(worker, out var cell))
            {
                _lairOwner.Remove(cell);
                _workerLair.Remove(worker);
            }

            _workerFallback.Remove(worker);
        }

        /// <summary>
        /// Where this creature rests. Claims a free lair tile on the way if it has none, so
        /// building a lair is enough to move somebody in — there is no assignment step. One it
        /// likes if there is one, otherwise whatever there is.
        /// </summary>
        public Vector2Int HomeFor(object worker, Func<Vector2Int, bool> suits = null)
        {
            if (_workerLair.TryGetValue(worker, out var lair))
            {
                if (GetRoom(lair) == RoomType.Lair) return lair;
                ReleaseLair(lair);
            }

            if (suits != null && TryClaimLair(worker, suits) || TryClaimLair(worker, null)) return _workerLair[worker];

            return _workerFallback.TryGetValue(worker, out var fallback) ? fallback : _grid.BaseCell;
        }

        bool TryClaimLair(object worker, Func<Vector2Int, bool> suits)
        {
            foreach (var cell in TilesOf(RoomType.Lair))
            {
                if (_lairOwner.ContainsKey(cell) || suits != null && !suits(cell)) continue;

                _lairOwner[cell] = worker;
                _workerLair[worker] = cell;
                return true;
            }

            return false;
        }

        /// <summary>Swaps a bad lair for a free one that suits. False when there is none.</summary>
        public bool TryMoveHome(object worker, Func<Vector2Int, bool> suits)
        {
            if (!_workerLair.TryGetValue(worker, out var old) || !TryClaimLair(worker, suits)) return false;

            _lairOwner.Remove(old);
            return true;
        }

        /// <summary>True once this creature owns a lair tile to sleep in.</summary>
        public bool HasLair(object worker) =>
            _workerLair.TryGetValue(worker, out var cell) && GetRoom(cell) == RoomType.Lair;

        /// <summary>Whoever sleeps on this tile, or null.</summary>
        public object LairOwner(Vector2Int cell) => _lairOwner.TryGetValue(cell, out var owner) ? owner : null;

        public int LairCount => CountOf(RoomType.Lair);

        /// <summary>
        /// Lair tiles nobody sleeps on. Only portal creatures take these — imps do not sleep,
        /// so every lair the player builds is one the portal can fill.
        /// </summary>
        public int FreeLairCount
        {
            get
            {
                int free = 0;
                foreach (var cell in TilesOf(RoomType.Lair))
                    if (!_lairOwner.ContainsKey(cell)) free++;

                return free;
            }
        }

        void ReleaseLair(Vector2Int cell)
        {
            if (!_lairOwner.TryGetValue(cell, out var owner)) return;

            _lairOwner.Remove(cell);
            _workerLair.Remove(owner);
        }
    }
}
