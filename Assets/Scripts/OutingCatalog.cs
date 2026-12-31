using System;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>Where up there a party can be sent. The numbers are in saves.</summary>
    public enum Errand
    {
        Farm,
        Convoy,
        Forge,
        Chapel,
        Watchtower,

        /// <summary>Not a place like the others: only there while somebody is held, see <see cref="Outings.Captive"/>.</summary>
        Rescue,
    }

    /// <summary>What the player is told before anybody sets out.</summary>
    public enum Risk
    {
        Easy,
        Risky,
        Madness,
    }

    /// <summary>Something to stand on the floor and look at. One comes from each <see cref="Errand"/>, in the same order.</summary>
    public enum Ornament
    {
        Banner,
        Bell,
        Statue,
        Lantern,
        Fountain,
    }

    /// <summary>Every number about the places above, the way <see cref="RoomCatalog"/> has them for rooms.</summary>
    public static class OutingCatalog
    {
        /// <summary>The places, which are always there.</summary>
        public static readonly Errand[] All = Array.FindAll((Errand[])Enum.GetValues(typeof(Errand)), e => e != Errand.Rescue);
        public static readonly Ornament[] Ornaments = (Ornament[])Enum.GetValues(typeof(Ornament));

        /// <summary>A party this much stronger than the guard has it easy, and one this much weaker is mad to go.</summary>
        public const float EasyFrom = 1.25f, MadBelow = 0.75f;

        /// <summary>How much stronger every guard gets with each raid. More than the raiders do, because a garrison learns as well.</summary>
        public const float GuardGrowth = 0.12f;

        public struct Entry
        {
            public string Name;
            public string Blurb;

            /// <summary>Who is worth sending, in words.</summary>
            public string Advice;

            /// <summary>What there is to bring back, in words.</summary>
            public string Prize;

            /// <summary>Seconds from the gate and back to it.</summary>
            public float Seconds;

            /// <summary>What a party has to be a match for. One ordinary shellback is worth about 24.</summary>
            public float Guard;

            /// <summary>Who stands guard there, and will want to know who it was.</summary>
            public HeroKind Keeper;

            public int Gold, Grubs, Crates;

            /// <summary>Seconds of reading saved.</summary>
            public float Study;

            /// <summary>How many raids ahead the names of are found out.</summary>
            public int Raids;
        }

        public static Entry Get(Errand errand)
        {
            switch (errand)
            {
                case Errand.Convoy:
                    return new Entry
                    {
                        Name = T("The convoy", "Konwój"),
                        Blurb = T("A wagon of coin on a good road, going as fast as the horses will", "Wóz pełen monet pędzi dobrą drogą, ile sił w końskich nogach"),
                        Advice = T("Quick ones catch it", "Dogonią go tylko szybkie stwory"),
                        Prize = T("a lot of gold", "dużo złota"),
                        Seconds = 60f,
                        Guard = 60f,
                        Keeper = HeroKind.Archer,
                        Gold = 150,
                    };

                case Errand.Forge:
                    return new Entry
                    {
                        Name = T("The forge", "Kuźnia"),
                        Blurb = T("Parts by the crate, and smiths who know how to swing a hammer", "Części leżą tu całymi skrzyniami, ale kowale potrafią machnąć młotem"),
                        Advice = T("Strong ones carry most", "Najwięcej udźwigną silne stwory"),
                        Prize = T("crates for the workshop", "skrzynie do warsztatu"),
                        Seconds = 100f,
                        Guard = 105f,
                        Keeper = HeroKind.Sapper,
                        Gold = 30,
                        Crates = 4,
                    };

                case Errand.Chapel:
                    return new Entry
                    {
                        Name = T("The chapel", "Kaplica"),
                        Blurb = T("Old scrolls on the shelves, and nobody who still reads them", "Na półkach leżą stare zwoje, do których nikt już nie zagląda"),
                        Advice = T("Wraiths and scribes know what to take", "Upiór i Skryba wiedzą, co stamtąd zabrać"),
                        Prize = T("a scroll for the library", "zwój dla biblioteki"),
                        Seconds = 100f,
                        Guard = 85f,
                        Keeper = HeroKind.Priest,
                        Gold = 30,
                        Study = 60f,
                    };

                case Errand.Watchtower:
                    return new Entry
                    {
                        Name = T("The watchtower", "Strażnica"),
                        Blurb = T("The lists of the next raids hang on the wall, well guarded", "Na ścianie wiszą listy najbliższych najazdów i jest ich komu pilnować"),
                        Advice = T("The more kinds, the better", "Im więcej różnych gatunków, tym lepiej"),
                        Prize = T("who is in the next two raids", "skład dwóch następnych najazdów"),
                        Seconds = 150f,
                        Guard = 150f,
                        Keeper = HeroKind.Archer,
                        Gold = 40,
                        Raids = 2,
                    };

                case Errand.Rescue:
                    return new Entry
                    {
                        Name = T("The cells", "Cela na górze"),
                        Blurb = T("One of yours is held here, and they are talking it round", "Siedzi tu ktoś z Twojej załogi, a ludzie próbują przeciągnąć go na swoją stronę"),
                        Advice = T("A plain fight", "Liczy się sama siła"),
                        Prize = T("your own creature back", "Twój własny stwór"),
                        Seconds = 75f,
                        Guard = 70f,
                        Keeper = HeroKind.Knight,
                    };

                default:
                    return new Entry
                    {
                        Name = T("The farm", "Zagroda"),
                        Blurb = T("Fat grubs in the compost and a purse under the mattress", "W kompoście siedzą tłuste larwy, a pod siennikiem leży sakiewka"),
                        Advice = T("Anybody will do", "Poradzi sobie każdy"),
                        Prize = T("a little gold, and grubs", "trochę złota i larwy"),
                        Seconds = 60f,
                        Guard = 25f,
                        Keeper = HeroKind.Knight,
                        Gold = 60,
                        Grubs = 6,
                    };
            }
        }

        public static string NameOf(Errand errand) => Get(errand).Name;

        public static Ornament OrnamentOf(Errand errand) => (Ornament)(int)errand;

        public static string NameOf(Ornament ornament)
        {
            switch (ornament)
            {
                case Ornament.Bell: return T("Bell", "Dzwon");
                case Ornament.Statue: return T("Statue", "Posąg");
                case Ornament.Lantern: return T("Lantern", "Latarnia");
                case Ornament.Fountain: return T("Fountain", "Fontanna");
                default: return T("Pennant", "Sztandar");
            }
        }

        public static string NameOf(Risk risk) =>
            risk == Risk.Easy ? T("easy", "łatwo") : risk == Risk.Risky ? T("risky", "ryzykownie") : T("madness", "szaleństwo");

        public static Risk RiskOf(float odds) => odds >= EasyFrom ? Risk.Easy : odds >= MadBelow ? Risk.Risky : Risk.Madness;

        /// <summary>How much more or less a creature is worth there than in a plain fight.</summary>
        public static float FitOf(Errand errand, CreatureCatalog.Entry who, CreatureKind kind)
        {
            switch (errand)
            {
                case Errand.Convoy: return Mathf.Clamp(who.MoveSpeed / 2.4f, 0.7f, 1.6f);
                case Errand.Forge: return Mathf.Clamp(who.Health / 80f, 0.6f, 1.4f);
                case Errand.Chapel: return kind == CreatureKind.Scribe ? 2.2f : kind == CreatureKind.Wraith ? 1.6f : 0.8f;
                default: return 1f;
            }
        }

        /// <summary>For places where it takes all sorts: one kind alone falls short, and five do half as well again.</summary>
        public static float MixOf(Errand errand, int kinds) => errand == Errand.Watchtower ? 0.7f + 0.15f * kinds : 1f;
    }
}
