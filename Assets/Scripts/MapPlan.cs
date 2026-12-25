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
    }

    public enum MapKind
    {
        Hollow,
        Drowned,
        Miser,
        Cinder,
    }

    public enum Goal
    {
        /// <summary>Outlive the raids and kill the High Marshal.</summary>
        SlayMarshal,

        /// <summary>Have so much gold in the vaults at one moment, or kill the Marshal after all.</summary>
        HoardGold,
    }

    /// <summary>What a difficulty changes, whatever the map.</summary>
    public static class Challenge
    {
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

        public string GoalText => Goal == Goal.HoardGold
            ? T($"Have {GoalAmount} gold in your vaults at once, or slay the High Marshal", $"Zgromadź w skarbcu {GoalAmount} sztuk złota albo pokonaj Wielkiego Marszałka")
            : T("Survive the raids and slay the High Marshal", "Przetrwaj najazdy i pokonaj Wielkiego Marszałka");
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
                             "Bez warsztatu i posterunków. Zapełnij skarbiec, zanim ktoś ci go opróżni");
                case MapKind.Cinder:
                    return T("The largest map: lava, bare granite and a long way to anything",
                             "Największa z map: lawa, lity granit i do wszystkiego daleko");
                default:
                    return T("A small dig in plain rock, and the best place to learn",
                             "Niewielki loch w zwykłej skale, w którym najłatwiej się wszystkiego nauczyć");
            }
        }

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
            }

            return plan;
        }
    }
}
