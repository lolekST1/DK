using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    public enum ImpState
    {
        Idle,
        MoveToTarget,
        Digging,
        HaulGold,
        FetchGold,
        ReturnToBase,
        Held,

        /// <summary>The player is in there, see <see cref="Possession"/>.</summary>
        Possessed,

        /// <summary>Swinging its pick at whoever is breaking the heart.</summary>
        Defending,
    }

    /// <summary>
    /// A worker creature: picks the nearest reachable queued tile, walks to a tile adjacent
    /// to it, digs for a fixed time, and goes straight back for more rock.
    ///
    /// Mined gold drops where the seam was rather than being carried off, so digging never
    /// stops to run an errand. Collecting those piles is what an imp does when it has no rock
    /// left to break — with a crew, whoever runs out of digging first becomes the porter.
    ///
    /// Several imps share one grid, so each claims its target and never poaches another's.
    /// Gold still has to be walked into a vault to count, which is what makes building a
    /// treasury urgent.
    /// </summary>
    public class ImpAI : MonoBehaviour, IPossessable
    {
        public float MoveSpeed = 3.0f;
        public float TurnSpeed = 12f;
        public float DigDuration = 1.2f;

        /// <summary>
        /// How long an imp will hold gold it cannot bank before dumping it and going back to
        /// work. Without this a full vault quietly freezes the whole crew, which reads as a
        /// bug; losing the gold instead is a cost the player can see and fix.
        /// </summary>
        public float HaulPatience = 8f;

        /// <summary>
        /// The same patience when every vault tile is genuinely full. Waiting is only worth it
        /// while there is space somewhere we cannot currently reach — when there is none at
        /// all, nothing changes by standing still, and a crew parked holding gold is exactly
        /// what "the imps stopped digging" looks like from the outside.
        /// </summary>
        public float FullVaultPatience = 1.5f;

        public ImpState State { get => _data.State; private set => _data.State = value; }

        /// <summary>Gold mined and not yet banked.</summary>
        public int CarriedGold { get => _data.CarriedGold; private set => _data.CarriedGold = value; }

        public bool HasDigTarget { get => _data.HasDigTarget; private set => _data.HasDigTarget = value; }
        public Vector2Int DigTarget => _data.DigTarget;

        /// <summary>
        /// Where this imp stands when it has nothing to do. Imps do not sleep and do not take
        /// lairs: every lair an imp claimed was one the portal could not send a creature to,
        /// and with a crew of six that quietly swallowed the first six a player built. Nothing
        /// on screen said so — the portal just reported no free lair.
        /// </summary>
        public Vector2Int HomeCell => _data.Home;

        public int Id => _data.Id;

        /// <summary>What it drops everything for. Null leaves it to its digging.</summary>
        public DungeonHeart Heart;

        ImpData _data = new ImpData();
        GridManager _grid;
        ResourceManager _resources;
        RoomManager _rooms;
        LooseGold _loose;

        readonly List<Vector2Int> _depositScratch = new List<Vector2Int>();
        readonly List<Vector2Int> _looseScratch = new List<Vector2Int>();

        static readonly Vector2Int[] Neighbours =
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1),
        };

        public void Configure(GridManager grid, ResourceManager resources, RoomManager rooms,
                              LooseGold loose, Vector2Int fallbackHome, ImpData saved = null)
        {
            _grid = grid;
            _resources = resources;
            _rooms = rooms;
            _loose = loose;

            if (saved != null)
            {
                _data = saved;
                _data.Place(transform);
                // Whoever was inside it was the player before the save, not after it.
                Release();
                return;
            }

            _data.Id = grid.NewId();
            _data.Home = grid.IsWalkable(fallbackHome) ? fallbackHome : grid.BaseCell;

            transform.position = grid.CellToWorld(_data.Home);
        }

        /// <summary>What it is in the state of the game, with where it stands brought up to date.</summary>
        public ImpData Store()
        {
            _data.Store(transform);
            return _data;
        }

        void OnDestroy()
        {
            ReleaseTarget();
            ReleaseFetchTarget();
        }

        public Vector2Int CurrentCell => _grid.WorldToCell(transform.position);

        void Update()
        {
            if (_grid == null || IsHeld) return;

            float dt = Time.deltaTime;
            _data.Hustle = Mathf.Max(0f, _data.Hustle - dt);
            _data.RepathCooldown -= dt;

            if (State != ImpState.Defending && !IsPossessed && Heart != null && Heart.Besieger != null &&
                _grid.Joined(CurrentCell, Heart.Cell))
            {
                LeaveWork();
                _data.DigTimer = 0f;
                _data.RepathCooldown = 0f;
                State = ImpState.Defending;
            }

            switch (State)
            {
                case ImpState.Idle:
                    TickIdle();
                    break;
                case ImpState.MoveToTarget:
                    TickMoveToTarget(dt);
                    break;
                case ImpState.Digging:
                    TickDigging(dt);
                    break;
                case ImpState.HaulGold:
                    TickHaulGold(dt);
                    break;
                case ImpState.FetchGold:
                    TickFetchGold(dt);
                    break;
                case ImpState.ReturnToBase:
                    TickReturnToBase(dt);
                    break;
                case ImpState.Possessed:
                    _swingTimer -= dt;
                    break;
                case ImpState.Defending:
                    TickDefending(dt);
                    break;
            }
        }

        // ---------------------------------------------------------------- states

        void TickIdle()
        {
            if (_data.RepathCooldown > 0f) return;
            _data.RepathCooldown = 0.2f;

            // Read home first: this lookup is what moves an imp into a lair the player just
            // built, and going idle between tiles is the only moment it is cheap to do.
            var home = HomeCell;

            if (CarriedGold > 0)
            {
                _data.HasHaulTarget = false;
                _data.RepathCooldown = 0f;
                State = ImpState.HaulGold;
                return;
            }

            if (TrySelectDigTarget())
            {
                State = ImpState.MoveToTarget;
                return;
            }

            // Only once this imp has no rock left to break: the dig queue is the player's
            // order, and gold on the floor keeps. An imp that finds nothing to dig while the
            // others are still busy becomes the one who does the fetching.
            if (TrySelectLooseGold())
            {
                State = ImpState.FetchGold;
                return;
            }

            // Nothing left to claim: idle at home, walking back if we wandered off.
            if (CurrentCell != home && SetPath(home)) State = ImpState.ReturnToBase;
        }

        void TickMoveToTarget(float dt)
        {
            // The player can cancel a mark, or the tile can vanish, while we are en route.
            if (!_grid.IsMarkedForDigging(_data.DigTarget.x, _data.DigTarget.y))
            {
                ReleaseTarget();
                State = ImpState.Idle;
                return;
            }

            if (FollowPath(dt)) return;

            var reach = _data.DigTarget - CurrentCell;
            if (Mathf.Abs(reach.x) + Mathf.Abs(reach.y) != 1)
            {
                ReleaseTarget();
                State = ImpState.Idle;
                return;
            }

            State = ImpState.Digging;
            _data.DigTimer = 0f;
        }

        void TickDigging(float dt)
        {
            if (!_grid.IsDiggable(_data.DigTarget.x, _data.DigTarget.y) ||
                !_grid.IsMarkedForDigging(_data.DigTarget.x, _data.DigTarget.y))
            {
                ReleaseTarget();
                State = ImpState.Idle;
                return;
            }

            FaceTowards(_grid.CellToWorld(_data.DigTarget), dt);

            bool gems = _grid.GetTileState(_data.DigTarget.x, _data.DigTarget.y) == TileState.GemSeam;
            _data.DigTimer += dt * Pace;
            if (_data.DigTimer < (gems ? DigDuration * GridManager.GemHardness : DigDuration)) return;

            int gold = _grid.DigOut(_data.DigTarget.x, _data.DigTarget.y);

            if (gems)
            {
                // The seam still stands, so what comes off it lands at the imp's feet. It keeps
                // at it until the heap is in the way.
                _data.DigTimer = 0f;
                if (_loose != null) _loose.Drop(CurrentCell, gold);
                if (!HeapedUp(CurrentCell)) return;

                ReleaseTarget();
                State = ImpState.Idle;
                return;
            }

            // Gold falls where the seam was and stays there. Carrying it in immediately would
            // cost the imp the rest of its dig, and clearing rock is what the player asked for
            // — somebody collects the piles once there is nothing left to dig.
            if (gold > 0)
            {
                if (_loose != null) _loose.Drop(_data.DigTarget, gold);
                else CarriedGold += gold;
            }

            ReleaseTarget();
            _data.RepathCooldown = 0f;

            if (CarriedGold > 0)
            {
                _data.HasHaulTarget = false;
                _data.HaulWaitTimer = 0f;
                State = ImpState.HaulGold;
                return;
            }

            State = ImpState.Idle;
        }

        void TickHaulGold(float dt)
        {
            if (CarriedGold <= 0)
            {
                _data.HasHaulTarget = false;
                State = ImpState.Idle;
                return;
            }

            if (_data.HasHaulTarget)
            {
                if (FollowPath(dt)) return;

                // Arrived. Whatever does not fit stays on our back — another imp may have
                // topped the tile up while we were walking.
                int banked = _resources != null && CurrentCell == _data.HaulTarget ? _resources.Bank(_data.HaulTarget, CarriedGold) : 0;
                CarriedGold -= banked;

                _data.HasHaulTarget = false;
                _data.RepathCooldown = banked > 0 ? 0f : 0.5f;
                if (banked > 0) _data.HaulWaitTimer = 0f;

                if (CarriedGold <= 0) State = ImpState.Idle;
                return;
            }

            // Nowhere to bank. Give it a while, then dump the load and get back to work —
            // an imp frozen forever holding gold reads as a broken imp, not as a full vault.
            float patience = _rooms != null && _rooms.FreeCapacity == 0 ? FullVaultPatience : HaulPatience;

            _data.HaulWaitTimer += dt;
            if (_data.HaulWaitTimer >= patience)
            {
                // Dropped, not destroyed: the gold stays on the floor and somebody comes back
                // for it once there is room. The tally still counts it, because a pile the
                // player never notices is the same problem as gold that vanished.
                if (_loose != null) _loose.Drop(CurrentCell, CarriedGold);
                if (_resources != null) _resources.ReportSpill(CarriedGold);
                CarriedGold = 0;

                _data.HaulWaitTimer = 0f;
                _data.RepathCooldown = 0f;
                State = ImpState.Idle;
                return;
            }

            // Drift home while waiting: standing in the corridor the other imps are using
            // would look like a bug even though it is only a full vault.
            if (FollowPath(dt)) return;

            if (_data.RepathCooldown > 0f) return;
            _data.RepathCooldown = 0.5f;

            if (TrySelectHaulTarget())
            {
                _data.HasHaulTarget = true;
                _data.HaulWaitTimer = 0f;
                return;
            }

            SetPath(HomeCell);
        }

        void TickFetchGold(float dt)
        {
            // Another imp may have got there first, and the player may have dug the floor out
            // from under a pile that no longer matters.
            if (_loose == null || _loose.AmountAt(_data.FetchTarget) <= 0)
            {
                ReleaseFetchTarget();
                State = ImpState.Idle;
                return;
            }

            if (FollowPath(dt)) return;

            int picked = CurrentCell == _data.FetchTarget ? _loose.Take(_data.FetchTarget) : 0;
            ReleaseFetchTarget();

            if (picked <= 0)
            {
                State = ImpState.Idle;
                return;
            }

            CarriedGold += picked;

            _data.HasHaulTarget = false;
            _data.HaulWaitTimer = 0f;
            _data.RepathCooldown = 0f;
            State = ImpState.HaulGold;
        }

        void TickReturnToBase(float dt)
        {
            // New work always wins over standing around at base.
            if (_grid.QueuedCount > 0 && TrySelectDigTarget())
            {
                State = ImpState.MoveToTarget;
                return;
            }

            if (FollowPath(dt)) return;

            State = ImpState.Idle;
        }

        /// <summary>
        /// The blows carry no name, so whoever takes them goes on with the heart. A crew cannot be
        /// killed, and that is why it hits so softly: it buys time against a commander and sees off a
        /// knight or two, but it is no garrison.
        /// </summary>
        void TickDefending(float dt)
        {
            var foe = Heart != null ? Heart.Besieger : null;
            if (foe == null)
            {
                LeaveWork();
                _data.DigTimer = 0f;
                _data.RepathCooldown = 0f;
                State = ImpState.Idle;
                return;
            }

            var away = foe.CurrentCell - CurrentCell;
            if (Mathf.Abs(away.x) + Mathf.Abs(away.y) <= 1)
            {
                FaceTowards(foe.transform.position, dt);
                _data.DigTimer += dt * Pace;
                if (_data.DigTimer < BlowSeconds) return;

                _data.DigTimer = 0f;
                Swings++;
                foe.TakeDamage(Blow, null);
                return;
            }

            if (FollowPath(dt) || _data.RepathCooldown > 0f) return;

            _data.RepathCooldown = 0.3f;
            SetPath(foe.CurrentCell);
        }

        /// <summary>What one imp's pick does to a hero, and how often.</summary>
        public const int Blow = 2;
        const float BlowSeconds = 1f;

        // ---------------------------------------------------------------- helpers

        /// <summary>
        /// Picks the queued tile with the shortest walk to it. One flood from where the imp is
        /// standing prices every tile on the map, so a hundred marks cost the same as one —
        /// the old search ran A* per mark and side, and a big unreachable selection meant
        /// hundreds of full-map failures per imp, several times a second.
        /// </summary>
        bool TrySelectDigTarget()
        {
            if (_grid.QueuedCount == 0) return false;

            Pathfinder.Flood(_grid, CurrentCell);

            var bestTarget = default(Vector2Int);
            var bestStand = default(Vector2Int);
            int best = int.MaxValue;

            foreach (var target in _grid.QueuedTiles)
            {
                if (!_grid.IsDiggable(target.x, target.y)) continue;
                if (_grid.IsClaimedByOther(target, Id)) continue;
                bool gems = _grid.GetTileState(target.x, target.y) == TileState.GemSeam;

                for (int i = 0; i < Neighbours.Length; i++)
                {
                    var stand = target + Neighbours[i];
                    int distance = Pathfinder.FloodDistance(stand);
                    if (distance < 0 || distance >= best) continue;
                    if (gems && HeapedUp(stand)) continue;

                    best = distance;
                    bestTarget = target;
                    bestStand = stand;
                }
            }

            if (best == int.MaxValue || !_grid.TryClaimTile(bestTarget, Id)) return false;

            CommitFloodPath(bestStand);
            _data.DigTarget = bestTarget;
            HasDigTarget = true;
            return true;
        }

        /// <summary>Without a limit a full vault turns the floor by the gems into a bigger one.</summary>
        bool HeapedUp(Vector2Int cell) => _loose != null && _loose.AmountAt(cell) >= GemHeap;

        const int GemHeap = 160;

        /// <summary>
        /// Nearest reachable pile of spilled gold, claimed so the crew spreads out over
        /// several piles instead of all chasing the same one. Only worth doing when there is
        /// somewhere to put it — otherwise the imp would pick the pile up and drop it again.
        /// </summary>
        bool TrySelectLooseGold()
        {
            if (_loose == null || _loose.Total <= 0) return false;
            if (_rooms == null || _rooms.FreeCapacity <= 0) return false;

            _loose.CollectPiles(CurrentCell, Id, _looseScratch);
            if (!TryNearest(_looseScratch, out var cell) || !_loose.TryClaim(cell, Id)) return false;

            CommitFloodPath(cell);
            _data.FetchTarget = cell;
            _data.HasFetchTarget = true;
            return true;
        }

        void ReleaseFetchTarget()
        {
            if (!_data.HasFetchTarget) return;

            _data.HasFetchTarget = false;
            if (_loose != null) _loose.Release(_data.FetchTarget, Id);
        }

        /// <summary>Nearest storage tile with space that we can actually walk to.</summary>
        bool TrySelectHaulTarget()
        {
            if (_rooms == null) return false;

            _rooms.CollectDepositCells(CurrentCell, _depositScratch);
            if (!TryNearest(_depositScratch, out var cell)) return false;

            CommitFloodPath(cell);
            _data.HaulTarget = cell;
            return true;
        }

        /// <summary>The cell with the shortest walk to it, or false when none can be reached.</summary>
        bool TryNearest(List<Vector2Int> cells, out Vector2Int nearest)
        {
            nearest = default;
            if (cells.Count == 0) return false;

            Pathfinder.Flood(_grid, CurrentCell);

            int best = int.MaxValue;
            for (int i = 0; i < cells.Count; i++)
            {
                int distance = Pathfinder.FloodDistance(cells[i]);
                if (distance < 0 || distance >= best) continue;

                best = distance;
                nearest = cells[i];
            }

            return best != int.MaxValue;
        }

        void CommitFloodPath(Vector2Int goal)
        {
            Pathfinder.FloodPath(goal, _data.Path);
            _data.PathIndex = 0;
        }

        void ReleaseTarget()
        {
            if (!HasDigTarget) return;

            HasDigTarget = false;
            if (_grid != null) _grid.ReleaseTile(_data.DigTarget, Id);
        }

        /// <summary>
        /// Routes to a goal from wherever we are standing right now.
        ///
        /// Every path has to start at the current cell, because <see cref="FollowPath"/> walks
        /// a straight line to the next waypoint and only the grid guarantees that line is
        /// clear. Re-running an old path from index zero used to send an imp diagonally
        /// through solid rock to catch up with a waypoint it had already passed.
        /// </summary>
        bool SetPath(Vector2Int goal)
        {
            _data.PathIndex = 0;
            return Pathfinder.TryFindPath(_grid, CurrentCell, goal, _data.Path);
        }

        /// <summary>Advances along the current path. Returns true while still moving.</summary>
        bool FollowPath(float dt)
        {
            while (_data.PathIndex < _data.Path.Count)
            {
                // The roof has come down since the route was laid.
                if (!_grid.IsWalkable(_data.Path[_data.PathIndex]))
                {
                    _data.Path.Clear();
                    _data.PathIndex = 0;
                    return false;
                }

                var waypoint = _grid.CellToWorld(_data.Path[_data.PathIndex]);
                var position = transform.position;
                var flatDelta = new Vector3(waypoint.x - position.x, 0f, waypoint.z - position.z);

                if (flatDelta.sqrMagnitude <= 0.0025f)
                {
                    _data.PathIndex++;
                    continue;
                }

                float step = MoveSpeed * Pace * dt;
                if (flatDelta.magnitude <= step)
                {
                    transform.position = new Vector3(waypoint.x, position.y, waypoint.z);
                    _data.PathIndex++;
                    continue;
                }

                transform.position = position + flatDelta.normalized * step;
                FaceTowards(waypoint, dt);
                return true;
            }

            return false;
        }

        void FaceTowards(Vector3 worldPoint, float dt)
        {
            var flat = new Vector3(worldPoint.x - transform.position.x, 0f, worldPoint.z - transform.position.z);
            if (flat.sqrMagnitude < 0.0001f) return;

            var wanted = Quaternion.LookRotation(flat, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, wanted, 1f - Mathf.Exp(-TurnSpeed * dt));
        }

        // ---------------------------------------------------------------- the player's hand

        /// <summary>Digging and walking pace while the sting of a slap lasts.</summary>
        float Pace => _data.Hustle > 0f ? CreatureAI.SlapSpeed : 1f;

        /// <summary>How far through the current tile it is, 0 to 1.</summary>
        public float DigProgress => State == ImpState.Digging || IsPossessed ? Mathf.Clamp01(_data.DigTimer / DigDuration) : 0f;

        /// <summary>At the one kind of rock that never gives way.</summary>
        public bool IsAtGems => HasDigTarget && _grid.GetTileState(_data.DigTarget.x, _data.DigTarget.y) == TileState.GemSeam;

        public bool IsHeld => State == ImpState.Held;

        public bool CanBeGrabbed => !IsHeld && !IsPossessed;

        /// <summary>Lifts it off the floor. Its claims go back, so the crew picks the work up.</summary>
        public void PickUp()
        {
            if (!CanBeGrabbed) return;

            LeaveWork();
            State = ImpState.Held;
        }

        void LeaveWork()
        {
            ReleaseTarget();
            ReleaseFetchTarget();
            _data.Path.Clear();
            _data.PathIndex = 0;
            _data.HasHaulTarget = false;
        }

        public void DropAt(Vector2Int cell)
        {
            if (!IsHeld) return;

            transform.position = _grid.CellToWorld(cell);
            State = ImpState.Idle;
            _data.RepathCooldown = 0.3f;
        }

        public void Slap()
        {
            if (!IsHeld) _data.Hustle = CreatureAI.SlapSeconds;
        }

        // ---------------------------------------------------------------- the player inside

        /// <summary>One swing of the pick.</summary>
        const float SwingSeconds = 0.42f;

        /// <summary>How far in front of it the pick gets, in tiles.</summary>
        const float PickReach = 0.8f;

        float _swingTimer;

        public bool IsPossessed => State == ImpState.Possessed;

        public int Swings { get; private set; }

        public void Possess()
        {
            LeaveWork();
            _data.DigTimer = 0f;
            _swingTimer = 0f;
            State = ImpState.Possessed;
        }

        public void Release()
        {
            if (!IsPossessed) return;

            HasDigTarget = false;
            _data.RepathCooldown = 0f;
            State = ImpState.Idle;
        }

        public void Steer(Vector2 move, float yaw, float dt)
        {
            if (IsPossessed) Possession.Walk(_grid, transform, move, yaw, MoveSpeed * Pace * dt);
        }

        /// <summary>
        /// Swings the pick at the rock it is facing, marked or not. With the player inside it
        /// is no fighter, so heroes are let be.
        /// </summary>
        public bool StrikeAhead(float force)
        {
            if (!IsPossessed || _swingTimer > 0f) return false;

            _swingTimer = SwingSeconds / Pace;
            Swings++;
            HasDigTarget = TryFaceRock(out var cell);
            if (!HasDigTarget) return false;

            if (cell != _data.DigTarget) _data.DigTimer = 0f;
            _data.DigTarget = cell;
            _data.DigTimer += SwingSeconds * force;

            bool gems = IsAtGems;
            if (_data.DigTimer < (gems ? DigDuration * GridManager.GemHardness : DigDuration)) return true;

            int gold = _grid.DigOut(cell.x, cell.y);
            if (gold > 0 && _loose != null) _loose.Drop(gems ? CurrentCell : cell, gold);
            _data.DigTimer = 0f;
            HasDigTarget = gems;
            return true;
        }

        /// <summary>The first thing in front of it that is not floor, if a pick is any use against it.</summary>
        bool TryFaceRock(out Vector2Int cell)
        {
            cell = CurrentCell;
            for (float ahead = 0.1f; ahead <= PickReach; ahead += 0.1f)
            {
                cell = _grid.WorldToCell(transform.position + transform.forward * ahead);
                if (_grid.IsWalkable(cell)) continue;

                return _grid.IsDiggable(cell.x, cell.y) &&
                       (_grid.GetTileState(cell.x, cell.y) != TileState.GemSeam || !HeapedUp(CurrentCell));
            }

            return false;
        }
    }
}
