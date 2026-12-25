using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    public enum SaveSlot
    {
        /// <summary>Written every few minutes, whether anybody asks or not.</summary>
        Auto,
        Manual,
    }

    /// <summary>
    /// A run as text, and where that text is kept. PlayerPrefs because in a browser it is the
    /// one store Unity keeps without a plugin; a save has to stay well under the megabyte it
    /// allows, and one of the largest map is about a quarter of that.
    /// </summary>
    public static class SaveGame
    {
        public const float SecondsBetweenAutosaves = 120f;

        static string Key(SaveSlot slot) => slot == SaveSlot.Auto ? "dk.save.auto" : "dk.save.manual";

        public static string Write(GameState state) => JsonUtility.ToJson(state);

        /// <summary>The state in a text, or null when it is not one this version can play on.</summary>
        public static GameState Read(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;

            try
            {
                var state = JsonUtility.FromJson<GameState>(text);
                return state != null && IsSound(state) ? state : null;
            }
            catch (Exception)
            {
                // Cut short, or written by something else entirely.
                return null;
            }
        }

        public static bool Has(SaveSlot slot) => PlayerPrefs.HasKey(Key(slot));

        /// <summary>False when there was nowhere to put it, which in a browser is up to the player.</summary>
        public static bool Save(SaveSlot slot, GameState state)
        {
            try
            {
                PlayerPrefs.SetString(Key(slot), Write(state));
                PlayerPrefs.Save();
                return true;
            }
            catch (PlayerPrefsException)
            {
                return false;
            }
        }

        public static GameState Load(SaveSlot slot) => Read(PlayerPrefs.GetString(Key(slot), ""));

        public static void Forget(SaveSlot slot) => PlayerPrefs.DeleteKey(Key(slot));

        /// <summary>The one played last of what can still be loaded, for the title to go on with.</summary>
        public static GameState Latest()
        {
            var auto = Load(SaveSlot.Auto);
            var manual = Load(SaveSlot.Manual);
            if (auto == null || manual == null) return auto ?? manual;
            return string.CompareOrdinal(auto.SavedAt, manual.SavedAt) > 0 ? auto : manual;
        }

        /// <summary>
        /// Whether everything that is used to index something points inside it. A save that says
        /// otherwise is damaged, and is better refused here than found out about mid-raid.
        /// </summary>
        static bool IsSound(GameState state)
        {
            var grid = state.Grid;
            int count = grid.Width * grid.Depth;
            if (state.Version != GameState.CurrentVersion || state.Result != Outcome.Playing) return false;
            if (grid.Width < 8 || grid.Depth < 8 || grid.Width > 64 || grid.Depth > 64) return false;

            foreach (int length in new[]
            {
                grid.Tiles.Length, grid.Marked.Length, grid.Claims.Length, state.Fog.Seen.Length, state.Fog.Fooled.Length,
                state.Rooms.Rooms.Length, state.Rooms.Stored.Length, state.Rooms.LairOwner.Length,
                state.Loose.Amounts.Length, state.Loose.Claims.Length, state.Larder.Stock.Length,
            })
                if (length != count) return false;

            if (state.Research.Known.Length != Research.All.Length || state.Research.Done.Length != Research.All.Length) return false;
            if (state.Spells.Cooldowns.Length != Spellbook.All.Length) return false;

            bool Inside(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < grid.Width && c.y < grid.Depth;
            bool AllInside(List<Vector2Int> cells) => cells.TrueForAll(Inside);
            bool Walks(ActorData who) => who.Id > 0 && AllInside(who.Path) && who.PathIndex >= 0 &&
                Inside(new Vector2Int(Mathf.FloorToInt(who.Position.x), Mathf.FloorToInt(who.Position.z)));

            if (!AllInside(grid.Queue) || !AllInside(state.Loose.Piles) || !AllInside(state.Rooms.Built) || !AllInside(state.Incident.Cells)) return false;
            if (!state.Finds.TrueForAll(f => Inside(f.Cell)) || !state.Defences.Pieces.TrueForAll(p => Inside(p.Cell))) return false;
            if (!state.Imps.TrueForAll(i => Walks(i) && Inside(i.Home) && Inside(i.DigTarget))) return false;
            if (!state.Creatures.All.TrueForAll(c => Walks(c) && Enum.IsDefined(typeof(CreatureKind), c.Kind))) return false;
            return state.Heroes.All.TrueForAll(h => Walks(h) && Enum.IsDefined(typeof(HeroKind), h.Kind));
        }
    }
}
