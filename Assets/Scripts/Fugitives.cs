using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    [Serializable]
    public class FugitivesData
    {
        /// <summary>Whoever got away last comes first.</summary>
        public List<HeroRecord> Known = new List<HeroRecord>();
    }

    /// <summary>
    /// Heroes who have got out of one of the keeper's dungeons alive, whichever that was. It is
    /// they who keep the castle, until somebody beats them there. Kept apart from the saves like
    /// the <see cref="Records"/>, because it goes from one run to another.
    /// </summary>
    public class Fugitives
    {
        const string Key = "dk.fugitives";

        /// <summary>Those before them have found something better to do.</summary>
        public const int Remembered = 12;

        /// <summary>How many of them there are in a castle at most. The other posts belong to strangers.</summary>
        public const int InCastle = 4;

        public readonly FugitivesData Data;

        public Fugitives(FugitivesData data = null) => Data = data ?? new FugitivesData();

        /// <summary>Enters who is still out there after a run, and strikes off who was beaten in the castle.</summary>
        public void Settle(GameState state)
        {
            var heroes = state.Heroes;
            // Where nobody dies they have only been put to bed, and are back at their posts next time.
            if (state.Map.Castle && !state.Map.Gentle)
                foreach (var who in state.Map.Defenders)
                    if (!heroes.All.Exists(h => h.OnGuard && h.Health > 0 && h.Record.Name == who.Name)) Data.Known.RemoveAll(k => k.Name == who.Name);

            foreach (var who in heroes.Chronicle.Waiting) Enter(who);
            if (heroes.HasNextWave) foreach (var who in heroes.NextWave.Members) Enter(who);
            if (heroes.HasWaveAfter) foreach (var who in heroes.WaveAfter.Members) Enter(who);
            foreach (var hero in heroes.All) if (hero.Health > 0 && !hero.OnGuard) Enter(hero.Record);

            if (Data.Known.Count > Remembered) Data.Known.RemoveRange(Remembered, Data.Known.Count - Remembered);
        }

        void Enter(HeroRecord who)
        {
            if (!Serves(who)) return;

            Data.Known.RemoveAll(k => k.Name == who.Name);
            Data.Known.Insert(0, Copy(who));
        }

        /// <summary>A level is what they get for getting away. Thieves are no good at a gate, and commanders have an army to see to.</summary>
        static bool Serves(HeroRecord who) => who.Level > 0 && !HeroCatalog.Commands(who.Kind) && HeroCatalog.Get(who.Kind).FightsBack;

        /// <summary>Gives a castle its first defenders. On any other map there is nothing for them to do.</summary>
        public void Man(MapPlan plan)
        {
            if (!plan.Castle) return;

            plan.Defenders.Clear();
            for (int i = 0; i < Data.Known.Count && i < InCastle; i++) plan.Defenders.Add(Copy(Data.Known[i]));
        }

        // What happens to them in a run is not in the book before the run is over.
        static HeroRecord Copy(HeroRecord who) => JsonUtility.FromJson<HeroRecord>(JsonUtility.ToJson(who));

        // ---------------------------------------------------------------- keeping it

        public static string Write(FugitivesData data) => JsonUtility.ToJson(data);

        /// <summary>What is in the text, or an empty book when it cannot be read.</summary>
        public static Fugitives Read(string text)
        {
            try
            {
                var data = string.IsNullOrEmpty(text) ? null : JsonUtility.FromJson<FugitivesData>(text);
                if (data == null) return new Fugitives();

                data.Known.RemoveAll(k => !Enum.IsDefined(typeof(HeroKind), k.Kind) || !Enum.IsDefined(typeof(CreatureKind), k.Past) ||
                                          !Enum.IsDefined(typeof(CreatureKind), k.GrudgeKind) || !Enum.IsDefined(typeof(Trait), k.PastSoul.Trait) ||
                                          k.Level > HeroChronicle.MaxLevel || string.IsNullOrEmpty(k.Name) || !Serves(k));
                return new Fugitives(data);
            }
            catch (Exception)
            {
                return new Fugitives();
            }
        }

        public static Fugitives Load() => Read(PlayerPrefs.GetString(Key, ""));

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
