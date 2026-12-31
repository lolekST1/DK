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

        /// <summary>See the fields of the same names in <see cref="MapPlan"/>.</summary>
        public HeroKind Boss = HeroKind.Lord;
        public bool Storms, Council, Endless;
        public int WarBehind, Purse;
        public float GuardStrength = 1f;

        /// <summary>Set while the heart is out in the open, which nobody up there means to miss.</summary>
        public Func<bool> HeartExposed;

        /// <summary>What has been done to the world they come from. Set before <see cref="Configure"/>.</summary>
        public Surroundings Around = new Surroundings();

        /// <summary>Where the beaten go while there is room. Set before <see cref="Configure"/>.</summary>
        public Prison Prison;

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

        /// <summary>Those who are here on a raid. Whoever keeps a post in a castle is at home there.</summary>
        public int HeroCount
        {
            get
            {
                int count = 0;
                foreach (var hero in _heroes) if (!hero.IsGuard) count++;
                return count;
            }
        }

        public Battlefield Battlefield => _battlefield;

        public HeroChronicle Chronicle { get; private set; }

        /// <summary>Whether anybody in the dungeon has come for the heart who would usually come for the gold.</summary>
        public bool IsStormed => _heroes.Exists(h => h.IsStorming);

        /// <summary>The next raid, once it is close enough for word to have come. Otherwise null.</summary>
        public WavePlan NextWave => _data.HasNextWave ? _data.NextWave : null;

        /// <summary>The one after it, when somebody has been up to look. Otherwise null.</summary>
        public WavePlan WaveAfter => _data.HasWaveAfter ? _data.WaveAfter : null;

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

        /// <summary>True once whoever leads the last raid has been killed in the dungeon.</summary>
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

            if (HeroCount >= MaxHeroes) return;

            _data.RaidTimer -= dt;
            if (NextWave == null && _data.RaidTimer <= ScoutSeconds) Scout();
            if (_data.RaidTimer > 0f) return;

            _data.RaidTimer = HeartExposed != null && HeartExposed() ? Mathf.Min(RaidInterval, SecondsBetweenHunts) : RaidInterval * Around.Pace(WavesSent + 1);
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
            var way = Tunnel.Route(_grid, _rooms.HeroGateCell, _grid.IsConnectedToBase, 0, 1);
            if (way == null) return;

            foreach (var cell in way)
            {
                int gold = _grid.DigOut(cell.x, cell.y);
                if (gold > 0) _loose.Drop(cell, gold);
            }

            DugThrough?.Invoke(way.Count > 0 ? way[way.Count - 1] : _rooms.HeroGateCell);
        }

        bool IsGateReachable() =>
            _rooms != null && _rooms.HasHeroGate && _grid.IsConnectedToBase(_rooms.HeroGateCell);

        /// <summary>Sends one raid through the gate. Public so tests do not have to wait.</summary>
        public void Raid()
        {
            var wave = NextWave ?? PlanWave(WavesSent);
            _data.HasNextWave = _data.HasWaveAfter;
            _data.NextWave = _data.WaveAfter;
            _data.HasWaveAfter = false;
            _data.WaveAfter = new WavePlan();

            bool storm = wave.Storm || HeartExposed != null && HeartExposed();
            float pace = float.MaxValue;
            foreach (var member in wave.Members) pace = Mathf.Min(pace, HeroCatalog.Get(member.Kind).MoveSpeed);

            for (int i = 0; i < wave.Members.Count && HeroCount < MaxHeroes; i++)
            {
                var hero = BuildHero(wave.Members[i], i, pace, wave.Twists);
                if (storm) hero.Storm();
                _heroes.Add(hero);
                _data.All.Add(hero.Store());
                RaidArrived?.Invoke(hero);
            }

            WavesSent++;
            if (wave.Lord) LordSent = true;
            WaveArrived?.Invoke(wave);
        }

        /// <summary>
        /// A place up there has been robbed. Raids already got ready feel it as well, or the
        /// player would have to wait two of them to see what it was good for.
        /// </summary>
        public void Plunder(Errand errand)
        {
            Around.Plunder(errand, WavesSent);
            if (errand == Errand.Watchtower && _data.GateOpened) _data.RaidTimer += RaidInterval * (Surroundings.LatePace - 1f);
            if (_data.HasNextWave) _data.NextWave = Around.Bend(NextWave.Copy(), errand, WavesSent, Chronicle);
            if (_data.HasWaveAfter) _data.WaveAfter = Around.Bend(WaveAfter.Copy(), errand, WavesSent + 1, Chronicle);
        }

        WavePlan PlanWave(int sent) => Around.Bend(Endless ? PlanEndless(sent) : PlanWar(sent), sent, Chronicle);

        /// <summary>
        /// The last wave is the Marshal. He is not a bigger knight — he walks past the vault and
        /// goes for the heart — while whoever came with him keeps the garrison busy.
        /// </summary>
        WavePlan PlanWar(int sent)
        {
            bool last = sent >= WavesBeforeLord;
            var plan = _planner.Plan(sent + WarBehind, last && !Storms && !LordSent, Boss);
            plan.Storm = last && Storms;

            // Every other raid of a council is somebody's own, also where there is no last one to wait for.
            if (Council && (!last || WavesBeforeLord == 0) && sent % 2 == 1 && sent / 2 < Others.Length)
                plan.Members.Insert(0, Chronicle.Recruit(Others[sent / 2]));

            return plan;
        }

        /// <summary>
        /// Without end: every fifth raid has a commander at its head, one after another, and past
        /// the companies there are the raids go on growing by a head for every two of them, until the dungeon
        /// holds no more. From there on only their strength grows.
        /// </summary>
        WavePlan PlanEndless(int sent)
        {
            int every = Council ? 3 : 5;
            var plan = _planner.Plan(sent, false, Boss, Mathf.Max(0, sent - WavePlanner.LongestWar + 1) / 2, MaxHeroes - 1);
            if (sent % every == every - 1)
                plan.Members.Insert(0, Chronicle.Recruit(Everybody[sent / every % Everybody.Length]));
            // Past the war as it is known up there, some of them no longer come for the gold.
            plan.Storm = sent >= WavePlanner.LongestWar && sent % 2 == 1;
            return plan;
        }

        static readonly HeroKind[] Everybody = { HeroKind.Paymaster, HeroKind.Huntress, HeroKind.Breaker, HeroKind.Lord };

        static readonly HeroKind[] Others = { HeroKind.Paymaster, HeroKind.Huntress, HeroKind.Breaker };

        /// <summary>What is left of a commander who has already been beaten once.</summary>
        const float BeatenBefore = 0.4f;

        float StrengthOf(HeroKind kind) =>
            Endless && HeroCatalog.Commands(kind) ? Strength * (BeatenBefore + GrowthPerWave * WavesSent) :
            !HeroCatalog.Commands(kind) ? Strength * (1f + GrowthPerWave * (WavesSent + WarBehind))
            : kind == Boss ? Strength : Strength * BeatenBefore;

        /// <summary>While the heart is on the move they come as fast as they can be got together.</summary>
        const float SecondsBetweenHunts = 25f;

        /// <summary>
        /// Everybody up there drops what they are doing, and nobody waits for the gate to be
        /// opened. For when the heart sets out, and for whatever makes as much noise.
        /// </summary>
        public void Alarm(float seconds)
        {
            if (!IsGateReachable()) DigThrough();
            if (!_data.GateOpened) _data.RaidTimer = seconds;
            _data.GateOpened = true;
            _data.RaidTimer = Mathf.Min(_data.RaidTimer, seconds);
            foreach (var hero in _heroes) hero.Storm();
        }

        /// <summary>Whether a raid is being got ready that somebody could be bought out of.</summary>
        public bool CanBeBetrayed =>
            GateReachable && _heroes.Count == 0 && WavesSent >= 2 && WavesSent < WavesBeforeLord &&
            (NextWave == null || NextWave.Members.Count > 1 && NextWave.Members.Exists(m => !HeroCatalog.Commands(m.Kind)));

        /// <summary>
        /// The toughest of the next raid stays at home, or, when he was lying, comes the better
        /// for it. Either way it is now known who is coming. Returns his name.
        /// </summary>
        public string Betray(bool honest)
        {
            if (NextWave == null) Scout();

            // No commander can be bought, unless the letter came before anybody knew there was nobody else.
            HeroRecord toughest = null;
            foreach (var member in NextWave.Members)
                if (toughest == null || HeroCatalog.Commands(toughest.Kind) || !HeroCatalog.Commands(member.Kind) && HeroCatalog.Get(member.Kind).Health > HeroCatalog.Get(toughest.Kind).Health) toughest = member;

            if (honest)
            {
                _data.NextWave = NextWave.Copy();
                NextWave.StayAtHome(toughest);
            }
            else toughest.Level = Mathf.Min(HeroChronicle.MaxLevel, toughest.Level + 1);
            return toughest.Name;
        }

        void Scout()
        {
            _data.NextWave = PlanWave(WavesSent);
            _data.HasNextWave = true;
        }

        /// <summary>
        /// Settles who comes in the next raid and, for two, in the one after it. Returns how many
        /// of them there are: nothing comes after a last raid that somebody leads.
        /// </summary>
        public int ScoutAhead(int raids)
        {
            if (raids <= 0 || LordSent && !Endless) return 0;
            if (NextWave == null) Scout();
            if (raids < 2 || NextWave.Lord) return 1;

            if (WaveAfter == null)
            {
                _data.WaveAfter = PlanWave(WavesSent + 1);
                _data.HasWaveAfter = true;
            }

            return 2;
        }

        /// <summary>Heroes who were in the dungeon before the keeper was. They do not run, but they are out of practice.</summary>
        public void Wake(Vector2Int cell, params HeroKind[] kinds)
        {
            foreach (var kind in kinds)
            {
                var who = Chronicle.Recruit(kind);
                who.Stubborn = true;
                var hero = Embody(null, kind, Strength * (1f + GrowthPerWave * (WavesSent + WarBehind)) * Mathf.Min(1f, 0.5f + 0.1f * WavesSent));
                hero.Enlist(who, cell, 1000f, 0f);
                _heroes.Add(hero);
                _data.All.Add(hero.Store());
                RaidArrived?.Invoke(hero);
            }
        }

        /// <summary>Gives somebody a post to keep, from the start or on the way there from another place.</summary>
        public void Garrison(HeroRecord who, Vector2Int post, Vector2Int? from = null)
        {
            var hero = Embody(null, who.Kind, Strength * GuardStrength);
            hero.Enlist(who, from ?? post, 1000f, 0f);
            hero.Guard(post);
            _heroes.Add(hero);
            _data.All.Add(hero.Store());
            RaidArrived?.Invoke(hero);
        }

        /// <summary>Somebody let out of a cell: hardly on their feet, and off to the gate.</summary>
        public void Release(HeroRecord who, Vector2Int cell)
        {
            var hero = Embody(null, who.Kind, StrengthOf(who.Kind));
            hero.Enlist(who, cell, 1000f, 0f);
            hero.Flee();
            _heroes.Add(hero);
            _data.All.Add(hero.Store());
            RaidArrived?.Invoke(hero);
        }

        /// <summary>One off a save, or somebody new when there is none.</summary>
        HeroAI Embody(HeroData saved, HeroKind kind = default, float strength = 1f)
        {
            var root = new GameObject("Hero");
            root.transform.SetParent(_root, false);

            var hero = root.AddComponent<HeroAI>();
            hero.Prison = Prison;
            hero.Configure(_grid, _rooms, _economy, _loose, _battlefield, _heart, kind, _rooms.HeroGateCell,
                           strength, _defences, saved);
            root.name = "Hero_" + hero.Id;
            return hero;
        }

        HeroAI BuildHero(HeroRecord who, int place, float pace, List<Twist> twists)
        {
            var hero = Embody(null, who.Kind, StrengthOf(who.Kind));

            // Out of the gate one behind another, off different tiles of it.
            var gate = _rooms.TilesOf(RoomType.HeroGate);
            hero.Enlist(who, place == 0 ? _rooms.HeroGateCell : gate[place % gate.Count], pace, place * 0.4f);
            // The Crown looks after its commanders whatever happens to a forge.
            if (!HeroCatalog.Commands(who.Kind))
                hero.Equip(twists.Contains(Twist.BluntBlades) ? Surroundings.BluntBlade : 1f, twists.Contains(Twist.LightSacks) ? Surroundings.LightSack : 1f);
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
                    if (Purse > 0) _loose.Drop(hero.CurrentCell, Purse);
                    if (LordSent && hero.Kind == Boss) LordDefeated = true;
                    if (Prison != null) Prison.TryTake(hero.Record);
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
