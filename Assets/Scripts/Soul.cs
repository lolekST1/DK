using System;
using System.Collections.Generic;
using static DK.Lang;

namespace DK
{
    public enum Trait
    {
        Brave,
        Greedy,
        Glutton,
        Diligent,
        Lazy,
        Patient,
    }

    /// <summary>
    /// What makes one creature this one and not another of its kind: a name, one quirk that pulls
    /// both ways, and what it has lived through. It remembers heroes by name and hits the ones
    /// it has met before harder, which is the other half of what heroes do to it.
    /// </summary>
    [Serializable]
    public class Soul
    {
        public const float OldFoeBonus = 1.25f;
        const int LongestMemory = 4;

        static readonly string[] First =
            { "Grub", "Skar", "Mog", "Vex", "Nib", "Rask", "Ooz", "Thrag", "Zil", "Karn", "Pox", "Drub", "Mur", "Yag", "Sniv", "Ghol" };

        static readonly string[] Last = { "nak", "bit", "gut", "wick", "tooth", "ble", "rot", "zik", "maw", "ling", "ash", "ur" };

        public string Name = "";
        public Trait Trait;
        public int Kills;

        /// <summary>Newest last. Written down in whatever language they happened in.</summary>
        public List<string> Memories = new List<string>();
        public List<string> Foes = new List<string>();

        public Soul() { }

        public Soul(Dice random)
        {
            Name = First[random.Next(First.Length)] + Last[random.Next(Last.Length)];
            Trait = (Trait)random.Next(6);
        }

        public void Remember(string what)
        {
            Memories.Add(what);
            if (Memories.Count > LongestMemory) Memories.RemoveAt(0);
        }

        public void Met(HeroRecord hero)
        {
            if (hero == null || Knows(hero)) return;

            Foes.Add(hero.Name);
            Remember(T("Fought ", "Stare porachunki: ") + hero.Name);
        }

        public bool Knows(HeroRecord hero) => hero != null && Foes.Contains(hero.Name);

        public void Slew(HeroRecord hero)
        {
            Kills++;
            Remember(T("Slew ", "Na rozkładzie: ") + (hero != null ? hero.Name : T("a hero", "nieznany bohater")));
        }

        // ---------------------------------------------------------------- what the quirk does

        public float Damage => Trait == Trait.Brave ? 1.2f : Trait == Trait.Greedy ? 1.15f : 1f;
        public float Health => Trait == Trait.Glutton ? 1.2f : Trait == Trait.Diligent ? 0.85f : 1f;
        public float Wage => Trait == Trait.Greedy ? 1.5f : 1f;
        public float Hunger => Trait == Trait.Glutton ? 1.6f : 1f;
        public float Fatigue => Trait == Trait.Lazy ? 1.5f : 1f;
        public float Mending => Trait == Trait.Lazy ? 1.6f : 1f;
        public float Pace => Trait == Trait.Diligent ? 1.4f : 1f;
        public float Temper => Trait == Trait.Patient ? 0.5f : Trait == Trait.Brave ? 1.3f : 1f;

        public static string Describe(Trait trait)
        {
            switch (trait)
            {
                case Trait.Brave: return T("Brave: hits harder, takes offence sooner", "Zuch: bije mocniej, ale szybciej się obraża");
                case Trait.Greedy: return T("Greedy: hits harder, wants half as much gold again", "Chciwiec: bije mocniej, ale żąda półtorej wypłaty");
                case Trait.Glutton: return T("Glutton: tougher, and always at the grubs", "Żarłok: wytrzymalszy, lecz wiecznie głodny");
                case Trait.Diligent: return T("Diligent: works fast, easily broken", "Pracuś: robota pali mu się w rękach, ale łatwo go zranić");
                case Trait.Lazy: return T("Lazy: tires quickly, mends quickly", "Leń: szybko się męczy i szybko wraca do zdrowia");
                default: return T("Patient: slow to take offence", "Stoik: niełatwo go obrazić");
            }
        }
    }
}
