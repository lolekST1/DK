using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// The hero gate and the raids that come out of it. Mirrors <see cref="CreatureManager"/>:
    /// a sealed cavern the map places, a connectivity gate, a timer, and a roster.
    ///
    /// Raids only start once the dungeon has dug its way through to the gate, so expanding is
    /// what invites them in. That is the point — the map is not a safe box you empty at your
    /// own pace, and the gold you dug up is the thing being come for.
    /// </summary>
    public class HeroManager : MonoBehaviour
    {
        /// <summary>Seconds between raids once the gate is reachable.</summary>
        public float RaidInterval = 90f;

        /// <summary>Grace period after the gate is first opened, so it is never a surprise.</summary>
        public float FirstRaidDelay = 45f;

        /// <summary>See <see cref="MapPlan.DigInAfter"/>.</summary>
        public float DigInAfter;

        /// <summary>Until they come through the rock by themselves, or -1 when they are not digging.</summary>
        public float SecondsToDigIn => _data.GateOpened || DigInAfter <= 0f ? -1f : Mathf.Max(0f, DigInAfter - _data.Digging);

        /// <summary>How long before a raid it is known who is in it.</summary>
        public const float ScoutSeconds = 45f;

        /// <summary>How much tougher heroes get with every raid, as a fraction.</summary>
        public const float GrowthPerWave = 0.06f;

        public int MaxHeroes = 10;

        /// <summary>Multiplies every hero's health. Set by the difficulty.</summary>
        public float Strength = 1f;

        /// <summary>
        /// How many ordinary raids come before the High Marshal does. The waves in between
        /// are what the player is meant to learn on, and what pays for the creatures that meet
        /// him.
        /// </summary>
        public int WavesBeforeLord = 5;

        GridManager _grid;
        RoomManager _rooms;
        ResourceManager _economy;
        LooseGold _loose;
        Battlefield _battlefield;
        DungeonHeart _heart;
        Defences _defences;
        WavePlanner _planner;
        Transform _root;
        HeroesData _data = new HeroesData();

        readonly List<HeroAI> _heroes = new List<HeroAI>();

        public IReadOnlyList<HeroAI> Heroes => _heroes;

        public int HeroCount => _heroes.Count;

        public HeroChronicle Chronicle { get; private set; }

        /// <summary>The next raid, once it is close enough for word to have come. Otherwise null.</summary>
        public WavePlan NextWave => _data.HasNextWave ? _data.NextWave : null;

        /// <summary>Heroes killed inside the dungeon.</summary>
        public int Repelled { get => _data.Repelled; private set => _data.Repelled = value; }

        /// <summary>Heroes that got back out through the gate.</summary>
        public int Escaped { get => _data.Escaped; private set => _data.Escaped = value; }

        /// <summary>Gold carried out of the dungeon for good.</summary>
        public int GoldStolen { get => _data.GoldStolen; private set => _data.GoldStolen = value; }

        /// <summary>Gold dropped by heroes killed on the way out, and left for the imps.</summary>
        public int GoldRecovered { get => _data.GoldRecovered; private set => _data.GoldRecovered = value; }

        /// <summary>Raids sent so far, the Lord's included.</summary>
        public int WavesSent { get => _data.WavesSent; private set => _data.WavesSent = value; }

        /// <summary>True once the last wave has been sent.</summary>
        public bool LordSent { get => _data.LordSent; private set => _data.LordSent = value; }

        /// <summary>True once the High Marshal has been killed in the dungeon.</summary>
        public bool LordDefeated { get => _data.LordDefeated; private set => _data.LordDefeated = value; }

        /// <summary>How many ordinary raids are still to come before the Lord.</summary>
        public int WavesUntilLord => Mathf.Max(0, WavesBeforeLord - WavesSent);

        /// <summary>True once a dug route joins the gate to the heart.</summary>
        public bool GateReachable { get; private set; }

        public float SecondsToRaid => _data.GateOpened ? Mathf.Max(0f, _data.RaidTimer) : -1f;

        public event Action<HeroAI> RaidArrived;

        /// <summary>Raised once for the whole company, when all of it is through the gate.</summary>
        public event Action<WavePlan> WaveArrived;

        /// <summary>Raised when a hero leaves the roster. Carries how it went and the loot.</summary>
        public event Action<HeroAI, bool, int> HeroGone;

        public void Configure(GridManager grid, RoomManager rooms, ResourceManager economy,
                              LooseGold loose, Battlefield battlefield, DungeonHeart heart,
                              Defences defences = null, int seed = 0, HeroesData data = null)
        {
            _data = data ?? new HeroesData();
            _defences = defences;
            Chronicle = _data.Running ? new HeroChronicle(_data.Chronicle) : new HeroChronicle(seed, _data.Chronicle);
            _planner = new WavePlanner(seed, Chronicle);

            _grid = grid;
            _rooms = rooms;
            _economy = economy;
            _loose = loose;
            _battlefield = battlefield;
            _heart = heart;

            _root = new GameObject("Heroes").transform;
            _root.SetParent(transform, false);

            foreach (var saved in _data.All) _heroes.Add(Embody(saved));
            if (_data.Running) return;

            _data.Running = true;
            _data.RaidTimer = FirstRaidDelay;
        }

        /// <summary>The second half of a load: who was fighting whom, once everybody is back.</summary>
        public void Resume()
        {
            foreach (var hero in _heroes) hero.Resume();
        }

        void Update()
        {
            if (_grid == null) return;

            float dt = Time.deltaTime;

            PruneGone();
            TickRaids(dt);
        }

        void TickRaids(float dt)
        {
            GateReachable = IsGateReachable();

            if (!GateReachable)
            {
                // The clock does not run on a gate nobody has opened yet.
                _data.RaidTimer = _data.GateOpened ? _data.RaidTimer : FirstRaidDelay;

                // But they know the way once they have walked it, and bring shovels.
                float patience = _data.GateOpened ? SecondsToDigThrough : DigInAfter;
                _data.Digging = patience > 0f ? _data.Digging + dt : 0f;
                if (patience > 0f && _data.Digging >= patience) DigThrough();
                return;
            }

            _data.Digging = 0f;

            if (!_data.GateOpened)
            {
                _data.GateOpened = true;
                _data.RaidTimer = FirstRaidDelay;
            }

            if (_heroes.Count >= MaxHeroes) return;

            _data.RaidTimer -= dt;
            if (NextWave == null && _data.RaidTimer <= ScoutSeconds) Scout();
            if (_data.RaidTimer > 0f) return;

            _data.RaidTimer = RaidInterval;
            Raid();
        }

        /// <summary>What shutting the gate in buys: this long, and not the rest of the game.</summary>
        public const float SecondsToDigThrough = 45f;

        /// <summary>Raised when they have, with the tile furthest in.</summary>
        public event Action<Vector2Int> DugThrough;

        /// <summary>Opens the way from the gate that takes the least digging.</summary>
        void DigThrough()
        {
            _data.Digging = 0f;
            var gate = _rooms.HeroGateCell;
            var from = new Dictionary<Vector2Int, Vector2Int> { [gate] = gate };
            var cost = new Dictionary<Vector2Int, int> { [gate] = 0 };
            var queue = new LinkedList<Vector2Int>();
            queue.AddFirst(gate);

            while (queue.Count > 0)
            {
                var at = queue.First.Value;
                queue.RemoveFirst();
                if (_grid.IsConnectedToBase(at))
                {
                    for (var cell = at; cell != gate; cell = from[cell])
                    {
                        int gold = _grid.DigOut(cell.x, cell.y);
                        if (gold > 0) _loose.Drop(cell, gold);
                    }

                    DugThrough?.Invoke(at);
                    return;
                }

                foreach (var side in Sides)
                {
                    var next = at + side;
                    bool floor = _grid.IsWalkable(next);
                    if (!floor && (!_grid.IsDiggable(next.x, next.y) || _grid.GetTileState(next.x, next.y) == TileState.GemSeam)) continue;

                    int price = cost[at] + (floor ? 0 : 1);
                    if (cost.TryGetValue(next, out int known) && known <= price) continue;
                    cost[next] = price;
                    from[next] = at;
                    if (floor) queue.AddFirst(next);
                    else queue.AddLast(next);
                }
            }
        }

        static readonly Vector2Int[] Sides =
            { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        bool IsGateReachable() =>
            _rooms != null && _rooms.HasHeroGate && _grid.IsConnectedToBase(_rooms.HeroGateCell);

        /// <summary>Sends one raid through the gate. Public so tests do not have to wait.</summary>
        public void Raid()
        {
            var wave = NextWave ?? PlanWave();
            _data.HasNextWave = false;
            _data.NextWave = new WavePlan();

            float pace = float.MaxValue;
            foreach (var member in wave.Members) pace = Mathf.Min(pace, HeroCatalog.Get(member.Kind).MoveSpeed);

            for (int i = 0; i < wave.Members.Count && _heroes.Count < MaxHeroes; i++)
            {
                var hero = BuildHero(wave.Members[i], i, pace);
                _heroes.Add(hero);
                _data.All.Add(hero.Store());
                RaidArrived?.Invoke(hero);
            }

            WavesSent++;
            if (wave.Lord) LordSent = true;
            WaveArrived?.Invoke(wave);
        }

        /// <summary>
        /// The last wave is the Marshal. He is not a bigger knight — he walks past the vault and
        /// goes for the heart — while whoever came with him keeps the garrison busy.
        /// </summary>
        WavePlan PlanWave() => _planner.Plan(WavesSent, !LordSent && WavesSent >= WavesBeforeLord);

        /// <summary>Whether a raid is being got ready that somebody could be bought out of.</summary>
        public bool CanBeBetrayed =>
            GateReachable && _heroes.Count == 0 && WavesSent >= 2 && WavesSent < WavesBeforeLord &&
            (NextWave == null || NextWave.Members.Count > 1);

        /// <summary>
        /// The toughest of the next raid stays at home, or, when he was lying, comes the better
        /// for it. Either way it is now known who is coming. Returns his name.
        /// </summary>
        public string Betray(bool honest)
        {
            if (NextWave == null) Scout();

            HeroRecord toughest = null;
            foreach (var member in NextWave.Members)
                if (toughest == null || HeroCatalog.Get(member.Kind).Health > HeroCatalog.Get(toughest.Kind).Health) toughest = member;

            // A new plan, because whoever shows the old one goes by the object.
            if (honest) _data.NextWave = new WavePlan { Lord = NextWave.Lord, Members = NextWave.Members.FindAll(m => m != toughest) };
            else toughest.Level = Mathf.Min(HeroChronicle.MaxLevel, toughest.Level + 1);
            return toughest.Name;
        }

        void Scout()
        {
            _data.NextWave = PlanWave();
            _data.HasNextWave = true;
        }

        /// <summary>Heroes who were in the dungeon before the keeper was. They do not run, but they are out of practice.</summary>
        public void Wake(Vector2Int cell, params HeroKind[] kinds)
        {
            foreach (var kind in kinds)
            {
                var who = Chronicle.Recruit(kind);
                who.Stubborn = true;
                var hero = Embody(null, kind, Strength * (1f + GrowthPerWave * WavesSent) * Mathf.Min(1f, 0.5f + 0.1f * WavesSent));
                hero.Enlist(who, cell, 1000f, 0f);
                _heroes.Add(hero);
                _data.All.Add(hero.Store());
                RaidArrived?.Invoke(hero);
            }
        }

        /// <summary>One off a save, or somebody new when there is none.</summary>
        HeroAI Embody(HeroData saved, HeroKind kind = default, float strength = 1f)
        {
            var root = new GameObject("Hero");
            root.transform.SetParent(_root, false);

            var hero = root.AddComponent<HeroAI>();
            hero.Configure(_grid, _rooms, _economy, _loose, _battlefield, _heart, kind, _rooms.HeroGateCell,
                           strength, _defences, saved);
            root.name = "Hero_" + hero.Id;
            return hero;
        }

        HeroAI BuildHero(HeroRecord who, int place, float pace)
        {
            var hero = Embody(null, who.Kind, who.Kind == HeroKind.Lord ? Strength : Strength * (1f + GrowthPerWave * WavesSent));

            // Out of the gate one behind another, off different tiles of it.
            var gate = _rooms.TilesOf(RoomType.HeroGate);
            hero.Enlist(who, place == 0 ? _rooms.HeroGateCell : gate[place % gate.Count], pace, place * 0.4f);
            return hero;
        }

        void PruneGone()
        {
            for (int i = _heroes.Count - 1; i >= 0; i--)
            {
                var hero = _heroes[i];
                if (hero == null)
                {
                    _heroes.RemoveAt(i);
                    _data.All.RemoveAt(i);
                    continue;
                }

                // Health, not IsAlive: an escaped hero also reports as no longer alive, and
                // walking out of the door is the opposite of being killed.
                bool killed = hero.Health <= 0;
                if (!killed && !hero.HasEscaped) continue;

                int loot = hero.CarriedGold;

                if (killed)
                {
                    Repelled++;
                    GoldRecovered += hero.DropLoot();
                    if (hero.Kind == HeroKind.Lord) LordDefeated = true;
                }
                else
                {
                    Escaped++;
                    GoldStolen += loot;
                    Chronicle.OnEscaped(hero.Record, hero.Tormentor, loot);
                    foreach (var wound in hero.Wounds)
                        if (_rooms.Worker(wound.By) is CreatureAI foe && foe.IsAlive && foe.Soul != null) foe.Soul.Met(hero.Record);
                }

                _heroes.RemoveAt(i);
                _data.All.RemoveAt(i);
                HeroGone?.Invoke(hero, killed, loot);

                Destroy(hero.gameObject);
            }
        }
    }
}
