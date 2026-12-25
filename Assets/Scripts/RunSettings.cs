using UnityEngine;
using static DK.Lang;

namespace DK
{
    public enum Difficulty
    {
        Lazy,
        Keeper,
        Overlord,
    }

    /// <summary>
    /// What the next run is played on. Static because a run starts by reloading the scene, and
    /// this is the one thing that has to survive that.
    /// </summary>
    public static class RunSettings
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

        /// <summary>The map every run used before maps were random. Kept as the title backdrop.</summary>
        public const int ClassicSeed = 1337;

        public static Difficulty Difficulty = Difficulty.Keeper;
        public static int Seed = ClassicSeed;

        /// <summary>False on the first load, when the title screen should be up.</summary>
        public static bool Started;

        public static Entry Current => Get(Difficulty);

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

        const string LanguageKey = "dk.polish";

        /// <summary>What was chosen last, or what the player's browser speaks.</summary>
        public static void LoadLanguage() =>
            Lang.Polish = PlayerPrefs.GetInt(LanguageKey, Application.systemLanguage == SystemLanguage.Polish ? 1 : 0) == 1;

        /// <summary>Takes hold when the scene is next loaded, like everything else here.</summary>
        public static void ChooseLanguage(bool polish)
        {
            PlayerPrefs.SetInt(LanguageKey, polish ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static void NewMap() => Seed = Random.Range(1, 1000000);
    }
}
