using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    public enum OutingPhase
    {
        None,

        /// <summary>On the way to the gate, still in the dungeon and not all there yet.</summary>
        Leaving,
        Away,

        /// <summary>Half way, and waiting to be told whether to go on.</summary>
        Asking,

        /// <summary>Called back, with whatever they have.</summary>
        Returning,
    }

    [Serializable]
    public class OutingData
    {
        /// <summary>Whether the first places have been drawn.</summary>
        public bool Running;
        public Dice Dice = new Dice();

        /// <summary>The places on the map until the next raid, and those of them already visited.</summary>
        public List<Errand> Offers = new List<Errand>();
        public List<Errand> Spent = new List<Errand>();

        public OutingPhase Phase;
        public Errand Where;
        public List<int> Party = new List<int>();

        /// <summary>Until whatever comes next in this phase.</summary>
        public float Timer;

        /// <summary>The party against the guard, as it was when it set out.</summary>
        public float Odds;

        /// <summary>Past the half of it, so there is something to bring back.</summary>
        public bool HalfWay;
        public bool Recalled;

        /// <summary>By <see cref="Errand"/>, without the last. See <see cref="Surroundings"/>.</summary>
        public SiteData[] Sites = { new SiteData(), new SiteData(), new SiteData(), new SiteData(), new SiteData() };

        /// <summary>Who is held up there, and the first raid it would come back with on the other side.</summary>
        public bool HasCaptive;
        public Follower Captive = new Follower();
        public int CaptiveUntil;
    }

    /// <summary>What came of an outing, for whoever tells the player.</summary>
    public class OutingReport
    {
        public Errand Where;

        /// <summary>1 for all there was, less for a party called back, 0 for nothing.</summary>
        public float Share;
        public bool Recalled;
        public int Gold, Grubs, Crates, Raids;
        public bool Scroll;
        public bool HasOrnament;
        public Ornament Ornament;
        public int Home, Wounded;

        /// <summary>Names of those who did not come back.</summary>
        public List<string> Lost = new List<string>();

        /// <summary>Who was taken alive, and who was got out again. Null for nobody.</summary>
        public string Taken, Rescued;

        /// <summary>Whether the place lies in ruins now.</summary>
        public bool Ruined;
    }

    /// <summary>
    /// Parties sent up through the hero gate. What happens there is worked out and not shown;
    /// down here it is a question of who is missing while they are gone. One party at a time, no
    /// place twice between two raids, and nobody leaves while there is a hero in the dungeon.
    /// </summary>
    public class Outings : MonoBehaviour
    {
        public const int MostInParty = 5;
        public const int Places = 3;

        /// <summary>How many raids are sent before somebody held up there changes sides.</summary>
        public const int RaidsToTurn = 3;

        /// <summary>The way home for a party called back.</summary>
        public const float SecondsHome = 15f;

        /// <summary>How long they wait for an answer before they go on by themselves. Not counted while there is a raid on.</summary>
        public const float SecondsToAnswer = 40f;

        /// <summary>Outings longer than this have a question in the middle.</summary>
        const float LongFrom = 90f;

        /// <summary>What a crate is worth when there is no room for it in the workshop, and a scroll when all is known.</summary>
        const int GoldPerCrate = 15, GoldPerScroll = 90;

        /// <summary>With so many already waiting to come back, one more grudge changes nothing.</summary>
        const int MostGrudges = 4;

        MapPlan _plan;
        RoomManager _rooms;
        LooseGold _loose;
        CreatureManager _creatures;
        HeroManager _heroes;
        Research _research;
        Workshop _workshop;
        Larder _larder;
        Ornaments _ornaments;
        OutingData _data = new OutingData();

        /// <summary>Whether this map has a world above it at all.</summary>
        public bool Allowed => _plan != null && _plan.Outings;

        public OutingPhase Phase => _data.Phase;
        public Errand Where => _data.Where;
        public float Odds => _data.Odds;
        public bool HalfWay => _data.HalfWay;
        public IReadOnlyList<Errand> Offers => _data.Offers;
        public IReadOnlyList<int> Party => _data.Party;
        public bool IsSpent(Errand errand) => _data.Spent.Contains(errand);

        /// <summary>Which of the creatures is held up there, or null, and how many raids are left to get it out.</summary>
        public Follower Captive => _data.HasCaptive ? _data.Captive : null;
        public int RaidsToRescue => Mathf.Max(0, _data.CaptiveUntil - _heroes.WavesSent);

        /// <summary>How many raids are left before a robbed place stands again, or 0.</summary>
        public bool IsRebuilt(Errand errand) => RaidsToRebuild(errand) == 0 && _heroes.Around.GuardFactor(errand) > 1f;
        public int RaidsToRebuild(Errand errand) => _heroes.Around.RaidsLeft(errand, _heroes.WavesSent);

        /// <summary>Waiting for an answer, and nothing more pressing going on.</summary>
        public bool WantsAnswer => Phase == OutingPhase.Asking && _heroes.HeroCount == 0;

        public float SecondsToAnswerLeft => _data.Timer;

        /// <summary>Until they are back at the gate, if nobody stops them.</summary>
        public float SecondsLeft => Phase == OutingPhase.Away && !_data.HalfWay && IsLong ? _data.Timer + Half
            : Phase == OutingPhase.Asking ? Half : Phase == OutingPhase.None ? 0f : Mathf.Max(0f, _data.Timer);

        bool IsLong => OutingCatalog.Get(Where).Seconds >= LongFrom;
        float Half => OutingCatalog.Get(Where).Seconds / 2f;

        /// <summary>Anything the map of the surroundings shows is different now.</summary>
        public event Action Changed;

        /// <summary>Through the gate and gone, all of them.</summary>
        public event Action SetOff;

        /// <summary>Turned round before they were through the gate, because somebody was coming in.</summary>
        public event Action CalledOff;

        public event Action Asked;
        public event Action<OutingReport> Returned;

        /// <summary>Nobody came for the one in the cell, so it comes back with a raid.</summary>
        public event Action<HeroRecord> Turned;

        public void Configure(MapPlan plan, RoomManager rooms, LooseGold loose, CreatureManager creatures, HeroManager heroes,
                              Research research, Workshop workshop, Larder larder, Ornaments ornaments, OutingData data = null)
        {
            _plan = plan;
            _rooms = rooms;
            _loose = loose;
            _creatures = creatures;
            _heroes = heroes;
            _research = research;
            _workshop = workshop;
            _larder = larder;
            _ornaments = ornaments;
            _data = data ?? new OutingData();
            if (!Allowed) return;

            heroes.WaveArrived += _ =>
            {
                TurnCaptive();
                DrawPlaces();
            };
            if (_data.Running) return;

            _data.Running = true;
            _data.Dice = new Dice(plan.Seed ^ 0x0F1E1D);

            // The easiest ones to begin with, whoever the dice favour.
            _data.Offers.Add(Errand.Farm);
            _data.Offers.Add(Errand.Convoy);
            var others = Exist().FindAll(e => !_data.Offers.Contains(e));
            _data.Offers.Add(others[_data.Dice.Next(others.Count)]);
        }

        /// <summary>
        /// What stands. A forge has nothing to give a dungeon that may not have a workshop, nor a chapel
        /// one without a library.
        /// </summary>
        List<Errand> Exist() => new List<Errand>(OutingCatalog.All).FindAll(e =>
            !(e == Errand.Forge && _plan.Banned.Contains(RoomType.Workshop)) && !(e == Errand.Chapel && _plan.Banned.Contains(RoomType.Library)) &&
            !_heroes.Around.IsRuined(e, _heroes.WavesSent));

        /// <summary>Whatever was not on the map comes first, so that every raid changes something.</summary>
        void DrawPlaces()
        {
            var fresh = Exist();
            var seen = fresh.FindAll(_data.Offers.Contains);
            fresh.RemoveAll(_data.Offers.Contains);
            _data.Offers.Clear();
            _data.Spent.Clear();
            int places = _data.HasCaptive ? Places - 1 : Places;
            while (_data.Offers.Count < places && fresh.Count + seen.Count > 0)
            {
                var from = fresh.Count > 0 ? fresh : seen;
                int i = _data.Dice.Next(from.Count);
                _data.Offers.Add(from[i]);
                from.RemoveAt(i);
            }

            if (_data.HasCaptive) _data.Offers.Add(Errand.Rescue);
            _data.Offers.Sort();
            Changed?.Invoke();
        }

        /// <summary>Not while somebody is on the way to get it out: they were told there was time.</summary>
        void TurnCaptive()
        {
            if (!_data.HasCaptive || RaidsToRescue > 0 || Phase != OutingPhase.None && Where == Errand.Rescue) return;

            var turned = new HeroRecord
            {
                Name = _data.Captive.Soul.Name, Kind = HeroKind.Knight, Level = Mathf.Min(HeroChronicle.MaxLevel, _data.Captive.Level),
                Stubborn = true, HasPast = true, Past = _data.Captive.Kind, PastSoul = _data.Captive.Soul,
            };
            _data.HasCaptive = false;
            _data.Captive = new Follower();
            _heroes.Chronicle.PutOff(turned);
            Turned?.Invoke(turned);
        }

        // ---------------------------------------------------------------- who to send

        /// <summary>What a party is worth there. Compare with <see cref="GuardOf"/>.</summary>
        public static float StrengthOf(Errand errand, IEnumerable<CreatureAI> party)
        {
            float total = 0f;
            var kinds = new HashSet<CreatureKind>();
            foreach (var creature in party)
            {
                total += creature.Might * OutingCatalog.FitOf(errand, creature.Stats, creature.Kind);
                kinds.Add(creature.Kind);
            }

            return total * OutingCatalog.MixOf(errand, kinds.Count);
        }

        /// <summary>They are on their guard up there as well, the longer the war goes on.</summary>
        public float GuardOf(Errand errand) =>
            OutingCatalog.Get(errand).Guard * _heroes.Around.GuardFactor(errand) * _heroes.Strength * (1f + OutingCatalog.GuardGrowth * (_heroes.WavesSent + _heroes.WarBehind));

        public float OddsOf(Errand errand, IEnumerable<CreatureAI> party) => StrengthOf(errand, party) / Mathf.Max(1f, GuardOf(errand));

        /// <summary>Why nobody can go anywhere just now, or null.</summary>
        public string Blocker =>
            !Allowed ? T("nobody goes up from here", "z tej mapy nie ma drogi na górę")
            : Phase != OutingPhase.None ? T("a party is out already", "jedna drużyna jest już w drodze")
            : !_heroes.GateReachable ? T("the way up is through the hero gate, so dig to it first", "na górę prowadzi brama bohaterów, więc najpierw trzeba się do niej dokopać")
            : _heroes.HeroCount > 0 ? T("not while there are heroes in the dungeon", "nie teraz, bo w lochu są bohaterowie") : null;

        public bool CanSend(Errand errand, IReadOnlyList<CreatureAI> party, out string reason)
        {
            reason = Blocker;
            if (reason != null) return false;

            if (!_data.Offers.Contains(errand) || IsSpent(errand)) reason = T("nothing left there until the next raid", "przed następnym najazdem nic już tam nie zostanie");
            else if (party.Count == 0) reason = T("choose who is to go", "wybierz, kto ma iść");
            else if (party.Count > MostInParty) reason = T($"no more than {MostInParty} at a time", $"naraz może iść najwyżej {MostInParty}");
            else
                foreach (var creature in party)
                    if (!creature.CanSetOut) reason = T("somebody chosen cannot go", "ktoś z wybranych nie może teraz iść");

            return reason == null;
        }

        public bool Send(Errand errand, IReadOnlyList<CreatureAI> party)
        {
            if (!CanSend(errand, party, out _)) return false;

            _data.Party.Clear();
            foreach (var creature in party)
                if (creature.SetOut(_rooms.HeroGateCell)) _data.Party.Add(creature.Id);

            if (_data.Party.Count == 0) return false;
            _data.Phase = OutingPhase.Leaving;
            _data.Where = errand;
            _data.HalfWay = _data.Recalled = false;
            _data.Timer = OutingCatalog.Get(errand).Seconds;
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Back before their time. Half of what there was, once they are half way through it;
        /// before that nothing, or the gate would be a place to pick up gold from.
        /// </summary>
        public bool Recall()
        {
            if (Phase == OutingPhase.Leaving)
            {
                Disband();
                return true;
            }

            if (Phase != OutingPhase.Away && Phase != OutingPhase.Asking) return false;
            _data.Timer = Mathf.Min(SecondsHome, SecondsLeft);
            _data.Phase = OutingPhase.Returning;
            _data.Recalled = true;
            Changed?.Invoke();
            return true;
        }

        /// <summary>The answer to the question half way.</summary>
        public bool GoOn()
        {
            if (Phase != OutingPhase.Asking) return false;

            _data.Phase = OutingPhase.Away;
            _data.Timer = Half;
            Changed?.Invoke();
            return true;
        }

        // ---------------------------------------------------------------- on the way

        void Update()
        {
            if (!Allowed || Phase == OutingPhase.None) return;

            if (Phase == OutingPhase.Leaving)
            {
                TickLeaving();
                return;
            }

            if (Phase == OutingPhase.Asking && _heroes.HeroCount > 0) return;
            _data.Timer -= Time.deltaTime;

            if (Phase == OutingPhase.Away && !_data.HalfWay && _data.Timer <= (IsLong ? 0f : Half))
            {
                _data.HalfWay = true;
                // Nobody asks a child to weigh one thing against another.
                if (IsLong && !_plan.Gentle)
                {
                    _data.Phase = OutingPhase.Asking;
                    _data.Timer = SecondsToAnswer;
                    Asked?.Invoke();
                    Changed?.Invoke();
                    return;
                }

                if (IsLong) _data.Timer = Half;
            }

            if (_data.Timer > 0f) return;
            if (Phase == OutingPhase.Asking) GoOn();
            // With the way shut they wait outside it until somebody digs it out again.
            else if (_heroes.GateReachable) ComeHome();
        }

        /// <summary>Whoever is lifted, called away or cannot get through is simply no longer one of them.</summary>
        void TickLeaving()
        {
            bool turned = _heroes.HeroCount > 0;
            if (turned)
            {
                Disband();
                CalledOff?.Invoke();
                return;
            }

            var party = Members();
            party.RemoveAll(c => c.State != CreatureState.SettingOut && !c.IsAway);
            if (party.Count == 0)
            {
                Disband();
                return;
            }

            _data.Party = party.ConvertAll(c => c.Id);
            if (!party.TrueForAll(c => c.IsAway)) return;

            _data.Phase = OutingPhase.Away;
            _data.Odds = OddsOf(Where, party);
            _data.Spent.Add(Where);
            _data.Timer = IsLong ? Half : OutingCatalog.Get(Where).Seconds;
            SetOff?.Invoke();
            Changed?.Invoke();
        }

        void Disband()
        {
            int place = 0;
            foreach (var creature in Members())
                if (creature.IsAway) creature.ComeBack(GateTile(place++), 0);
                else if (creature.State == CreatureState.SettingOut) creature.StandDown();

            Clear();
        }

        void Clear()
        {
            _data.Phase = OutingPhase.None;
            _data.Party.Clear();
            Changed?.Invoke();
        }

        List<CreatureAI> Members()
        {
            var party = new List<CreatureAI>();
            foreach (var creature in _creatures.Creatures) if (_data.Party.Contains(creature.Id)) party.Add(creature);
            return party;
        }

        Vector2Int GateTile(int place)
        {
            var gate = _rooms.TilesOf(RoomType.HeroGate);
            return place == 0 ? _rooms.HeroGateCell : gate[place % gate.Count];
        }

        // ---------------------------------------------------------------- what came of it

        /// <summary>In a hundred. Nothing goes wrong where it was said to be easy.</summary>
        static int ChanceOf(Risk risk, float odds) =>
            risk == Risk.Easy ? 100 : risk == Risk.Risky ? Mathf.RoundToInt(45f + 90f * (odds - OutingCatalog.MadBelow)) : Mathf.RoundToInt(40f * odds);

        /// <summary>The same for each of them not to come back.</summary>
        static int DeathOf(Risk risk, bool won) => risk == Risk.Easy ? 0 : risk == Risk.Risky ? (won ? 5 : 15) : won ? 20 : 45;

        void ComeHome()
        {
            var entry = OutingCatalog.Get(Where);
            var party = Members();
            var risk = _plan.Gentle ? Risk.Easy : OutingCatalog.RiskOf(_data.Odds);
            bool early = _data.Recalled && !_plan.Gentle;
            bool won = !early && _data.Dice.Next(100) < ChanceOf(risk, _data.Odds);

            var report = new OutingReport { Where = Where, Recalled = early };
            // Half of it, and less for a party that could not carry even that off.
            report.Share = early ? _data.HalfWay && Where != Errand.Rescue ? 0.5f * Mathf.Min(1f, _data.Odds) : 0f : won ? 1f : 0f;

            // Asked before anybody is hurt: the one the guards will remember.
            CreatureAI fiercest = null;
            foreach (var creature in party) if (fiercest == null || creature.Might > fiercest.Might) fiercest = creature;

            int place = 0;
            foreach (var creature in party)
            {
                if (!early && !_plan.Gentle && _data.Dice.Next(100) < DeathOf(risk, won))
                {
                    // Alive if they have a cell free. A turncoat they do not take twice.
                    if (Where != Errand.Rescue && !_data.HasCaptive && creature.Kind != CreatureKind.Turncoat && _data.Dice.Next(2) == 0)
                    {
                        Imprison(creature);
                        report.Taken = creature.Soul.Name;
                        continue;
                    }

                    report.Lost.Add(creature.Soul.Name);
                    creature.Perish();
                    continue;
                }

                int hurt = _plan.Gentle || early && !_data.HalfWay ? 0 : HurtBy(risk, won || early);
                if (early) hurt /= 2;
                creature.ComeBack(GateTile(place++), creature.Health * hurt / 100);
                creature.Soul.Remember(T("Has been up there: ", "Wyprawa na górę: ") + entry.Name);
                report.Home++;
                if (hurt > 0) report.Wounded++;
            }

            if (report.Home == 0) report.Share = 0f;
            else if (Where != Errand.Rescue) Unload(entry, report);
            else if (won) BringBack(report, GateTile(place));

            // Nobody up there minds a child, and a cell is not a place anybody has to rebuild.
            if (won && report.Home > 0 && !_plan.Gentle && Where != Errand.Rescue)
            {
                report.Ruined = true;
                if (!IsSpent(Where)) _data.Spent.Add(Where);
                _heroes.Plunder(Where);
                // The other places have answers of their own; a farm has a family.
                if (Where == Errand.Farm && _heroes.Chronicle.Waiting.Count < MostGrudges)
                    _heroes.Chronicle.Wrong(entry.Keeper, fiercest.Kind, _data.Dice);
            }

            Clear();
            Returned?.Invoke(report);
        }

        void Imprison(CreatureAI creature)
        {
            _data.HasCaptive = true;
            _data.Captive = new Follower { Kind = creature.Kind, Level = creature.Level, Soul = creature.Soul };
            _data.CaptiveUntil = _heroes.WavesSent + RaidsToTurn;
            creature.FallCaptive();

            // In the place of the one they have just come from, so that there are never more than there is room for.
            int here = _data.Offers.IndexOf(Where);
            if (here < 0 && _data.Offers.Count == Places) here = Places - 1;
            if (here >= 0) _data.Offers.RemoveAt(here);
            _data.Offers.Add(Errand.Rescue);
        }

        void BringBack(OutingReport report, Vector2Int cell)
        {
            var home = _data.Captive;
            _data.HasCaptive = false;
            _data.Captive = new Follower();
            _data.Offers.Remove(Errand.Rescue);
            home.Soul.Remember(T("Got out of a cell up there", "Powrót z niewoli"));
            _creatures.Welcome(home.Kind, cell, home);
            report.Rescued = home.Soul.Name;
        }

        /// <summary>How much of its health, in a hundred, it left up there.</summary>
        int HurtBy(Risk risk, bool won)
        {
            int least = risk == Risk.Easy ? 5 : risk == Risk.Risky ? 20 : 45;
            return least + _data.Dice.Next(risk == Risk.Easy ? 16 : 31) + (won ? 0 : 15);
        }

        void Unload(OutingCatalog.Entry entry, OutingReport report)
        {
            if (report.Share <= 0f) return;

            report.Gold = Mathf.RoundToInt(entry.Gold * report.Share);
            report.Grubs = _larder.Restock(Mathf.RoundToInt(entry.Grubs * report.Share));

            int crates = Mathf.RoundToInt(entry.Crates * report.Share);
            report.Crates = Mathf.Min(crates, Mathf.Max(0, _workshop.Capacity - _workshop.Parts));
            if (report.Crates > 0) _workshop.Deliver(report.Crates);
            report.Gold += (crates - report.Crates) * GoldPerCrate;

            if (entry.Study > 0f)
            {
                report.Scroll = !_research.Complete;
                if (report.Scroll) _research.Study(entry.Study * report.Share);
                else report.Gold += Mathf.RoundToInt(GoldPerScroll * report.Share);
            }

            report.Raids = Mathf.RoundToInt(entry.Raids * report.Share);
            if (report.Raids > 0) report.Raids = _heroes.ScoutAhead(report.Raids);

            // On the floor by the gate, where it is as much the heroes' as anybody's until the imps have been.
            _loose.Drop(_rooms.HeroGateCell, report.Gold);

            var ornament = OutingCatalog.OrnamentOf(report.Where);
            if (report.Share < 1f || !_plan.Gentle && _ornaments.Owned(ornament) > 0 && _data.Dice.Next(3) != 0) return;
            report.HasOrnament = true;
            report.Ornament = ornament;
            _ornaments.Receive(ornament);
        }
    }
}
