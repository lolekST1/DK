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

        readonly List<HeroAI> _heroes = new List<HeroAI>();

        float _raidTimer;
        int _spawnCounter;
        bool _gateOpened;

        public IReadOnlyList<HeroAI> Heroes => _heroes;

        public int HeroCount => _heroes.Count;

        public HeroChronicle Chronicle { get; private set; }

        /// <summary>The next raid, once it is close enough for word to have come. Otherwise null.</summary>
        public WavePlan NextWave { get; private set; }

        /// <summary>Heroes killed inside the dungeon.</summary>
        public int Repelled { get; private set; }

        /// <summary>Heroes that got back out through the gate.</summary>
        public int Escaped { get; private set; }

        /// <summary>Gold carried out of the dungeon for good.</summary>
        public int GoldStolen { get; private set; }

        /// <summary>Gold dropped by heroes killed on the way out, and left for the imps.</summary>
        public int GoldRecovered { get; private set; }

        /// <summary>Raids sent so far, the Lord's included.</summary>
        public int WavesSent { get; private set; }

        /// <summary>True once the last wave has been sent.</summary>
        public bool LordSent { get; private set; }

        /// <summary>True once the High Marshal has been killed in the dungeon.</summary>
        public bool LordDefeated { get; private set; }

        /// <summary>How many ordinary raids are still to come before the Lord.</summary>
        public int WavesUntilLord => Mathf.Max(0, WavesBeforeLord - WavesSent);

        /// <summary>True once a dug route joins the gate to the heart.</summary>
        public bool GateReachable { get; private set; }

        public float SecondsToRaid => _gateOpened ? Mathf.Max(0f, _raidTimer) : -1f;

        public event Action<HeroAI> RaidArrived;

        /// <summary>Raised once for the whole company, when all of it is through the gate.</summary>
        public event Action<WavePlan> WaveArrived;

        /// <summary>Raised when a hero leaves the roster. Carries how it went and the loot.</summary>
        public event Action<HeroAI, bool, int> HeroGone;

        public void Configure(GridManager grid, RoomManager rooms, ResourceManager economy,
                              LooseGold loose, Battlefield battlefield, DungeonHeart heart,
                              Defences defences = null, int seed = 0)
        {
            _defences = defences;
            Chronicle = new HeroChronicle(seed);
            _planner = new WavePlanner(seed, Chronicle);

            _grid = grid;
            _rooms = rooms;
            _economy = economy;
            _loose = loose;
            _battlefield = battlefield;
            _heart = heart;

            _root = new GameObject("Heroes").transform;
            _root.SetParent(transform, false);

            _raidTimer = FirstRaidDelay;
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
                _raidTimer = _gateOpened ? _raidTimer : FirstRaidDelay;
                return;
            }

            if (!_gateOpened)
            {
                _gateOpened = true;
                _raidTimer = FirstRaidDelay;
            }

            if (_heroes.Count >= MaxHeroes) return;

            _raidTimer -= dt;
            if (NextWave == null && _raidTimer <= ScoutSeconds) NextWave = PlanWave();
            if (_raidTimer > 0f) return;

            _raidTimer = RaidInterval;
            Raid();
        }

        bool IsGateReachable() =>
            _rooms != null && _rooms.HasHeroGate && _grid.IsConnectedToBase(_rooms.HeroGateCell);

        /// <summary>Sends one raid through the gate. Public so tests do not have to wait.</summary>
        public void Raid()
        {
            var wave = NextWave ?? PlanWave();
            NextWave = null;

            float pace = float.MaxValue;
            foreach (var member in wave.Members) pace = Mathf.Min(pace, HeroCatalog.Get(member.Kind).MoveSpeed);

            for (int i = 0; i < wave.Members.Count && _heroes.Count < MaxHeroes; i++)
            {
                var hero = BuildHero(_spawnCounter++, wave.Members[i], i, pace);
                _heroes.Add(hero);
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

        HeroAI BuildHero(int index, HeroRecord who, int place, float pace)
        {
            var root = new GameObject($"Hero_{index}");
            root.transform.SetParent(_root, false);

            var hero = root.AddComponent<HeroAI>();
            hero.Configure(_grid, _rooms, _economy, _loose, _battlefield, _heart, who.Kind, _rooms.HeroGateCell,
                           who.Kind == HeroKind.Lord ? Strength : Strength * (1f + GrowthPerWave * WavesSent));

            // Out of the gate one behind another, off different tiles of it.
            var gate = _rooms.TilesOf(RoomType.HeroGate);
            hero.Enlist(who, _defences, place == 0 ? _rooms.HeroGateCell : gate[place % gate.Count], pace, place * 0.4f);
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
                    foreach (var foe in hero.Wounds.Keys)
                        if (foe != null && foe.IsAlive && foe.Soul != null) foe.Soul.Met(hero.Record);
                }

                _heroes.RemoveAt(i);
                HeroGone?.Invoke(hero, killed, loot);

                Destroy(hero.gameObject);
            }
        }
    }
}
