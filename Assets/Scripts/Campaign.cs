using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>What a keeper takes out of a land and has from then on. The numbers go into saves.</summary>
    public enum Upgrade
    {
        Coffer,
        StoneHeart,
        MoreImps,
        OldBooks,
        FairWages,
        SoftBeds,
        LoudPortal,
        SharpTraps,
    }

    /// <summary>What there is to choose from after a land is won, until it is chosen.</summary>
    [Serializable]
    public class Spoils
    {
        public LandId Land;
        public List<Follower> Creatures = new List<Follower>();
        public List<Upgrade> Upgrades = new List<Upgrade>();
    }

    /// <summary>How far one campaign has got. Between lands this is all there is of it.</summary>
    [Serializable]
    public class CampaignData
    {
        public const int CurrentVersion = 1;

        public int Version = CurrentVersion;
        public int Seed;
        public Difficulty Difficulty = Difficulty.Keeper;

        /// <summary>One for every step taken, in order.</summary>
        public List<LandId> Won = new List<LandId>();
        public List<Upgrade> Upgrades = new List<Upgrade>();

        public bool HasCompanion;
        public Follower Companion = new Follower();

        /// <summary>Heroes who got away, on their way to the next land.</summary>
        public List<HeroRecord> Veterans = new List<HeroRecord>();

        public bool HasSpoils;
        public Spoils Spoils = new Spoils();
    }

    /// <summary>
    /// The way across the map of the world: seven steps, a choice of two lands on all but the
    /// first and the last. A land that is lost can be tried again, or left for the other one on
    /// the same step. One creature travels along at a time, and what was learned stays learned.
    /// </summary>
    public class Campaign
    {
        const string Key = "dk.campaign";
        const int LongestMemory = 8, UpgradesOffered = 3;

        public static readonly Upgrade[] AllUpgrades = (Upgrade[])Enum.GetValues(typeof(Upgrade));

        public readonly CampaignData Data;

        public Campaign(CampaignData data) => Data = data;

        public Campaign(Difficulty difficulty, int seed) : this(new CampaignData { Difficulty = difficulty, Seed = seed }) { }

        public int Step => Data.Won.Count;

        public bool IsOver => Step >= Lands.Steps;

        /// <summary>What was won and not yet chosen, or null.</summary>
        public Spoils Spoils => Data.HasSpoils ? Data.Spoils : null;

        public Follower Companion => Data.HasCompanion ? Data.Companion : null;

        public bool HasWon(LandId land) => Data.Won.Contains(land);

        /// <summary>Whether the way leads there next. Nobody goes on before the last land is settled up.</summary>
        public bool CanEnter(LandId land) => land != LandId.None && Spoils == null && !IsOver && Lands.StepOf(land) == Step;

        /// <summary>A new run in a land, with everything that has been earned so far.</summary>
        public GameState Enter(LandId land)
        {
            var plan = Lands.Plan(land, Data.Difficulty, Data.Seed);
            foreach (var upgrade in Data.Upgrades) Apply(upgrade, plan);
            plan.Upgrades.AddRange(Data.Upgrades);
            if (Data.HasCompanion) plan.Company.Insert(0, Copy(Data.Companion));

            var state = new GameState(plan);

            // They heard where the keeper went. Copies, because losing here must not make them any stronger there.
            foreach (var hero in Data.Veterans) state.Heroes.Chronicle.Waiting.Add(Copy(hero));
            return state;
        }

        /// <summary>Counts a land as won. False when it is not one this campaign was waiting for.</summary>
        public bool Conclude(GameState state)
        {
            var land = state.Map.Land;
            if (state.Result != Outcome.Won || state.Map.Campaign != Data.Seed || !CanEnter(land)) return false;

            Data.Won.Add(land);

            Data.Veterans.Clear();
            foreach (var hero in state.Heroes.Chronicle.Waiting) Data.Veterans.Add(Copy(hero));
            // Whoever has been announced for the next raid is no longer waiting, and no less alive.
            if (state.Heroes.HasNextWave)
                foreach (var hero in state.Heroes.NextWave.Members)
                    if (!hero.IsStranger && !HeroCatalog.Commands(hero.Kind)) Data.Veterans.Add(Copy(hero));
            foreach (var hero in state.Heroes.All)
                if (hero.HasRecord && hero.Health > 0 && !HeroCatalog.Commands(hero.Kind)) Data.Veterans.Add(Copy(hero.Record));
            if (Data.Veterans.Count > LongestMemory) Data.Veterans.RemoveRange(0, Data.Veterans.Count - LongestMemory);
            if (IsOver) return true;

            Data.HasSpoils = true;
            Data.Spoils = new Spoils { Land = land };
            foreach (var creature in state.Creatures.All)
                if (creature.Health > 0 && !creature.HasLeft && creature.HasSoul && creature.State != CreatureState.Leaving)
                    Data.Spoils.Creatures.Add(Copy(new Follower { Kind = creature.Kind, Was = creature.Was, Level = creature.Level, Soul = creature.Soul }));

            // Best first, and whoever has been along the longest is known by what they remember.
            Data.Spoils.Creatures.Sort((a, b) => a.Level != b.Level ? b.Level.CompareTo(a.Level) : b.Soul.Kills.CompareTo(a.Soul.Kills));

            var left = new List<Upgrade>(AllUpgrades);
            left.RemoveAll(Data.Upgrades.Contains);
            var dice = new Dice(Data.Seed ^ Step * 7919);
            while (left.Count > 0 && Data.Spoils.Upgrades.Count < UpgradesOffered)
            {
                int pick = dice.Next(left.Count);
                Data.Spoils.Upgrades.Add(left[pick]);
                left.RemoveAt(pick);
            }

            return true;
        }

        /// <summary>
        /// Settles up for a land. The creature is a place in the list, or -1 to go on alone;
        /// whoever came along so far stays behind either way.
        /// </summary>
        public bool Choose(int creature, Upgrade upgrade)
        {
            if (Spoils == null || creature >= Spoils.Creatures.Count || !Spoils.Upgrades.Contains(upgrade)) return false;

            Data.HasCompanion = creature >= 0;
            Data.Companion = creature >= 0 ? Spoils.Creatures[creature] : new Follower();
            Data.Upgrades.Add(upgrade);
            Data.HasSpoils = false;
            Data.Spoils = new Spoils();
            return true;
        }

        // ---------------------------------------------------------------- upgrades

        static void Apply(Upgrade upgrade, MapPlan plan)
        {
            switch (upgrade)
            {
                case Upgrade.Coffer: plan.ExtraGold += 150; break;
                case Upgrade.StoneHeart: plan.HeartHealth += 150; break;
                case Upgrade.MoreImps: plan.Imps += 2; break;
                case Upgrade.OldBooks: Learn(plan, 2); break;
                case Upgrade.FairWages: plan.WageFactor = 0.8f; break;
                case Upgrade.SoftBeds: plan.MendFactor = 1.5f; break;
                case Upgrade.LoudPortal: plan.SpawnInterval *= 0.7f; break;
                case Upgrade.SharpTraps: plan.TrapFactor = 1.3f; break;
            }
        }

        static void Learn(MapPlan plan, int count)
        {
            foreach (var topic in Research.All)
            {
                if (count == 0) return;
                if (plan.Known.Contains(topic) || Research.IsUseless(topic, plan.Banned)) continue;
                plan.Known.Add(topic);
                count--;
            }
        }

        public static string NameOf(Upgrade upgrade)
        {
            switch (upgrade)
            {
                case Upgrade.Coffer: return T("A full coffer", "Pełna szkatuła");
                case Upgrade.StoneHeart: return T("A heart of stone", "Kamienne serce");
                case Upgrade.MoreImps: return T("More hands", "Dodatkowe ręce");
                case Upgrade.OldBooks: return T("Old books", "Stare księgi");
                case Upgrade.FairWages: return T("A good name", "Dobre imię");
                case Upgrade.SoftBeds: return T("Soft beds", "Miękkie legowiska");
                case Upgrade.LoudPortal: return T("A loud portal", "Donośny portal");
                default: return T("Sharp traps", "Ostre pułapki");
            }
        }

        public static string BlurbOf(Upgrade upgrade)
        {
            switch (upgrade)
            {
                case Upgrade.Coffer: return T("150 more gold at the start of every land", "150 sztuk złota więcej na początku każdej krainy");
                case Upgrade.StoneHeart: return T("The heart can take 150 more damage", "Serce lochu wytrzymuje o 150 obrażeń więcej");
                case Upgrade.MoreImps: return T("Two more imps from the start", "Dwa chochliki więcej od samego początku");
                case Upgrade.OldBooks: return T("Two subjects of the library known from the start", "Dwa zagadnienia opracowane, zanim powstanie biblioteka");
                case Upgrade.FairWages: return T("Creatures work for a fifth less", "Stwory godzą się na płacę niższą o jedną piątą");
                case Upgrade.SoftBeds: return T("Wounds close half as fast again", "Rany goją się w legowiskach o połowę szybciej");
                case Upgrade.LoudPortal: return T("Creatures come through the portal sooner one after another", "Kolejne stwory wychodzą z portalu w krótszych odstępach");
                default: return T("Traps do a third more damage", "Pułapki ranią mocniej o blisko jedną trzecią");
            }
        }

        // ---------------------------------------------------------------- keeping it

        static V Copy<V>(V of) => JsonUtility.FromJson<V>(JsonUtility.ToJson(of));

        public static string Write(CampaignData data) => JsonUtility.ToJson(data);

        /// <summary>The campaign in a text, or null when it is not one that can be gone on with.</summary>
        public static Campaign Read(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;

            try
            {
                var data = JsonUtility.FromJson<CampaignData>(text);
                return data != null && IsSound(data) ? new Campaign(data) : null;
            }
            catch (Exception)
            {
                return null;
            }
        }

        static bool IsSound(CampaignData data)
        {
            bool Known<V>(V value) where V : struct, Enum => Enum.IsDefined(typeof(V), value);
            bool Lives(Follower who) => Known(who.Kind) && Known(who.Was) && who.Level >= 0 && who.Level <= CreatureCatalog.MaxLevel && Known(who.Soul.Trait);

            if (data.Version != CampaignData.CurrentVersion || !Known(data.Difficulty) || data.Won.Count > Lands.Steps) return false;
            for (int i = 0; i < data.Won.Count; i++)
                if (data.Won[i] == LandId.None || !Known(data.Won[i]) || Lands.StepOf(data.Won[i]) != i) return false;

            return data.Upgrades.TrueForAll(Known) && data.Spoils.Upgrades.TrueForAll(Known) &&
                   (!data.HasSpoils || data.Spoils.Upgrades.Count > 0) &&
                   Lives(data.Companion) && data.Spoils.Creatures.TrueForAll(Lives) && data.Veterans.TrueForAll(v => Known(v.Kind) && Known(v.Past) && Known(v.PastSoul.Trait));
        }

        public static Campaign Load() => Read(PlayerPrefs.GetString(Key, ""));

        /// <summary>False when there was nowhere to put it.</summary>
        public bool Save()
        {
            try
            {
                PlayerPrefs.SetString(Key, Write(Data));
                PlayerPrefs.Save();
                return true;
            }
            catch (PlayerPrefsException)
            {
                return false;
            }
        }
    }
}
