using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    public enum Deed
    {
        FirstBlood,
        CommanderSlain,
        VeteranSlain,
        Robbed,
        CreatureFell,
        CreatureLeft,
        Turned,
        Ransomed,
        Freed,
        Found,
        DugIn,
        HeartHalved,
        AllRead,
        RivalRepelled,
        RaidsHeld,
        CreatureTaken,
        GuardSlain,
    }

    /// <summary>One line of the chronicle, kept as facts and not as text, so that it reads in either language.</summary>
    [Serializable]
    public class Entry
    {
        public Deed What;
        public float At;
        public string Who = "";

        /// <summary>Gold, a level, a count of raids or a <see cref="FindKind"/>, depending on the deed.</summary>
        public int Number;

        /// <summary>How much of a story it is. The dull ones go first when there are too many.</summary>
        public int Weight;
    }

    /// <summary>
    /// What will be told about this dungeon. Only listens: the run would go exactly the same
    /// without it. Not to be confused with <see cref="HeroChronicle"/>, which is what they know up there.
    /// </summary>
    public class Annals
    {
        /// <summary>How many are kept, and how many of them are worth a page at the end.</summary>
        public const int Kept = 40, Told = 9;

        readonly GameState _state;

        List<Entry> Entries => _state.Annals;

        /// <summary>Raised with every new line.</summary>
        public event Action<Entry> Written;

        public Annals(Dungeon dungeon)
        {
            _state = dungeon.State;
            // Only once the last of them is gone: a heart that broke did not go on beating.
            void Survived()
            {
                if (dungeon.Heart.Health > 0 && dungeon.Heart.Health * 2 < dungeon.Heart.MaxHealth) Once(Deed.HeartHalved, 8);
            }

            dungeon.Heroes.HeroGone += (hero, killed, loot) =>
            {
                if (dungeon.Heroes.HeroCount == 0) Survived();
                // Beaten is not dead. What becomes of a captive is told by the prison.
                foreach (var captive in dungeon.Prison.Captives) if (killed && captive.Who == hero.Record) return;
                // A guard was at home, and never came back for anything.
                if (hero.IsGuard && killed) Write(Deed.GuardSlain, hero.Record.Name, hero.Record.Level, 2 + hero.Record.Level);
                else OnHeroGone(hero.Record, killed, loot);
            };
            dungeon.Heroes.DugThrough += _ => Once(Deed.DugIn, 4);
            dungeon.Heroes.WaveArrived += _ =>
            {
                int held = dungeon.Heroes.WavesSent - 1;
                if (held > 0 && held % 5 == 0) Write(Deed.RaidsHeld, "", held, 4 + held / 10);
            };
            dungeon.Creatures.CreatureLeft += (creature, _) =>
            {
                if (creature.Health <= 0) Write(Deed.CreatureFell, creature.Soul.Name, creature.Level, 2 + creature.Level * 2);
                else if (creature.IsAway) Write(Deed.CreatureTaken, creature.Soul.Name, creature.Level, 4 + creature.Level);
                else Write(Deed.CreatureLeft, creature.Soul.Name, creature.Level, 2 + creature.Level);
            };
            dungeon.Prison.Changed += (captive, fate) =>
            {
                if (fate == Fate.Turned) Write(Deed.Turned, captive.Who.Name, 0, 6);
                if (fate == Fate.Ransomed) Write(Deed.Ransomed, captive.Who.Name, Prison.RansomOf(captive), 3);
                if (fate == Fate.Freed) Write(Deed.Freed, captive.Who.Name, 0, 4);
            };
            dungeon.Discoveries.Opened += find =>
            {
                if (find.Radius > 0 && find.Kind != FindKind.Refuge) Write(Deed.Found, "", (int)find.Kind, 4);
            };
            dungeon.Research.Learned += _ =>
            {
                if (dungeon.Research.Complete) Once(Deed.AllRead, 5);
            };

            if (dungeon.Rival == null) return;
            var before = dungeon.Rival.Phase;
            dungeon.Rival.PhaseChanged += phase =>
            {
                if (before == RivalPhase.Marching && phase != RivalPhase.Marching)
                {
                    Write(Deed.RivalRepelled, "", 0, 7);
                    Survived();
                }

                before = phase;
            };
        }

        void OnHeroGone(HeroRecord hero, bool killed, int loot)
        {
            if (hero == null) return;

            if (!killed)
            {
                if (loot >= 40) Write(Deed.Robbed, hero.Name, loot, 3 + loot / 60);
                return;
            }

            if (HeroCatalog.Commands(hero.Kind)) Write(Deed.CommanderSlain, hero.Name, (int)hero.Kind, 9);
            else if (hero.Level > 0 && !hero.HasPast) Write(Deed.VeteranSlain, hero.Name, hero.Level, 3 + hero.Level);
            else Once(Deed.FirstBlood, 5, hero.Name);
        }

        void Once(Deed what, int weight, string who = "")
        {
            if (!Entries.Exists(e => e.What == what)) Write(what, who, 0, weight);
        }

        void Write(Deed what, string who, int number, int weight)
        {
            var entry = new Entry { What = what, At = _state.Elapsed, Who = who, Number = number, Weight = weight };
            Entries.Add(entry);
            if (Entries.Count > Kept)
            {
                int dullest = 0;
                for (int i = 1; i < Entries.Count; i++) if (Entries[i].Weight < Entries[dullest].Weight) dullest = i;
                Entries.RemoveAt(dullest);
            }

            Written?.Invoke(entry);
        }

        /// <summary>
        /// The best of it, in the order it happened. The same thing told again is worth less every
        /// time, or a long war would be nothing but a list of the fallen.
        /// </summary>
        public static List<Entry> Highlights(GameState state, int count = Told)
        {
            var best = new List<Entry>();
            while (best.Count < count && best.Count < state.Annals.Count)
            {
                Entry next = null;
                int most = int.MinValue;
                foreach (var entry in state.Annals)
                {
                    if (best.Contains(entry)) continue;
                    int worth = entry.Weight - 2 * best.FindAll(e => e.What == entry.What).Count;
                    if (worth > most) (next, most) = (entry, worth);
                }

                best.Add(next);
            }

            return state.Annals.FindAll(best.Contains);
        }

        public static string Tell(Entry entry)
        {
            string who = entry.Who;
            int n = entry.Number;
            // As in HeroRecord: every woman's name in the Polish list ends in "a", and no man's does.
            bool she = who.Split(' ')[0].EndsWith("a");
            switch (entry.What)
            {
                case Deed.FirstBlood: return T($"First blood: {who} never left the dungeon", she ? $"Pierwsza krew: {who} nie wyszła już z lochu" : $"Pierwsza krew: {who} nie wyszedł już z lochu");
                case Deed.CommanderSlain: return T($"{HeroCatalog.NameOf((HeroKind)n)} fell here, bodyguard and all", $"W tych komnatach poległ dowódca wyprawy: {HeroCatalog.NameOf((HeroKind)n)}");
                case Deed.VeteranSlain: return T($"{who} had got away before, and came back once too often", she ? $"{who} raz już stąd uciekła, ale wróciła o jeden raz za dużo" : $"{who} raz już stąd uciekł, ale wrócił o jeden raz za dużo");
                case Deed.Robbed: return T($"{who} got away with {n} gold", she ? $"{who} wyniosła z lochu {n} szt. złota" : $"{who} wyniósł z lochu {n} szt. złota");
                case Deed.CreatureFell: return n > 0 ? T($"{who} fell in battle, a creature of level {n}", $"W walce poległ stwór poziomu {n}, na którego wołano {who}")
                                                     : T($"{who} fell in battle", $"W walce poległ stwór, na którego wołano {who}");
                case Deed.CreatureLeft: return T($"{who} had had enough and left", $"Stwór imieniem {who} miał już dość i opuścił loch");
                case Deed.CreatureTaken: return T($"{who} was taken prisoner up there", $"Stwór imieniem {who} trafił na górze do niewoli");
                case Deed.GuardSlain: return T($"{who} fell defending the castle", she ? $"{who} poległa, broniąc twierdzy" : $"{who} poległ, broniąc twierdzy");
                case Deed.Turned: return T($"{who} changed sides in the cells", she ? $"{who} przeszła w więzieniu na Twoją stronę" : $"{who} przeszedł w więzieniu na Twoją stronę");
                case Deed.Ransomed: return T($"{n} gold paid for {who}", $"Za więźnia ({who}) wpłynął okup w wysokości {n} szt. złota");
                case Deed.Freed: return T($"{who} broke out of the cells", she ? $"{who} uciekła z więzienia" : $"{who} uciekł z więzienia");
                case Deed.DugIn: return T("The heroes dug their own way in", "Bohaterowie sami przekopali się do lochu");
                case Deed.HeartHalved: return T("The heart was more than half broken, and went on beating", "Serce lochu straciło ponad połowę sił, a mimo to biło dalej");
                case Deed.AllRead: return T("The last book in the library was read", "W bibliotece przeczytano ostatnią księgę");
                case Deed.RivalRepelled: return T("The other keeper's army came, and did not go home", "Armia rywala przyszła pod serce i odeszła z niczym");
                case Deed.RaidsHeld: return T($"{n} raids had come and gone", $"Loch miał już za sobą {n} {Plural(n, "najazd", "najazdy", "najazdów")}");
                default:
                    switch ((FindKind)n)
                    {
                        case FindKind.Tomb: return T("A tomb was opened, and its guards woke", "Po otwarciu grobowca zbudzili się jego strażnicy");
                        case FindKind.Prisoner: return T("A forgotten prisoner was found, and stayed", "W zasypanej celi odnalazł się zapomniany więzień i został na służbie");
                        default: return T("Somebody's old room was found behind the rock", "Za skałą odnalazła się porzucona przed laty komnata");
                    }
            }
        }
    }
}
