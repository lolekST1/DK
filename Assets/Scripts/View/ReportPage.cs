using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static DK.Lang;

namespace DK
{
    /// <summary>How the run was played, to read and to copy. See <see cref="PlayLog"/>.</summary>
    public partial class GameMenu
    {
        /// <summary>The copy button, while the browser makes up its mind.</summary>
        UiButton _copying;

        void ShowReport(string report, Action back)
        {
            Open(0.84f);
            Heading(T("Play report", "Raport z partii"), 72f, new Vector2(0f, 455f), UiKit.Gold);
            Line(T("It stays on this computer until you copy it and send it to somebody yourself.", "Raport zostaje na tym komputerze, dopóki go nie skopiujesz i komuś nie wyślesz."), 27f, new Vector2(0f, 385f), UiKit.Bone);

            var panel = UiKit.Rect(_page, "Report", Middle, new Vector2(0f, -10f), new Vector2(1240f, 700f));
            UiKit.Paint(panel, UiKit.Panel, Color.white, true);
            var window = UiKit.Fill(panel, "Window", 24f);
            window.gameObject.AddComponent<RectMask2D>();
            var content = UiKit.Rect(window, "Text", new Vector2(0f, 1f), Vector2.zero, new Vector2(1180f, 0f));
            var text = UiKit.Label(content, "", 24f, UiKit.Bone, TextAlignmentOptions.TopLeft);
            text.richText = false;
            text.text = report;
            content.sizeDelta = new Vector2(1180f, text.GetPreferredValues(report, 1180f, 0f).y);

            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = window;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 60f;

            UiButton copy = null;
            copy = UiKit.Button(UiKit.Rect(_page, "Copy", Middle, new Vector2(-245f, -425f), new Vector2(460f, 68f)), T("Copy the report", "Kopiuj raport"), 32f, () =>
            {
                // A second try may be refused, and must not go on saying it worked.
                copy.Caption.text = T("Copy the report", "Kopiuj raport");
                Clipboard.Copy(report);
                _copying = copy;
            });
            copy.Tint = Chosen;
            Choice(T("Back", "Wróć"), -425f, back, 245f);
        }

        void WatchCopy()
        {
            if (_copying == null) return;

            var state = Clipboard.Look();
            if (state == Clipboard.State.Done) _copying.Caption.text = T("Copied", "Skopiowano");
            if (state == Clipboard.State.Done || state == Clipboard.State.Closed) _copying = null;
        }
    }
}
