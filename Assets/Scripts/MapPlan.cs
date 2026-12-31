using System;
using System.Collections.Generic;
using static DK.Lang;

namespace DK
{
    public enum Difficulty
    {
        Lazy,
        Keeper,
        Overlord,

        /// <summary>For children: see <see cref="MapPlan.Gentle"/>. Last, because the numbers are in saves.</summary>
        Gentle,
    }

    public enum MapKind
    {
        Hollow,
        Drowned,
        Miser,
        Cinder,
        Thrones,
        Fortress,
    }

    public enum Goal
    {
        /// <summary>Outlive the raids and kill whoever leads the last of them: <see cref="MapPlan.Boss"/>.</summary>
        SlayMarshal,

        /// <summary>Have so much gold in the vaults at one moment, or kill the Marshal after all.</summary>
        HoardGold,

        // The rest belong to the campaign. Each counts something up to MapPlan.GoalAmount.

        /// <summary>Have so many creatures at once.</summary>
        Garrison,

        /// <summary>Kill so many heroes.</summary>
        SlayHeroes,

        /// <summary>Break into so many buried chambers.</summary>
        Unearth,

        /// <summary>Still be there after so many seconds.</summary>
        HoldOut,

        /// <summary>Carry the heart to another place. Counts the way in hundredths.</summary>
        MoveHeart,

        /// <summary>Know so many things.</summary>
        Scholar,

        /// <summary>Have so many creatures of <see cref="MapPlan.ChampionLevel"/>.</summary>
        Champions,

        /// <summary>Break the other keeper's heart. Counts the damage in hundredths.</summary>
        Conquer,

        /// <summary>Nothing to reach. See <see cref="MapPlan.Endless"/>.</summary>
        Endure,

        /// <summary>Break the bell of the castle. Counts the damage in hundredths.</summary>
        Silence,
    }

    /// <summary>A creature that comes along from the land before.</summary>
    [Serializable]
    public class Follower
    {
        public CreatureKind Kind;

        /// <summary>What a turncoat used to be.</summary>
        public HeroKind Was;
        public int Level;
        public Soul Soul = new Soul();
    }

    /// <summary>What a difficulty changes, whatever the map.</summary>
    public static class Challenge
    {
        /// <summary>From the easiest up, the way they are offered.</summary>
        public static readonly Difficulty[] All = { Difficulty.Gentle, Difficulty.Lazy, Difficulty.Keeper, Difficulty.Overlord };

        /// <summary>The last word on a map for the easiest level, whatever the map itself asked for.</summary>
        public static MapPlan Soften(MapPlan plan)
        {
            if (plan.Difficulty != Difficulty.Gentle) return plan;

            plan.Gentle = true;
            plan.Incidents = false;
            plan.MaxHeroes = 4;
            if (!plan.Council) plan.RaidsBeforeLord = Math.Min(plan.RaidsBeforeLord, 5);
            plan.RivalGarrison = Math.Min(plan.RivalGarrison, 4);
            plan.RivalTruce = Math.Max(plan.RivalTruce, 1200f);
            return plan;
        }

        public struct Entry
        {
            public string Name;
            public string Blurb;
            public float FirstRaidDelay;
            public float RaidInterval;

            /// <summary>Multiplies the health of everything that comes through the gate.</summary>
            public float HeroStrength;
            public float GoldChance;
        }

        public static Entry Get(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Gentle:
                    return new Entry
                    {
                        Name = T("Sugar Kingdom", "Cukrowa Kraina"),
                        Blurb = T("For children: all candy, and nobody can lose", "Dla dzieci: wszystko z cukru i nie da się przegrać"),
                        FirstRaidDelay = 150f,
                        RaidInterval = 180f,
                        HeroStrength = 0.5f,
                        GoldChance = 0.15f,
                    };

                case Difficulty.Lazy:
                    return new Entry
                    {
                        Name = T("Slothful", "Leniwy"),
                        Blurb = T("Rich seams, late raids, frail heroes", "Bogate żyły, późne najazdy i wątli bohaterowie"),
                        FirstRaidDelay = 90f,
                        RaidInterval = 150f,
                        HeroStrength = 0.75f,
                        GoldChance = 0.13f,
                    };

                case Difficulty.Overlord:
                    return new Entry
                    {
                        Name = T("Merciless", "Bezlitosny"),
                        Blurb = T("Thin seams, and heroes who do not wait", "Ubogie żyły i bohaterowie, którzy nie każą na siebie czekać"),
                        FirstRaidDelay = 45f,
                        RaidInterval = 100f,
                        HeroStrength = 1.25f,
                        GoldChance = 0.085f,
                    };

                default:
                    // The figures the game was balanced on.
                    return new Entry
                    {
                        Name = T("Wicked", "Nikczemny"),
                        Blurb = T("The dungeon as it was meant to be run", "Loch taki, jaki powinien być"),
                        FirstRaidDelay = 60f,
                        RaidInterval = 120f,
                        HeroStrength = 1f,
                        GoldChance = 0.10f,
                    };
            }
        }
    }

    /// <summary>
    /// A map, described: how big, what lies in the rock, who comes and how often, what may be
    /// built and what counts as winning. <see cref="MapMaker"/> turns it into ground and
    /// <see cref="Dungeon"/> hands the rest to the rules, so a new map is a new one of these.
    /// It travels inside the save, because a run has to go on by the rules it started with.
    /// </summary>
    [Serializable]
    public class MapPlan
    {
        public MapKind Kind;
        public Difficulty Difficulty = Difficulty.Keeper;
        public int Seed = 1337;

        public int Width = 32, Depth = 32;
        public int StartingChamber = 2;
        public float GoldChance = 0.10f;

        public int Caches = 3, CacheGold = 120;

        /// <summary>How many of each, and roughly how many tiles one takes up.</summary>
        public int Lakes, LakeSize = 26;
        public int LavaPools, LavaSize = 18;
        public int Ridges, RidgeSize = 16;

        /// <summary>Chambers somebody else dug, sealed since. What is in one is not known until it is opened.</summary>
        public int Ruins;

        public int Imps = 6;
        public int MaxCreatures = 12;
        public float SpawnInterval = 20f, PaydayInterval = 90f;

        public int MaxHeroes = 10;
        public int RaidsBeforeLord = 10;
        public float FirstRaidDelay = 60f, RaidInterval = 120f, HeroStrength = 1f;

        /// <summary>When the heroes dig their own way in if nobody has opened the gate for them. 0 is never.</summary>
        public float DigInAfter;

        public Goal Goal = Goal.SlayMarshal;
        public int GoalAmount;

        /// <summary>Rooms that cannot be built here. No workshop means no doors and no traps either.</summary>
        public List<RoomType> Banned = new List<RoomType>();

        /// <summary>Whether merchants, traitors and falling roofs turn up.</summary>
        public bool Incidents = true;

        /// <summary>Whether parties can be sent up through the hero gate. Off unless a map says so, which leaves old saves as they were.</summary>
        public bool Outings;

        /// <summary>Another keeper on the same map, who starts with what the player starts with.</summary>
        public bool Rival;

        /// <summary>How many creatures it keeps, and for how many seconds it leaves the player alone.</summary>
        public int RivalGarrison = 9;
        public float RivalTruce = 600f;

        /// <summary>
        /// The heroes have a castle on the map, and their gate is inside it. The keeper calls the
        /// garrison together for nothing here, because there is no other way to take one.
        /// </summary>
        public bool Castle;

        /// <summary>How many of them keep it, and how much their bell withstands.</summary>
        public int Guards = 8, BellHealth = 1500;

        /// <summary>Multiplies their health, on top of what the difficulty does: these are not tired from the road.</summary>
        public float GuardStrength = 1.6f;

        /// <summary>Who takes the first posts: heroes who have got away from this keeper before. See <see cref="Fugitives"/>.</summary>
        public List<HeroRecord> Defenders = new List<HeroRecord>();

        /// <summary>
        /// The raids never stop and never stop growing, so the only question is how many of them
        /// the heart will outlive.
        /// </summary>
        public bool Endless;

        /// <summary>
        /// Nothing can be lost for good: the heart gives way no further than its last point and
        /// grows back, the player's creatures go to bed instead of dying, and they want no wages
        /// and never lose their temper. The other keeper's people live by the ordinary rules.
        /// </summary>
        public bool Gentle;

        /// <summary>What the keeper took on of their own accord. The figures already reckon with it.</summary>
        public List<Burden> Burdens = new List<Burden>();

        /// <summary>Which daily map this is, or 0. See <see cref="Records.DayOf"/>.</summary>
        public int Day;

        // ---------------------------------------------------------------- what only the campaign uses

        /// <summary>Which land of which campaign this is. <see cref="LandId.None"/> is a map played for itself.</summary>
        public LandId Land;
        public int Campaign;

        /// <summary>What the keeper brought from the lands before. The figures below already reckon with it.</summary>
        public List<Upgrade> Upgrades = new List<Upgrade>();

        /// <summary>Who leads the last raid.</summary>
        public HeroKind Boss = HeroKind.Lord;

        /// <summary>Nobody leads the last raid: from then on every one of them goes for the heart instead of the vault.</summary>
        public bool Storms;

        /// <summary>The other commanders lead raids of their own on the way to the last one.</summary>
        public bool Council;

        /// <summary>How far into the war the first raid here is, in raids. Later ones are larger and tougher.</summary>
        public int WarBehind;

        /// <summary>No torches: short sight, and creatures only notice heroes who are near them or near a light.</summary>
        public bool Dark;

        /// <summary>Breaking into a chamber brings the next raid down at once, and nothing counts as won while anybody is still inside.</summary>
        public bool Loud;

        /// <summary>What every hero has on him when he dies.</summary>
        public int Purse;

        public bool NoPortal, NoGems;

        /// <summary>Every ruin has a prisoner in it, for a land where nobody else comes.</summary>
        public bool Prisoners;

        public const int ChampionLevel = 3;

        /// <summary>What the library knows before anybody has read a word.</summary>
        public List<Topic> Known = new List<Topic>();

        /// <summary>Who is there from the start.</summary>
        public List<Follower> Company = new List<Follower>();

        /// <summary>On top of what every dungeon starts with.</summary>
        public int ExtraGold;
        public int HeartHealth = DungeonHeart.DefaultHealth;
        public float WageFactor = 1f, MendFactor = 1f, TrapFactor = 1f, BookFactor = 1f;

        public string Name => Land != LandId.None ? Lands.Get(Land).Name
            : Day > 0 ? T("Daily map: ", "Mapa dnia: ") + MapCatalog.NameOf(Kind)
            : MapCatalog.NameOf(Kind) + (Endless ? T(", without end", ", bez końca") : "");

        public string GoalText
        {
            get
            {
                string boss = HeroCatalog.NameOf(Boss);
                switch (Goal)
                {
                    case Goal.HoardGold:
                        return Storms
                            ? T($"Have {GoalAmount} gold in your vaults at once", $"Zgromadź w skarbcu {GoalAmount} sztuk złota")
                            : T($"Have {GoalAmount} gold in your vaults at once, or slay the High Marshal", $"Zgromadź w skarbcu {GoalAmount} sztuk złota albo pokonaj Wielkiego Marszałka");
                    case Goal.Garrison: return T($"House {GoalAmount} creatures at once", $"Zbierz w lochu załogę liczącą {GoalAmount} stworów");
                    case Goal.SlayHeroes: return T($"Slay {GoalAmount} heroes", $"Pokonaj bohaterów w liczbie {GoalAmount}");
                    case Goal.Unearth: return T($"Break into {GoalAmount} buried chambers", $"Odkop w ciemności zasypane komnaty w liczbie {GoalAmount}");
                    case Goal.HoldOut: return T($"Hold out for {GoalAmount / 60} minutes", $"Utrzymaj się przez {GoalAmount / 60} minut");
                    case Goal.MoveHeart: return T("Carry the heart to its new chamber", "Przenieś serce lochu do nowej komnaty");
                    case Goal.Scholar: return T($"Work out {GoalAmount} subjects in the library", $"Opracuj w bibliotece zagadnienia w liczbie {GoalAmount}");
                    case Goal.Champions: return T($"Train {GoalAmount} creatures to level {ChampionLevel}", $"Wyszkol na poziom {ChampionLevel} stwory w liczbie {GoalAmount}");
                    case Goal.Endure: return T("Outlive as many raids as you can", "Przetrwaj jak najwięcej najazdów");
                    case Goal.Conquer: return T("Break the other keeper's heart", "Zniszcz serce lochu, w którym rządzi rywal");
                    case Goal.Silence: return T("Break the bell of the castle", "Rozbij dzwon w twierdzy bohaterów");
                    default:
                        return Boss == HeroKind.Lord
                            ? T("Survive the raids and slay the High Marshal", "Przetrwaj najazdy i pokonaj Wielkiego Marszałka")
                            : T($"Survive the raids and end this commander: {boss}", $"Przetrwaj najazdy i rozpraw się z dowództwem: {boss}");
                }
            }
        }
    }

    /// <summary>The maps there are to choose from.</summary>
    public static class MapCatalog
    {
        public static readonly MapKind[] All = (MapKind[])Enum.GetValues(typeof(MapKind));

        public static string NameOf(MapKind kind)
        {
            switch (kind)
            {
                case MapKind.Drowned: return T("The Drowned Halls", "Zatopione Komnaty");
                case MapKind.Miser: return T("The Miser's Dig", "Wyrobisko Skąpca");
                case MapKind.Cinder: return T("Cinder Deep", "Żarowa Otchłań");
                case MapKind.Thrones: return T("Two Thrones", "Dwa Trony");
                case MapKind.Fortress: return T("The Fortress", "Twierdza");
                default: return T("The Hollow", "Jaskinia");
            }
        }

        public static string BlurbOf(MapKind kind)
        {
            switch (kind)
            {
                case MapKind.Drowned:
                    return T("Lakes to bridge or to hide behind, and chambers somebody left in a hurry",
                             "Jeziora, które można przeciąć mostem albo zostawić jako fosę, a za nimi komnaty porzucone w pośpiechu");
                case MapKind.Miser:
                    return T("No workshop and no guard posts. Fill the vault before it is emptied for you",
                             "Nie ma tu warsztatu ani posterunków, a skarbiec trzeba zapełnić, zanim ktoś Ci go opróżni");
                case MapKind.Cinder:
                    return T("The largest map: lava, bare granite and a long way to anything",
                             "Największa z map: lawa, lity granit i do wszystkiego daleko");
                case MapKind.Thrones:
                    return T("Another keeper digs in the same rock, and wants all of it",
                             "W tej samej skale kopie jeszcze ktoś, komu Twój loch przeszkadza");
                case MapKind.Fortress:
                    return T("This time the castle is theirs. Break the gate, dig under the wall or bridge the flooded hall",
                             "Tym razem to Ty atakujesz: zamku można dobyć bramą, podkopem albo mostem przez zalane lochy");
                default:
                    return T("A small dig in plain rock, and the best place to learn",
                             "Niewielki loch w zwykłej skale, w którym najłatwiej się wszystkiego nauczyć");
            }
        }

        /// <summary>Where there is an enemy to beat, there is no time to wait for others.</summary>
        public static bool CanBeEndless(MapKind kind) => kind != MapKind.Thrones && kind != MapKind.Fortress;

        /// <summary>
        /// The map everybody plays on that day: the same rock, the same two burdens and the same
        /// raids, worked out from the date alone, so nobody has to be asked for it.
        /// </summary>
        public static MapPlan Daily(int day)
        {
            var dice = new Dice(day * 31 + 7);
            var maps = Array.FindAll(All, CanBeEndless);
            var kind = maps[dice.Next(maps.Length)];
            int first = dice.Next(Burdens.All.Length), second = (first + 1 + dice.Next(Burdens.All.Length - 1)) % Burdens.All.Length;
            var plan = Make(kind, Difficulty.Keeper, 1 + dice.Next(999999), true, new[] { Burdens.All[first], Burdens.All[second] });
            plan.Day = day;
            // Everybody's day has to go by the same rules, also for those who have not found the way up yet.
            plan.Outings = false;
            return plan;
        }

        public static MapPlan Make(MapKind kind, Difficulty difficulty, int seed, bool endless, IEnumerable<Burden> burdens)
        {
            var plan = Make(kind, difficulty, seed);
            foreach (var burden in burdens) Burdens.Put(burden, plan);
            // Nobody loses a gentle one either, so without a last raid it would never be over.
            if (!endless || plan.Gentle || !CanBeEndless(kind)) return plan;

            plan.Endless = true;
            plan.Goal = Goal.Endure;
            plan.GoalAmount = 0;
            // A gate nobody opens would be a run nobody loses.
            if (plan.DigInAfter <= 0f) plan.DigInAfter = SecondsToOpenGate;
            return plan;
        }

        const float SecondsToOpenGate = 480f;

        public static MapPlan Make(MapKind kind, Difficulty difficulty, int seed)
        {
            var hard = Challenge.Get(difficulty);
            var plan = new MapPlan
            {
                Kind = kind,
                Difficulty = difficulty,
                Seed = seed,
                GoldChance = hard.GoldChance,
                FirstRaidDelay = hard.FirstRaidDelay,
                RaidInterval = hard.RaidInterval,
                HeroStrength = hard.HeroStrength,
                Outings = kind != MapKind.Thrones && kind != MapKind.Fortress,
            };

            switch (kind)
            {
                case MapKind.Drowned:
                    plan.Width = plan.Depth = 48;
                    plan.Lakes = 5;
                    plan.Ridges = 3;
                    plan.Ruins = 4;
                    plan.Caches = 5;
                    plan.Imps = 7;
                    break;

                case MapKind.Miser:
                    plan.Width = plan.Depth = 40;
                    plan.Ridges = 5;
                    plan.LavaPools = 2;
                    plan.Ruins = 3;
                    plan.Caches = 6;
                    plan.Goal = Goal.HoardGold;
                    plan.GoalAmount = 3000;
                    // Or the gate would simply never be opened.
                    plan.DigInAfter = 360f;
                    plan.Banned.Add(RoomType.Workshop);
                    plan.Banned.Add(RoomType.GuardPost);
                    break;

                case MapKind.Cinder:
                    plan.Width = plan.Depth = 64;
                    plan.Lakes = 3;
                    plan.LavaPools = 8;
                    plan.Ridges = 9;
                    plan.Ruins = 7;
                    plan.Caches = 8;
                    plan.Imps = 8;
                    break;

                case MapKind.Thrones:
                    plan.Width = plan.Depth = 60;
                    plan.Rival = true;
                    plan.RivalGarrison = difficulty == Difficulty.Lazy ? 6 : difficulty == Difficulty.Keeper ? 8 : 11;
                    plan.RivalTruce = difficulty == Difficulty.Lazy ? 840f : difficulty == Difficulty.Keeper ? 600f : 420f;
                    plan.Lakes = 3;
                    plan.Ridges = 5;
                    plan.Ruins = 4;
                    plan.Caches = 5;
                    // Two mouths to feed out of one mountain.
                    plan.GoldChance += 0.03f;
                    plan.Goal = Goal.Conquer;
                    plan.GoalAmount = 100;
                    plan.HeartHealth = 1200;
                    // The land above is a nuisance here and not the enemy: late, slow and with nobody at its head.
                    plan.DigInAfter = 900f;
                    plan.RaidInterval *= 1.5f;
                    plan.Storms = true;
                    // There is no winning here without calling the garrison out.
                    plan.Known.Add(Topic.Rally);
                    break;

                case MapKind.Fortress:
                    plan.Width = plan.Depth = 64;
                    plan.Castle = true;
                    plan.Guards = difficulty == Difficulty.Gentle ? 5 : difficulty == Difficulty.Lazy ? 9 : 12;
                    plan.Lakes = 2;
                    plan.Ridges = 5;
                    plan.Ruins = 3;
                    plan.Caches = 5;
                    plan.GoldChance += 0.02f;
                    plan.Goal = Goal.Silence;
                    plan.GoalAmount = 100;
                    plan.HeartHealth = 800;
                    // What comes out of the castle comes for the heart, and comes at last whether the way there has been dug or not.
                    plan.RaidsBeforeLord = 0;
                    plan.Storms = true;
                    plan.WarBehind = 3;
                    plan.DigInAfter = 600f;
                    plan.FirstRaidDelay += 180f;
                    plan.RaidInterval *= 2f;
                    // A traitor at the gate or a merchant in the middle of a siege would only be in the way.
                    plan.Incidents = false;
                    plan.Known.Add(Topic.Rally);
                    break;
            }

            return Challenge.Soften(plan);
        }
    }
}
