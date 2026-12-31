using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

namespace DK
{
    public enum SaveSlot
    {
        /// <summary>Written every few minutes, whether anybody asks or not.</summary>
        Auto,
        Manual,

        /// <summary>The automatic one of a land, so that a single map on the side does not cost the player the campaign.</summary>
        Campaign,

        Manual2,
        Manual3,
        Manual4,
        Manual5,
    }

    /// <summary>
    /// A run as text, and where that text is kept. PlayerPrefs because in a browser it is the
    /// one store Unity keeps without a plugin. It allows one megabyte for everything together, and a
    /// run on the largest map is about a quarter of that, so what is kept there is packed.
    /// </summary>
    public static class SaveGame
    {
        public const float SecondsBetweenAutosaves = 120f;

        /// <summary>The ones the player fills, in the order they are shown.</summary>
        public static readonly SaveSlot[] ByHand = { SaveSlot.Manual, SaveSlot.Manual2, SaveSlot.Manual3, SaveSlot.Manual4, SaveSlot.Manual5 };

        static string Key(SaveSlot slot) => "dk.save." + slot.ToString().ToLowerInvariant();

        public static SaveSlot AutoSlot(MapPlan plan) => plan.Land == LandId.None ? SaveSlot.Auto : SaveSlot.Campaign;

        public static string Write(GameState state) => JsonUtility.ToJson(state);

        /// <summary>The state in a text, or null when it is not one this version can play on.</summary>
        public static GameState Read(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;

            try
            {
                // Saves from before they were packed are plain JSON.
                var state = JsonUtility.FromJson<GameState>(text[0] == '{' ? text : Unpack(text));
                return state != null && IsSound(state) ? state : null;
            }
            catch (Exception)
            {
                // Cut short, or written by something else entirely.
                return null;
            }
        }

        static string Pack(string text)
        {
            using var packed = new MemoryStream();
            using (var zip = new GZipStream(packed, CompressionMode.Compress))
            {
                var bytes = Encoding.UTF8.GetBytes(text);
                zip.Write(bytes, 0, bytes.Length);
            }

            return Convert.ToBase64String(packed.ToArray());
        }

        static string Unpack(string text)
        {
            using var zip = new GZipStream(new MemoryStream(Convert.FromBase64String(text)), CompressionMode.Decompress);
            using var reader = new StreamReader(zip, Encoding.UTF8);
            return reader.ReadToEnd();
        }

        public static bool HasAny => Array.Exists((SaveSlot[])Enum.GetValues(typeof(SaveSlot)), Has);

        public static bool Has(SaveSlot slot) => PlayerPrefs.HasKey(Key(slot));

        /// <summary>False when there was nowhere to put it, which in a browser is up to the player.</summary>
        public static bool Save(SaveSlot slot, GameState state)
        {
            try
            {
                PlayerPrefs.SetString(Key(slot), Pack(Write(state)));
                PlayerPrefs.Save();
                return true;
            }
            catch (PlayerPrefsException)
            {
                return false;
            }
        }

        public static GameState Load(SaveSlot slot) => Read(PlayerPrefs.GetString(Key(slot), ""));

        public static void Forget(SaveSlot slot)
        {
            PlayerPrefs.DeleteKey(Key(slot));
            PlayerPrefs.Save();
        }

        /// <summary>The one played last of what can still be loaded, for the title to go on with.</summary>
        public static GameState Latest(Predicate<GameState> counts)
        {
            GameState latest = null;
            foreach (SaveSlot slot in Enum.GetValues(typeof(SaveSlot)))
            {
                var state = Load(slot);
                if (state != null && counts(state) && (latest == null || string.CompareOrdinal(state.SavedAt, latest.SavedAt) > 0)) latest = state;
            }

            return latest;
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
                state.Rooms.Rooms.Length, state.Rooms.Stored.Length, state.Rooms.LairOwner.Length, state.Rooms.Inherited.Length,
                state.Loose.Amounts.Length, state.Loose.Claims.Length, state.Larder.Stock.Length,
            })
                if (length != count) return false;

            if (state.Research.Known.Length != Research.All.Length || state.Research.Done.Length != Research.All.Length) return false;
            if (state.Spells.Cooldowns.Length != Spellbook.All.Length || !Known(state.Research.Current)) return false;
            if (!Array.TrueForAll(grid.Tiles, t => t >= 0 && t <= TileState.Granite)) return false;
            if (!Array.TrueForAll(state.Rooms.Rooms, r => r >= 0 && r <= RoomType.Prison)) return false;

            bool Known<T>(T value) where T : struct, Enum => Enum.IsDefined(typeof(T), value);
            bool Inside(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < grid.Width && c.y < grid.Depth;
            bool AllInside(List<Vector2Int> cells) => cells.TrueForAll(Inside);
            bool Walks(ActorData who) => who.Id > 0 && AllInside(who.Path) && who.PathIndex >= 0 &&
                Inside(new Vector2Int(Mathf.FloorToInt(who.Position.x), Mathf.FloorToInt(who.Position.z)));

            if (!AllInside(grid.Queue) || !AllInside(state.Loose.Piles) || !AllInside(state.Rooms.Built) || !AllInside(state.Incident.Cells)) return false;
            if (!state.Finds.TrueForAll(f => Inside(f.Cell)) || !state.Defences.Pieces.TrueForAll(p => Inside(p.Cell) && Known(p.Kind))) return false;
            if (!Inside(state.Rooms.PortalCell) || !Inside(state.Rooms.HeroGateCell) || !Inside(state.Heart.Cell)) return false;
            var map = state.Map;
            if (!Known(map.Kind) || !Known(map.Land) || !Known(map.Goal) || !Known(map.Boss) || !Known(map.Difficulty) || !map.Known.TrueForAll(Known) || !map.Burdens.TrueForAll(Known) || !state.Annals.TrueForAll(e => Known(e.What)) || !state.Log.Notes.TrueForAll(n => Known(n.What)) ||
                !map.Upgrades.TrueForAll(Known) || !map.Company.TrueForAll(c => Known(c.Kind))) return false;
            // A heart that has never been anywhere keeps no path and no position.
            var heart = state.Heart;
            if (heart.Steps > 0 && (!AllInside(heart.Path) || heart.PathIndex < 0 || !Inside(heart.Destination) ||
                !Inside(new Vector2Int(Mathf.FloorToInt(heart.Position.x), Mathf.FloorToInt(heart.Position.z))))) return false;
            if (!Known(state.Incident.Current) || !Known(state.Incident.Who)) return false;
            if (!state.Imps.TrueForAll(i => Walks(i) && Known(i.State) && Inside(i.Home) && Inside(i.DigTarget) &&
                                            Inside(i.HaulTarget) && Inside(i.FetchTarget))) return false;
            bool Lives(CreatureData c) => Walks(c) && Known(c.Kind) && Known(c.Was) && Known(c.State) && Known(c.Job) &&
                                          Inside(c.Seat) && Inside(c.Meal) && Inside(c.Home);
            if (!state.Creatures.All.TrueForAll(Lives) || !map.Company.TrueForAll(c => Known(c.Was))) return false;
            bool Comes(HeroRecord m) => Known(m.Kind) && Known(m.Past) && Known(m.PastSoul.Trait);
            if (!state.Prison.Captives.TrueForAll(c => Comes(c.Who) && Inside(c.Cell))) return false;
            if (!state.Heroes.NextWave.Members.TrueForAll(Comes) || !state.Heroes.WaveAfter.Members.TrueForAll(Comes) || !state.Heroes.Chronicle.Waiting.TrueForAll(Comes)) return false;
            if (!state.Heroes.NextWave.Twists.TrueForAll(Known) || !state.Heroes.WaveAfter.Twists.TrueForAll(Known)) return false;
            var trip = state.Outings;
            if (!Known(trip.Phase) || trip.Phase != OutingPhase.None && !map.Outings || !Known(trip.Where) || !trip.Offers.TrueForAll(Known) || !trip.Spent.TrueForAll(Known)) return false;
            if (trip.Sites.Length != OutingCatalog.All.Length || !Known(trip.Captive.Kind) || !Known(trip.Captive.Soul.Trait) || trip.Captive.Level < 0 || trip.Captive.Level > CreatureCatalog.MaxLevel) return false;
            // Nobody can be got out of an empty cell.
            if (!trip.HasCaptive && (trip.Offers.Contains(Errand.Rescue) || trip.Phase != OutingPhase.None && trip.Where == Errand.Rescue)) return false;
            // Somebody away whom nobody is waiting for would never come home. Whoever is dead or taken is about to be struck off anyway.
            if (!state.Creatures.All.TrueForAll(c => c.Health <= 0 || c.HasLeft || c.State != CreatureState.Away && c.State != CreatureState.SettingOut || trip.Phase != OutingPhase.None && trip.Party.Contains(c.Id))) return false;
            if (state.Ornaments.Stock.Length != OutingCatalog.Ornaments.Length || !Array.TrueForAll(state.Ornaments.Stock, n => n >= 0) ||
                !state.Ornaments.Pieces.TrueForAll(p => Known(p.Kind) && Inside(p.Cell))) return false;
            if (map.Rival)
            {
                var rival = state.Rival;
                foreach (int length in new[] { rival.Rooms.Rooms.Length, rival.Rooms.Stored.Length, rival.Rooms.LairOwner.Length, rival.Rooms.Inherited.Length, rival.Larder.Stock.Length })
                    if (length != count) return false;

                if (rival.Research.Known.Length != Research.All.Length || rival.Research.Done.Length != Research.All.Length || !Known(rival.Research.Current)) return false;
                if (!Array.TrueForAll(rival.Rooms.Rooms, r => r >= 0 && r <= RoomType.Prison) || !AllInside(rival.Rooms.Built) || !AllInside(rival.Orders)) return false;
                if (!Inside(rival.HeartCell) || !Inside(rival.PortalCell) || !Inside(rival.Rooms.PortalCell) || !Inside(rival.Heart.Cell) || !Known(rival.Phase)) return false;
                if (!rival.Crew.TrueForAll(d => Walks(d) && Known(d.State) && Inside(d.Target)) || !rival.Creatures.All.TrueForAll(Lives)) return false;
            }

            if (!map.Defenders.TrueForAll(Comes)) return false;
            if (map.Castle && (!Inside(state.Fortress.Centre) || !Inside(state.Fortress.Bell.Cell) || !Inside(state.Fortress.At(Fortress.Wall, Fortress.Wall)) || !Inside(state.Fortress.At(-Fortress.Wall, -Fortress.Wall)))) return false;

            return state.Heroes.All.TrueForAll(h => Walks(h) && Known(h.Kind) && Comes(h.Record) && Known(h.State) && Inside(h.Gate) && Inside(h.Goal) && Inside(h.Post) && Inside(h.Call));
        }
    }
}
