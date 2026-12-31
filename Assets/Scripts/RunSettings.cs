using UnityEngine;

namespace DK
{
    /// <summary>
    /// What the next run is played on. Static because a run starts by reloading the scene, and
    /// this is the one thing that has to survive that.
    /// </summary>
    public static class RunSettings
    {
        /// <summary>The map every run used before maps were random. Kept as the title backdrop.</summary>
        public const int ClassicSeed = 1337;

        public static Difficulty Difficulty = Difficulty.Keeper;
        public static MapKind Map = MapKind.Hollow;
        public static int Seed = ClassicSeed;

        /// <summary>What the next single map is played under.</summary>
        public static bool Endless;
        public static readonly System.Collections.Generic.List<Burden> Burdens = new System.Collections.Generic.List<Burden>();

        /// <summary>The daily map to play instead of all of the above, or 0.</summary>
        public static int Day;

        /// <summary>False on the first load, when the title screen should be up.</summary>
        public static bool Started;

        /// <summary>A run to go on with, taken once by whoever builds the next scene.</summary>
        public static GameState Loaded;

        /// <summary>The land being played, when it is one of the campaign's.</summary>
        public static LandId Land;

        /// <summary>Set to have the map of the world up as soon as the scene is.</summary>
        public static bool OpenWorld;

        /// <summary>Whether a save still leads anywhere: a land that is won, or of another campaign, does not.</summary>
        public static bool Counts(GameState state) =>
            state.Map.Land == LandId.None ||
            Campaign != null && Campaign.Data.Seed == state.Map.Campaign && Campaign.CanEnter(state.Map.Land);

        static Campaign _campaign;

        /// <summary>The one campaign there is, or null. Kept here too, for a browser that keeps nothing.</summary>
        public static Campaign Campaign
        {
            get => _campaign ??= Campaign.Load();
            set => _campaign = value;
        }

        /// <summary>Whether the map of the world is made of candy, as every land of a gentle campaign is.</summary>
        public static bool SweetWorld => Sweet || Campaign != null && Campaign.Data.Difficulty == Difficulty.Gentle;

        static Records _records;

        /// <summary>The book of what has been done so far, for as long as the browser keeps it.</summary>
        public static Records Records => _records ??= Records.Load();

        static Fugitives _fugitives;

        /// <summary>Whoever has got away so far, and will be found in the castle.</summary>
        public static Fugitives Fugitives => _fugitives ??= Fugitives.Load();

        static MapPlan Single()
        {
            var plan = MapCatalog.Make(Map, Difficulty, Seed, Endless, Burdens);
            Fugitives.Man(plan);
            return plan;
        }

        public static GameState TakeState()
        {
            var state = Loaded;
            Loaded = null;
            if (state != null || !Started) (Land, Day) = (LandId.None, 0);
            if (state == null)
                // Behind the title it is always the same quiet corner of the smallest map.
                return new GameState(Started && Day > 0 ? MapCatalog.Daily(Day) : Started ? Single() : MapCatalog.Make(MapKind.Hollow, Difficulty.Keeper, ClassicSeed));

            // So that playing it again means this one.
            Started = true;
            Land = state.Map.Land;
            Day = state.Map.Day;
            // The day and the campaign bring their own rules, and leave alone what was chosen for single maps.
            if (Day > 0 || Land != LandId.None) return state;

            (Map, Difficulty, Seed, Endless) = (state.Map.Kind, state.Map.Difficulty, state.Map.Seed, state.Map.Endless);
            Burdens.Clear();
            Burdens.AddRange(state.Map.Burdens);
            return state;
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

        const string SweetKey = "dk.sweet";

        /// <summary>Whether the candy look was asked for on any level. The easiest one has it anyway.</summary>
        public static bool Sweet
        {
            get => PlayerPrefs.GetInt(SweetKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(SweetKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static void NewMap() => Seed = Random.Range(1, 1000000);
    }
}
