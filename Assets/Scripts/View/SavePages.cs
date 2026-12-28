using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>The list of kept runs, to put one down in or to pick one up from.</summary>
    public partial class GameMenu
    {
        /// <param name="replace">The slot to ask about once more before what is in it goes.</param>
        void ShowSlots(bool saving, Action back, SaveSlot? replace = null)
        {
            Open(0.72f);
            Heading(saving ? T("Save the game", "Zapisz grę") : T("Load a game", "Wczytaj grę"), 80f, new Vector2(0f, 420f), UiKit.Gold);

            float y = 310f;
            for (int i = 0; i < SaveGame.ByHand.Length; i++) Slot(SaveGame.ByHand[i], (i + 1).ToString());
            if (!saving)
            {
                if (SaveGame.Has(SaveSlot.Auto)) Slot(SaveSlot.Auto, T("Automatic", "Automatyczny"));
                if (SaveGame.Has(SaveSlot.Campaign)) Slot(SaveSlot.Campaign, T("Automatic, campaign", "Automatyczny, kampania"));
            }

            Choice(T("Back", "Wróć"), y - 14f, back);

            void Slot(SaveSlot slot, string name)
            {
                bool taken = SaveGame.Has(slot);
                var state = taken ? SaveGame.Load(slot) : null;
                bool leads = state != null && RunSettings.Counts(state);

                string what = replace == slot ? T("Replace what is here? Click again", "Zastąpić ten zapis? Kliknij jeszcze raz")
                    : !taken ? T("Empty", "Puste")
                    : state == null ? T("Cannot be read any more", "Tego zapisu nie da się już odczytać")
                    : state.Map.Name + ", " + Challenge.Get(state.Map.Difficulty).Name + ", " + Clock(state.Elapsed) +
                      (leads ? "" : T(" (a campaign that has moved on)", " (kampania poszła już dalej)"));

                var rect = UiKit.Rect(_page, "Slot " + slot, Middle, new Vector2(0f, y), new Vector2(1240f, 68f));
                y -= 80f;
                if (saving || leads)
                {
                    var button = UiKit.Button(rect, null, 0f, () =>
                    {
                        if (!saving) _game.Load(state);
                        else if (taken && replace != slot) ShowSlots(true, back, slot);
                        else Pause(_game.Save(slot) ? T("Saved", "Zapisano") : T("Could not be saved", "Nie udało się zapisać"));
                    });
                    if (replace == slot) button.Tint = Chosen;
                }
                else UiKit.Paint(rect, UiKit.Panel, new Color(1f, 1f, 1f, 0.5f));

                var colour = saving || leads ? UiKit.Bone : UiKit.Ash;
                Text(name, 24f, 300f, UiKit.Gold, TextAlignmentOptions.Left);
                Text(what, 330f, 650f, colour, TextAlignmentOptions.Left);
                Text(state == null ? "" : When(state.SavedAt), 990f, 226f, UiKit.Ash, TextAlignmentOptions.Right);

                void Text(string value, float x, float wide, Color shade, TextAlignmentOptions side)
                {
                    var label = UiKit.Label(UiKit.Rect(rect, "Text", new Vector2(0f, 0.5f), new Vector2(x, 0f), new Vector2(wide, 40f)), value, 25f, shade, side);
                    label.fontSizeMax = 25f;
                    label.fontSizeMin = 17f;
                    label.enableAutoSizing = true;
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                }
            }
        }

        static string When(string savedAt) =>
            DateTime.TryParse(savedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var when)
                ? when.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : "";
    }
}
