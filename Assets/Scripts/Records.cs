using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>Things worth doing once. New ones go at the end: the numbers are in what players have kept.</summary>
    public enum Feat
    {
        FirstWin,
        Unscathed,
        NobodyLost,
        Merciless,
        Burdened,
        Turncoats,
        Explorer,
        Dethroned,
        EveryMap,
        FifteenRaids,
        TwentyFiveRaids,
        FiveDays,
        Conqueror,
    }

    /// <summary>The best there has been on one map, played one way.</summary>
    [Serializable]
    public class Best
    {
        public MapKind Map;
        public bool Endless, Won;
        public int Fame, Raids;
        public float Seconds;

        /// <summary>The longest there has been, which need not be the one with the most fame.</summary>
        public int MostRaids;
    }

    [Serializable]
    public class RecordsData
    {
        public List<Best> Bests = new List<Best>();
        public List<Feat> Feats = new List<Feat>();

        /// <summary>The last daily map played to its end, what came of it, and how many there have been.</summary>
        public int Day, DayFame, DayRaids, DayMostRaids, DaysPlayed, DaysInRow;
    }

    /// <summary>What a run came to, for the page at the end of it.</summary>
    public class Verdict
    {
        public int Fame;

        /// <summary>What it had to beat, or 0.</summary>
        public int Before;
        public bool IsRecord => Fame > Before && !Late;

        /// <summary>A daily map finished after a newer one. It is not entered.</summary>
        public bool Late;
        public readonly List<Feat> NewFeats = new List<Feat>();
    }

    /// <summary>
    /// What is left of a run once it is over: fame, the best of each map and the feats. Kept
    /// apart from the saves, because it outlives all of them.
    /// </summary>
    public class Records
    {
        const string Key = "dk.records";

        public readonly RecordsData Data;

        public Records(RecordsData data = null) => Data = data ?? new RecordsData();

        // ---------------------------------------------------------------- the daily map

        /// <summary>Counted in UTC, so that it changes for everybody at the same moment.</summary>
        public static int DayOf(DateTime utc) => (int)(utc.Date - new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalDays + 1;

        public static int Today => DayOf(DateTime.UtcNow);

        // ---------------------------------------------------------------- fame

        public static int FameFactor(Difficulty difficulty, bool endless, IEnumerable<Burden> burdens)
        {
            int factor = difficulty == Difficulty.Gentle ? 25 : difficulty == Difficulty.Lazy ? 50 : difficulty == Difficulty.Keeper ? 100 : 150;
            foreach (var burden in burdens) factor += Burdens.WorthOf(burden);
            return factor;
        }

        /// <summary>
        /// Raids lived through count for most, then whoever was killed in them. The heart falls
        /// to the last raid, so that one was not lived through.
        /// </summary>
        public static int FameOf(GameState state)
        {
            var plan = state.Map;
            int raids = RaidsHeld(state), chambers = 0;
            foreach (var find in state.Finds) if (find.Opened && find.Radius > 0 && find.Kind != FindKind.Refuge) chambers++;

            // Where there is an end to get to, sitting on it is not worth anything.
            if (!plan.Endless) raids = Mathf.Min(raids, plan.RaidsBeforeLord + 1);
            // Whoever was let out of a cell was beaten once already, and will be again.
            int slain = Mathf.Max(0, state.Heroes.Repelled - state.Prison.Freed);
            if (!plan.Endless) slain = Mathf.Min(slain, 50);
            int fame = raids * 40 + slain * 10 + chambers * 30 + (state.Result == Outcome.Won ? 500 : 0);
            return fame * FameFactor(plan.Difficulty, plan.Endless, plan.Burdens) / 100;
        }

        public static int RaidsHeld(GameState state) =>
            Mathf.Max(0, state.Heroes.WavesSent - (state.Result == Outcome.Won || state.Heroes.All.Count == 0 && state.Result == Outcome.Playing ? 0 : 1));

        public Best BestOf(MapKind map, bool endless) => Data.Bests.Find(b => b.Map == map && b.Endless == endless);

        // ---------------------------------------------------------------- the end of a run

        /// <summary>Enters a finished run. The same one twice changes nothing the second time.</summary>
        public Verdict Settle(GameState state, bool campaignWon = false)
        {
            var plan = state.Map;
            var verdict = new Verdict { Fame = FameOf(state) };
            int raids = RaidsHeld(state);

            if (plan.Day > 0)
            {
                verdict.Before = plan.Day == Data.Day ? Data.DayFame : 0;
                verdict.Late = plan.Day < Data.Day;
                // One finished after midnight still counts, unless a newer one is in already.
                if (plan.Day > Data.Day)
                {
                    Data.DaysPlayed++;
                    Data.DaysInRow = plan.Day == Data.Day + 1 && Data.Day > 0 ? Data.DaysInRow + 1 : 1;
                    Data.Day = plan.Day;
                    Data.DayFame = verdict.Fame;
                    Data.DayRaids = Data.DayMostRaids = raids;
                }
                else if (!verdict.Late)
                {
                    Data.DayMostRaids = Mathf.Max(Data.DayMostRaids, raids);
                    if (verdict.IsRecord) (Data.DayFame, Data.DayRaids) = (verdict.Fame, raids);
                }
            }
            else if (plan.Land == LandId.None)
            {
                var best = BestOf(plan.Kind, plan.Endless);
                if (best == null) Data.Bests.Add(best = new Best { Map = plan.Kind, Endless = plan.Endless });
                verdict.Before = best.Fame;
                best.Won |= state.Result == Outcome.Won;
                best.MostRaids = Mathf.Max(best.MostRaids, raids);
                if (verdict.IsRecord) (best.Fame, best.Raids, best.Seconds) = (verdict.Fame, raids, state.Elapsed);
            }

            foreach (Feat feat in Enum.GetValues(typeof(Feat)))
            {
                if (Data.Feats.Contains(feat) || !Earned(feat, state, raids, campaignWon)) continue;
                Data.Feats.Add(feat);
                verdict.NewFeats.Add(feat);
            }

            return verdict;
        }

        bool Earned(Feat feat, GameState state, int raids, bool campaignWon)
        {
            var plan = state.Map;
            bool won = state.Result == Outcome.Won;
            switch (feat)
            {
                case Feat.FirstWin: return won;
                // Where nothing can be lost, having lost nothing is no feat.
                case Feat.Unscathed: return won && !plan.Gentle && state.Heart.Health >= state.Heart.MaxHealth;
                case Feat.NobodyLost: return won && !plan.Gentle && state.Creatures.Fallen + state.Creatures.Departed == 0 && state.Creatures.All.Count > 0;
                case Feat.Merciless: return won && plan.Difficulty == Difficulty.Overlord;
                case Feat.Burdened: return won && plan.Burdens.Count >= 3;
                case Feat.Turncoats: return state.Prison.Turned >= 3;
                case Feat.Explorer: return state.Finds.Exists(f => f.Radius > 0 && f.Kind != FindKind.Refuge) && state.Finds.TrueForAll(f => f.Opened || f.Radius == 0 || f.Kind == FindKind.Refuge);
                case Feat.Dethroned: return won && plan.Rival;
                case Feat.EveryMap: return Array.TrueForAll(MapCatalog.All, map => Data.Bests.Exists(b => b.Map == map && b.Won));
                case Feat.FifteenRaids: return plan.Endless && raids >= 15;
                case Feat.TwentyFiveRaids: return plan.Endless && raids >= 25;
                case Feat.FiveDays: return Data.DaysPlayed >= 5;
                default: return campaignWon;
            }
        }

        public static string NameOf(Feat feat)
        {
            switch (feat)
            {
                case Feat.FirstWin: return T("Keeper", "Prawdziwy władca");
                case Feat.Unscathed: return T("Not a scratch", "Bez jednej rysy");
                case Feat.NobodyLost: return T("Nobody left behind", "Wszyscy obecni");
                case Feat.Merciless: return T("No mercy asked", "Bez litości");
                case Feat.Burdened: return T("The hard way", "Pod górę");
                case Feat.Turncoats: return T("A persuasive jailer", "Dar przekonywania");
                case Feat.Explorer: return T("No stone unturned", "Do ostatniego kamienia");
                case Feat.Dethroned: return T("One throne", "Jeden tron");
                case Feat.EveryMap: return T("Lord of every dungeon", "Komplet lochów");
                case Feat.FifteenRaids: return T("A tough nut", "Twardy orzech");
                case Feat.TwentyFiveRaids: return T("The mountain stands", "Niewzruszona góra");
                case Feat.FiveDays: return T("Day after day", "Dzień za dniem");
                default: return T("The world above", "Świat na górze");
            }
        }

        public static string BlurbOf(Feat feat)
        {
            switch (feat)
            {
                case Feat.FirstWin: return T("Win a run", "Doprowadź loch do zwycięstwa");
                case Feat.Unscathed: return T("Win with the heart untouched", "Wygraj, nie dopuszczając nikogo do serca");
                case Feat.NobodyLost: return T("Win without losing a creature", "Wygraj i nie strać ani jednego stwora");
                case Feat.Merciless: return T("Win on Merciless", "Wygraj na poziomie bezlitosnym");
                case Feat.Burdened: return T("Win under three burdens", "Wygraj z co najmniej trzema utrudnieniami");
                case Feat.Turncoats: return T("Talk three captives round in one run", "Przekonaj w jednym lochu trzech więźniów");
                case Feat.Explorer: return T("Open every buried chamber of a map", "Otwórz na jednej mapie wszystkie zasypane komnaty");
                case Feat.Dethroned: return T("Break another keeper's heart", "Zniszcz serce rywala");
                case Feat.EveryMap: return T("Win on all five maps", "Wygraj na każdej z pięciu map");
                case Feat.FifteenRaids: return T("Live through 15 raids without end", "Przetrwaj 15 najazdów w trybie bez końca");
                case Feat.TwentyFiveRaids: return T("Live through 25 raids without end", "Przetrwaj 25 najazdów w trybie bez końca");
                case Feat.FiveDays: return T("Play five daily maps", "Rozegraj pięć map dnia");
                default: return T("Win the campaign", "Ukończ kampanię");
            }
        }

        // ---------------------------------------------------------------- keeping it

        public static string Write(RecordsData data) => JsonUtility.ToJson(data);

        /// <summary>What is in the text, or a clean book when it cannot be read.</summary>
        public static Records Read(string text)
        {
            try
            {
                var data = string.IsNullOrEmpty(text) ? null : JsonUtility.FromJson<RecordsData>(text);
                if (data == null) return new Records();

                // A line nobody can read is left out. The rest is still somebody's.
                data.Bests.RemoveAll(b => !Enum.IsDefined(typeof(MapKind), b.Map));
                data.Feats.RemoveAll(f => !Enum.IsDefined(typeof(Feat), f));
                return new Records(data);
            }
            catch (Exception)
            {
                return new Records();
            }
        }

        public static Records Load() => Read(PlayerPrefs.GetString(Key, ""));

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
