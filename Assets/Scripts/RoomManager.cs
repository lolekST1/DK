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
    /// is already <see cref="TileState.Dug"/>, and a roof never comes down on a room, so the two
    /// layers never have to reconcile.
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
        RoomData _data = new RoomData();

        // Worked out from the rooms, and never saved.
        readonly List<Vector2Int> _storageTiles = new List<Vector2Int>();

        // By room, in the order they were built.
        readonly List<Vector2Int>[] _tiles = NewTileLists();

        static List<Vector2Int>[] NewTileLists()
        {
            var lists = new List<Vector2Int>[Enum.GetValues(typeof(RoomType)).Length];
            for (int i = 0; i < lists.Length; i++) lists[i] = new List<Vector2Int>();
            return lists;
        }

        // Who goes by which number, where they stand when they have no lair, and which lair
        // is theirs: the way back from the owners written on the tiles.
        readonly Dictionary<int, object> _workers = new Dictionary<int, object>();
        readonly Dictionary<int, Vector2Int> _workerFallback = new Dictionary<int, Vector2Int>();
        readonly Dictionary<int, Vector2Int> _workerLair = new Dictionary<int, Vector2Int>();

        int _capacity;

        /// <summary>Gold sitting in storage right now.</summary>
        public int StoredGold => _data.Gold;

        /// <summary>Total gold every storage tile could hold.</summary>
        public int StorageCapacity => _capacity;

        public int FreeCapacity => Mathf.Max(0, _capacity - _data.Gold);

        public GridManager Grid => _grid;

        public Vector2Int HeartCell { get; private set; }

        /// <summary>Where creatures walk in. Only meaningful once <see cref="HasPortal"/>.</summary>
        public Vector2Int PortalCell { get => _data.PortalCell; private set => _data.PortalCell = value; }

        public bool HasPortal => CountOf(RoomType.Portal) > 0;

        /// <summary>How far a guard post or the heart lights up a land without torches.</summary>
        public const int LightReach = 8;

        public bool IsLit(Vector2Int cell)
        {
            for (int x = cell.x - LightReach; x <= cell.x + LightReach; x++)
            for (int z = cell.y - LightReach; z <= cell.y + LightReach; z++)
            {
                if (!_grid.InBounds(x, z) || Mathf.Abs(x - cell.x) + Mathf.Abs(z - cell.y) > LightReach) continue;
                var room = GetRoom(new Vector2Int(x, z));
                if (room == RoomType.GuardPost || room == RoomType.DungeonHeart) return true;
            }

            return false;
        }

        /// <summary>Where heroes come in. Only meaningful once <see cref="HasHeroGate"/>.</summary>
        public Vector2Int HeroGateCell { get => _data.HeroGateCell; private set => _data.HeroGateCell = value; }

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

        /// <summary>The heart goes in the middle of the map unless told otherwise.</summary>
        public void Configure(GridManager grid, RoomData data = null, Vector2Int? heart = null)
        {
            _grid = grid;
            HeartCell = heart ?? grid.BaseCell;
            _data = data ?? new RoomData();

            if (_data.Rooms.Length > 0)
            {
                Resume();
                return;
            }

            int count = grid.Width * grid.Depth;
            _data.Rooms = new RoomType[count];
            _data.Stored = new int[count];
            _data.LairOwner = new int[count];
            _data.Inherited = new bool[count];
            BuildHeart();
        }

        void Resume()
        {
            foreach (var cell in _data.Built)
            {
                int index = _grid.Index(cell);
                var type = _data.Rooms[index];
                _tiles[(int)type].Add(cell);
                if (_data.LairOwner[index] != 0) _workerLair[_data.LairOwner[index]] = cell;

                if (RoomCatalog.CapacityOf(type) == 0) continue;
                _storageTiles.Add(cell);
                _capacity += RoomCatalog.CapacityOf(type);
            }
        }

        /// <summary>A room nobody paid for: what the map comes with, and what somebody left behind.</summary>
        public void Inherit(Vector2Int centre, int radius, RoomType type)
        {
            for (int x = centre.x - radius; x <= centre.x + radius; x++)
            for (int z = centre.y - radius; z <= centre.y + radius; z++)
            {
                if (!_grid.IsWalkable(x, z) || GetRoom(x, z) != RoomType.None) continue;
                SetRoom(x, z, type);
                _data.Inherited[_grid.Index(x, z)] = true;
            }
        }

        void BuildHeart()
        {
            Inherit(HeartCell, HeartRadius, RoomType.DungeonHeart);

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
            Inherit(centre, radius, RoomType.Portal);
            if (!HasPortal) return;

            PortalCell = _grid.IsWalkable(centre.x, centre.y) ? centre : TilesOf(RoomType.Portal)[0];
        }

        /// <summary>
        /// Places the hero gate on already-carved floor, the same way the portal goes down.
        /// Sealed in rock to begin with, so raids are something the player digs their way into.
        /// </summary>
        public void BuildHeroGate(Vector2Int centre, int radius)
        {
            Inherit(centre, radius, RoomType.HeroGate);
            if (!HasHeroGate) return;

            HeroGateCell = _grid.IsWalkable(centre.x, centre.y) ? centre : TilesOf(RoomType.HeroGate)[0];
        }

        // ---------------------------------------------------------------- queries

        public RoomType GetRoom(int x, int z) =>
            _grid != null && _grid.InBounds(x, z) ? _data.Rooms[_grid.Index(x, z)] : RoomType.None;

        public RoomType GetRoom(Vector2Int cell) => GetRoom(cell.x, cell.y);

        public IReadOnlyList<Vector2Int> TilesOf(RoomType type) => _tiles[(int)type];

        public int CountOf(RoomType type) => _tiles[(int)type].Count;

        public int GetStoredGold(int x, int z) =>
            _grid != null && _grid.InBounds(x, z) ? _data.Stored[_grid.Index(x, z)] : 0;

        int StoredAt(Vector2Int cell) => _data.Stored[_grid.Index(cell)];

        /// <summary>Tiles that can hold gold, in the order they were built.</summary>
        public IReadOnlyList<Vector2Int> StorageTiles => _storageTiles;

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

            if (type == RoomType.Bridge ? !CanBridge(x, z) : !_grid.IsWalkable(x, z))
            {
                reason = type == RoomType.Bridge ? T("a bridge goes over water, starting from the bank", "most stawia się na wodzie, zaczynając od brzegu")
                                                 : T("needs dug-out floor", "tu trzeba najpierw wykopać podłogę");
                return false;
            }

            if (GetRoom(x, z) != RoomType.None)
            {
                reason = T($"already {RoomCatalog.NameOf(GetRoom(x, z))}", $"to miejsce jest już zajęte ({RoomCatalog.NameOf(GetRoom(x, z)).ToLowerInvariant()})");
                return false;
            }

            foreach (var veto in Vetoes)
            {
                reason = veto(new Vector2Int(x, z), type);
                if (reason != null) return false;
            }

            if (_data.Gold < entry.CostPerTile)
            {
                reason = T($"needs {entry.CostPerTile} gold", $"potrzeba {entry.CostPerTile} sztuk złota");
                return false;
            }

            reason = null;
            return true;
        }

        public bool CanBuild(int x, int z, RoomType type) => CanBuild(x, z, type, out _);

        bool CanBridge(int x, int z) => _grid.GetTileState(x, z) == TileState.Water &&
            Array.Exists(Tunnel.Sides, side => _grid.Joined(HeartCell, new Vector2Int(x, z) + side));

        /// <summary>
        /// Whether this tile holds a room the player is allowed to tear out. A bridge stays: it
        /// would drop whoever is on it, and the way it opened is meant to be a decision.
        /// </summary>
        public bool CanSell(int x, int z)
        {
            var type = GetRoom(x, z);
            return type != RoomType.None && type != RoomType.Bridge && RoomCatalog.Get(type).PlayerBuildable;
        }

        // ---------------------------------------------------------------- building

        /// <summary>Pays for and places one room tile. Returns false when it was not allowed.</summary>
        public bool Build(int x, int z, RoomType type)
        {
            if (!CanBuild(x, z, type, out _)) return false;
            if (!TryWithdraw(RoomCatalog.CostOf(type))) return false;

            if (type == RoomType.Bridge) _grid.Bridge(x, z);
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

            var type = GetRoom(x, z);

            int loose = GetStoredGold(x, z);
            _data.Stored[_grid.Index(x, z)] = 0;
            _data.Gold -= loose;

            int owed = loose + (_data.Inherited[_grid.Index(x, z)] ? 0 : RoomCatalog.RefundOf(type));
            SetRoom(x, z, RoomType.None);
            lost = owed - DepositAnywhere(owed);
            return true;
        }

        public bool Sell(int x, int z) => Sell(x, z, out _);

        void SetRoom(int x, int z, RoomType type)
        {
            var cell = new Vector2Int(x, z);
            var previous = GetRoom(x, z);
            if (previous == type) return;

            if (RoomCatalog.CapacityOf(previous) > 0)
            {
                _storageTiles.Remove(cell);
                _capacity -= RoomCatalog.CapacityOf(previous);
            }

            if (previous == RoomType.Lair) ReleaseLair(cell);

            _data.Rooms[_grid.Index(x, z)] = type;
            _data.Inherited[_grid.Index(x, z)] = false;
            _data.Built.Remove(cell);
            if (type != RoomType.None) _data.Built.Add(cell);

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

            int free = RoomCatalog.CapacityOf(GetRoom(cell)) - StoredAt(cell);
            if (free <= 0) return 0;

            int put = Mathf.Min(free, amount);
            _data.Stored[_grid.Index(cell)] += put;
            _data.Gold += put;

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
            if (_data.Gold < amount) return false;

            // Treasuries drain before the heart: the heart is the reserve of last resort, so a
            // player who built a vault does not find their starting capital gone first.
            int left = amount;
            left = DrainTiles(left, heart: false);
            left = DrainTiles(left, heart: true);

            _data.Gold -= amount - left;
            RaiseStorageChanged();
            return left == 0;
        }

        int DrainTiles(int amount, bool heart)
        {
            for (int i = 0; i < _storageTiles.Count && amount > 0; i++)
            {
                var cell = _storageTiles[i];
                bool isHeart = GetRoom(cell) == RoomType.DungeonHeart;
                if (isHeart != heart) continue;

                int taken = Mathf.Min(StoredAt(cell), amount);
                if (taken == 0) continue;

                _data.Stored[_grid.Index(cell)] -= taken;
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
                if (StoredAt(candidate) >= RoomCatalog.CapacityOf(GetRoom(candidate)))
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
                if (StoredAt(candidate) < RoomCatalog.CapacityOf(GetRoom(candidate)))
                    result.Add(candidate);
            }

            result.Sort((a, b) =>
                (Mathf.Abs(a.x - from.x) + Mathf.Abs(a.y - from.y))
                .CompareTo(Mathf.Abs(b.x - from.x) + Mathf.Abs(b.y - from.y)));
        }

        void RaiseStorageChanged() => StorageChanged?.Invoke(_data.Gold, _capacity);

        // ---------------------------------------------------------------- lairs

        /// <summary>Tells the dungeon a creature exists, and where it stands when it has no lair.</summary>
        public void RegisterWorker(int id, object worker, Vector2Int fallbackHome)
        {
            _workers[id] = worker;
            _workerFallback[id] = fallbackHome;
        }

        public void UnregisterWorker(int id)
        {
            if (_workerLair.TryGetValue(id, out var cell)) ReleaseLair(cell);

            _workers.Remove(id);
            _workerFallback.Remove(id);
        }

        /// <summary>Whoever goes by this number and still lives here, or null.</summary>
        public object Worker(int id) => _workers.TryGetValue(id, out var worker) ? worker : null;

        /// <summary>
        /// Where this creature rests. Claims a free lair tile on the way if it has none, so
        /// building a lair is enough to move somebody in — there is no assignment step. One it
        /// likes if there is one, otherwise whatever there is.
        /// </summary>
        public Vector2Int HomeFor(int worker, Func<Vector2Int, bool> suits = null)
        {
            if (_workerLair.TryGetValue(worker, out var lair))
            {
                if (GetRoom(lair) == RoomType.Lair) return lair;
                ReleaseLair(lair);
            }

            if (suits != null && TryClaimLair(worker, suits) || TryClaimLair(worker, null)) return _workerLair[worker];

            return _workerFallback.TryGetValue(worker, out var fallback) ? fallback : HeartCell;
        }

        bool TryClaimLair(int worker, Func<Vector2Int, bool> suits)
        {
            foreach (var cell in TilesOf(RoomType.Lair))
            {
                if (OwnerAt(cell) != 0 || suits != null && !suits(cell)) continue;

                _data.LairOwner[_grid.Index(cell)] = worker;
                _workerLair[worker] = cell;
                return true;
            }

            return false;
        }

        /// <summary>Swaps a bad lair for a free one that suits. False when there is none.</summary>
        public bool TryMoveHome(int worker, Func<Vector2Int, bool> suits)
        {
            if (!_workerLair.TryGetValue(worker, out var old) || !TryClaimLair(worker, suits)) return false;

            _data.LairOwner[_grid.Index(old)] = 0;
            return true;
        }

        /// <summary>True once this creature owns a lair tile to sleep in.</summary>
        public bool HasLair(int worker) =>
            _workerLair.TryGetValue(worker, out var cell) && GetRoom(cell) == RoomType.Lair;

        /// <summary>Whoever sleeps on this tile, or null.</summary>
        public object LairOwner(Vector2Int cell) => Worker(OwnerAt(cell));

        int OwnerAt(Vector2Int cell) => _grid.InBounds(cell.x, cell.y) ? _data.LairOwner[_grid.Index(cell)] : 0;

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
                    if (OwnerAt(cell) == 0) free++;

                return free;
            }
        }

        void ReleaseLair(Vector2Int cell)
        {
            if (OwnerAt(cell) == 0) return;

            _workerLair.Remove(OwnerAt(cell));
            _data.LairOwner[_grid.Index(cell)] = 0;
        }
    }
}
