using System;
using System.Collections.Generic;
using static DK.Lang;

namespace DK
{
    /// <summary>In the order they lie on the map of the world. The numbers go into saves.</summary>
    public enum LandId
    {
        None = 0,
        FirstDig,
        BarrenVein,
        LightlessShaft,
        BesiegedHall,
        GraniteMarch,
        RestlessHeart,
        PaleFen,
        SilentPortal,
        DrownedStair,
        CrownMint,
        AshArena,
        MarshalsHill,
    }

    /// <summary>
    /// The twelve lands of the campaign. Each brings one thing the player has not had before
    /// and changes one rule, and no two are won the same way: what a land counts, or who has to
    /// fall in it, belongs to that land alone.
    /// </summary>
    public static class Lands
    {
        public static readonly LandId[] All =
            Array.FindAll((LandId[])Enum.GetValues(typeof(LandId)), id => id != LandId.None);

        /// <summary>How many steps the way to the end has. Every step is one land out of those that lie on it.</summary>
        public const int Steps = 7;

        /// <summary>Which step a land lies on. All but the first and the last offer a choice of two.</summary>
        public static int StepOf(LandId id) => (int)id / 2;

        public static List<LandId> OnStep(int step) => new List<LandId>(Array.FindAll(All, id => StepOf(id) == step));

        public struct Entry
        {
            public string Name;
            public string Blurb;

            /// <summary>What is new here, and which rule is not what it was.</summary>
            public string News;
            public string Rule;
        }

        public static Entry Get(LandId id)
        {
            switch (id)
            {
                case LandId.BarrenVein:
                    return new Entry
                    {
                        Name = T("The Barren Vein", "Jałowa Żyła"),
                        Blurb = T("Somebody has already had everything out of this rock. What gold there is lies in a few forgotten hoards, and the rest comes in through the gate, in the pockets of heroes.",
                                  "Z tej skały ktoś wybrał już wszystko, co miało wartość. Zostało kilka zapomnianych schowków, a resztę złota przynoszą w kieszeniach bohaterowie, którzy zapuszczają się pod ziemię."),
                        News = T("the library", "biblioteka"),
                        Rule = T("no gold in the rock, a purse on every hero", "skała bez złota, za to każdy bohater nosi sakiewkę"),
                    };
                case LandId.LightlessShaft:
                    return new Entry
                    {
                        Name = T("The Lightless Shaft", "Bezsłoneczna Sztolnia"),
                        Blurb = T("Torches die in this air. Creatures only notice what walks right past them or into the light of a guard post, and every chamber you break into is heard all the way to the surface.",
                                  "W tutejszym powietrzu gasną pochodnie, więc stwory zauważają intruza dopiero wtedy, gdy przechodzi tuż obok albo wejdzie w światło posterunku. Do tego łoskot każdej otwieranej komnaty niesie się aż na powierzchnię."),
                        News = T("the guard post", "posterunek"),
                        Rule = T("no torches, and every chamber you open brings a raid", "brak pochodni, a każda otwarta komnata ściąga najazd"),
                    };
                case LandId.BesiegedHall:
                    return new Entry
                    {
                        Name = T("The Besieged Hall", "Oblężona Sala"),
                        Blurb = T("The heroes were here first. The gate stands open from the first minute, and raids follow one another without a pause.",
                                  "Bohaterowie zjawili się tu przed Tobą. Brama stoi otworem od pierwszej minuty, a najazdy ciągną jeden za drugim, nie zostawiając czasu na spokojną budowę."),
                        News = T("the workshop, doors and traps", "warsztat, drzwi i pułapki"),
                        Rule = T("under siege from the start", "oblężenie od samego początku"),
                    };
                case LandId.GraniteMarch:
                    return new Entry
                    {
                        Name = T("The Granite March", "Granitowe Pogranicze"),
                        Blurb = T("The Siege Master does not look for corridors and digs straight for the heart. Only granite and water stop the pick, and this land has granite to spare.",
                                  "Mistrz Oblężeń nie szuka korytarzy, tylko kuje w skale najkrótszą drogę do serca. Jego kilof zatrzymuje się dopiero na granicie i na wodzie, a granitu akurat tutaj nie brakuje."),
                        News = T("the training room", "sala treningowa"),
                        Rule = T("the commander comes through the rock", "dowódca przebija się przez skałę"),
                    };
                case LandId.RestlessHeart:
                    return new Entry
                    {
                        Name = T("The Restless Heart", "Wędrujące Serce"),
                        Blurb = T("This chamber will not hold. Dig a way to the new one and send the heart along it, knowing that every hero up there will come running once it sets out.",
                                  "Tej komnaty nie da się utrzymać. Trzeba przekopać drogę do nowej i wysłać nią serce, a gdy tylko wyruszy, zbiegną się po nie wszyscy bohaterowie z okolicy."),
                        News = T("a heart that can be carried", "serce, które można przenieść"),
                        Rule = T("the heart has to leave", "serce musi zmienić miejsce"),
                    };
                case LandId.PaleFen:
                    return new Entry
                    {
                        Name = T("The Pale Fen", "Blade Mokradła"),
                        Blurb = T("The Huntress shoots from further off than anybody and leaps away from whoever gets close. Between the lakes there are narrow places where she has nowhere to leap.",
                                  "Łowczyni razi z daleka, a kiedy ktoś się do niej zbliży, jednym skokiem znajduje się poza zasięgiem. Między jeziorami są jednak przesmyki, w których nie ma dokąd uciec."),
                        News = T("bridges and lakes", "jeziora i mosty"),
                        Rule = T("the commander hunts the garrison first", "dowódczyni poluje najpierw na załogę"),
                    };
                case LandId.SilentPortal:
                    return new Entry
                    {
                        Name = T("The Silent Portal", "Milczący Portal"),
                        Blurb = T("Nobody comes to this place of their own will. Whoever you brought is all you have, apart from the prisoners walled up in the ruins.",
                                  "Do tego miejsca nikt nie przychodzi z własnej woli. Zostaje Ci załoga, z którą tu wchodzisz, oraz więźniowie zamurowani w ruinach, jeśli ktoś się do nich dokopie."),
                        News = T("prisoners in the ruins", "więźniowie w ruinach"),
                        Rule = T("no portal", "brak portalu"),
                    };
                case LandId.DrownedStair:
                    return new Entry
                    {
                        Name = T("The Drowned Stair", "Zatopione Schody"),
                        Blurb = T("The water keeps heroes away longer than usual, but the books here are soaked through and slow to read. Work out everything there is to know before they find a way across.",
                                  "Woda powstrzymuje bohaterów dłużej niż zwykle, tyle że tutejsze księgi nasiąkły wilgocią i czyta się je powoli. Trzeba zgłębić całą dostępną wiedzę, zanim ktoś znajdzie drogę na drugi brzeg."),
                        News = T("ruins with a library in them", "ruiny z porzuconymi bibliotekami"),
                        Rule = T("won with books and not with blows", "wygrywają księgi zamiast ciosów"),
                    };
                case LandId.CrownMint:
                    return new Entry
                    {
                        Name = T("The Crown Mint", "Mennica Koronna"),
                        Blurb = T("Creatures here want paying twice as often, and the Paymaster is waiting for the day you are short. Whoever has a grudge will take the Crown's money and leave.",
                                  "Stwory domagają się tu wypłaty dwa razy częściej, a Płatnik czeka na dzień, w którym zabraknie złota. Każdy, kto nosi w sobie urazę, weźmie pieniądze Korony i odejdzie."),
                        News = T("rich seams", "bogate żyły"),
                        Rule = T("payday twice as often, and a commander who bribes", "wypłata dwa razy częściej i dowódca, który przekupuje"),
                    };
                case LandId.AshArena:
                    return new Entry
                    {
                        Name = T("The Ash Arena", "Arena Popiołów"),
                        Blurb = T("There is room for five creatures between the lava lakes and not one more. Since numbers will not do it, those five have to become something.",
                                  "Między jeziorami lawy mieści się najwyżej pięć stworów i ani jednego więcej. Skoro nie da się wygrać liczebnością, trzeba zrobić z tej piątki prawdziwych wojowników."),
                        News = T("lava", "lawa"),
                        Rule = T("five creatures at most", "najwyżej pięć stworów"),
                    };
                case LandId.MarshalsHill:
                    return new Entry
                    {
                        Name = T("Under the Marshal's Hill", "Pod Wzgórzem Marszałka"),
                        Blurb = T("Everybody who ever got away from you meets here. The other commanders lead raids of their own first, and then the High Marshal comes down in person.",
                                  "Tutaj spotykają się wszyscy, którzy kiedykolwiek Ci umknęli. Najpierw własne najazdy poprowadzą pozostali dowódcy, a na końcu pod ziemię zejdzie sam Wielki Marszałek."),
                        News = T("the High Marshal", "Wielki Marszałek"),
                        Rule = T("four commanders in one war", "czworo dowódców w jednej wojnie"),
                    };
                default:
                    return new Entry
                    {
                        Name = T("The First Dig", "Pierwszy Wykop"),
                        Blurb = T("A small dig in quiet rock. Find the portal, make beds and see that word gets round: a keeper with a garrison is a keeper to be reckoned with.",
                                  "Niewielki wykop w spokojnej skale. Wystarczy odnaleźć portal i przygotować legowiska, a wieść o nowym lochu rozejdzie się sama i sprowadzi pierwszych mieszkańców."),
                        News = T("the portal and its creatures", "portal i jego stwory"),
                        Rule = T("treasuries, lairs and hatcheries only", "tylko skarbce, legowiska i wylęgarnie"),
                    };
            }
        }

        /// <summary>What a commander cannot stand, for whoever wants to know before it comes.</summary>
        public static string WeaknessOf(HeroKind commander)
        {
            switch (commander)
            {
                case HeroKind.Breaker: return T("Slow, and stopped by granite and water.", "Porusza się powoli, a granit i woda zatrzymują go na dobre.");
                case HeroKind.Huntress: return T("Close in from two sides, and she has nowhere to leap.", "Osaczona z dwóch stron nie ma dokąd odskoczyć.");
                case HeroKind.Paymaster: return T("Can only buy creatures who are unpaid, angry or greedy.", "Przekupi tylko stwory chciwe, rozgniewane albo bez wypłaty.");
                default: return T("Walks straight for the heart, through whatever stands there.", "Idzie prosto po serce, więc wiadomo, gdzie na niego czekać.");
            }
        }

        // ---------------------------------------------------------------- the ground and the rules

        public static MapPlan Plan(LandId id, Difficulty difficulty, int campaign)
        {
            var hard = Challenge.Get(difficulty);
            int step = StepOf(id);
            var plan = new MapPlan
            {
                Land = id,
                Campaign = campaign,
                Difficulty = difficulty,
                Seed = unchecked(campaign * 31 + (int)id * 7919) & 0x7FFFFFFF,
                Width = 40,
                Depth = 40,
                GoldChance = hard.GoldChance,
                FirstRaidDelay = hard.FirstRaidDelay,
                RaidInterval = hard.RaidInterval,
                HeroStrength = hard.HeroStrength,

                // Nobody may sit out a land behind a gate that was never opened.
                DigInAfter = 300f,
                WarBehind = step,
                Storms = true,
                RaidsBeforeLord = 6,
                Ruins = 2,
                Ridges = 2,
            };

            switch (id)
            {
                case LandId.FirstDig:
                    plan.Width = plan.Depth = 32;
                    plan.Goal = Goal.Garrison;
                    plan.GoalAmount = 8;
                    plan.Ruins = plan.Ridges = 0;
                    plan.Incidents = false;
                    plan.Banned.AddRange(new[] { RoomType.Library, RoomType.TrainingRoom, RoomType.Workshop, RoomType.GuardPost, RoomType.Bridge });
                    break;

                case LandId.BarrenVein:
                    plan.Goal = Goal.SlayHeroes;
                    plan.GoalAmount = 12;
                    plan.GoldChance = 0f;
                    plan.NoGems = true;
                    plan.Caches = 10;
                    plan.Purse = 90;
                    plan.ExtraGold = 120;
                    plan.DigInAfter = 200f;
                    plan.RaidsBeforeLord = 7;
                    plan.Banned.AddRange(new[] { RoomType.TrainingRoom, RoomType.Workshop, RoomType.GuardPost });
                    break;

                case LandId.LightlessShaft:
                    plan.Goal = Goal.Unearth;
                    plan.GoalAmount = 6;
                    plan.Ruins = 8;
                    plan.Dark = plan.Loud = true;
                    plan.RaidsBeforeLord = 0;
                    plan.Known.Add(Topic.GuardPost);
                    plan.Banned.AddRange(new[] { RoomType.TrainingRoom, RoomType.Workshop });
                    break;

                case LandId.BesiegedHall:
                    plan.Goal = Goal.HoldOut;
                    plan.GoalAmount = 720;
                    plan.DigInAfter = 1f;
                    plan.FirstRaidDelay = 75f;
                    plan.RaidInterval *= 0.6f;
                    plan.WarBehind = 0;
                    plan.RaidsBeforeLord = 5;
                    plan.ExtraGold = 125;
                    plan.Known.AddRange(new[] { Topic.Workshop, Topic.IronDoor });
                    plan.Company.AddRange(new[] { New(CreatureKind.Beetle), New(CreatureKind.Beetle), New(CreatureKind.Tinker) });
                    plan.Banned.Add(RoomType.TrainingRoom);
                    break;

                case LandId.GraniteMarch:
                    Led(plan, HeroKind.Breaker, 5);
                    plan.Ridges = 9;
                    plan.Known.Add(Topic.TrainingRoom);
                    break;

                case LandId.RestlessHeart:
                    plan.Width = plan.Depth = 48;
                    plan.Goal = Goal.MoveHeart;
                    plan.GoalAmount = 100;
                    plan.RaidsBeforeLord = 5;
                    plan.Ruins = 3;
                    plan.LavaPools = 2;
                    break;

                case LandId.PaleFen:
                    Led(plan, HeroKind.Huntress, 5);
                    plan.Width = plan.Depth = 44;
                    plan.Lakes = 6;
                    break;

                case LandId.SilentPortal:
                    plan.Goal = Goal.HoardGold;
                    plan.GoalAmount = 1800;
                    plan.NoPortal = true;
                    plan.Prisoners = true;
                    plan.Ruins = 6;
                    plan.WarBehind = 1;
                    plan.HeroStrength *= 0.8f;
                    plan.ExtraGold = 125;
                    plan.Company.AddRange(new[] { New(CreatureKind.Beetle), New(CreatureKind.Troll), New(CreatureKind.Bones), New(CreatureKind.Scribe) });
                    break;

                case LandId.DrownedStair:
                    plan.Width = plan.Depth = 44;
                    plan.Goal = Goal.Scholar;
                    plan.GoalAmount = Research.All.Length;
                    plan.BookFactor = 0.35f;
                    plan.WarBehind = 1;
                    plan.Lakes = 9;
                    plan.Ruins = 4;
                    plan.DigInAfter = 420f;
                    plan.RaidsBeforeLord = 5;
                    break;

                case LandId.CrownMint:
                    Led(plan, HeroKind.Paymaster, 6);
                    plan.PaydayInterval = 45f;
                    plan.GoldChance *= 1.6f;
                    plan.WarBehind = 3;
                    break;

                case LandId.AshArena:
                    plan.Goal = Goal.Champions;
                    plan.GoalAmount = 4;
                    plan.MaxCreatures = 5;
                    plan.DigInAfter = 180f;
                    plan.LavaPools = 6;
                    plan.WarBehind = 2;
                    plan.Known.Add(Topic.TrainingRoom);
                    break;

                case LandId.MarshalsHill:
                    Led(plan, HeroKind.Lord, 8);
                    plan.Width = plan.Depth = 56;
                    plan.Council = true;
                    plan.WarBehind = 3;
                    plan.Lakes = 3;
                    plan.LavaPools = 3;
                    plan.Ridges = 5;
                    plan.Ruins = 6;
                    plan.Caches = 6;
                    plan.Imps = 7;
                    break;
            }

            // Not where the first steps are learnt, nor under siege, nor where nobody can be replaced.
            plan.Outings = id != LandId.FirstDig && id != LandId.BesiegedHall && id != LandId.SilentPortal;
            return Challenge.Soften(plan);
        }

        static void Led(MapPlan plan, HeroKind commander, int after)
        {
            plan.Boss = commander;
            plan.Storms = false;
            plan.RaidsBeforeLord = after;
        }

        static Follower New(CreatureKind kind) => new Follower { Kind = kind, Soul = null };
    }
}
