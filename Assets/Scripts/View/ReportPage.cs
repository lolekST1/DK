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

        /// <summary>Once, before the first title screen. Both answers look the same on purpose.</summary>
        void AskToSend()
        {
            void Answer(bool yes)
            {
                Mailbox.Allowed = yes;
                ShowTitle();
            }

            // Darker than the title, so that what is agreed to can be read.
            Open(0.84f);
            Heading(T("Will you help make this game better?", "Pomożesz ulepszyć tę grę?"), 72f, new Vector2(0f, 260f), UiKit.Gold);
            Line(T("The game can send its author a report of every run: what you build, when the raids come and where it gets dull.", "Gra może wysyłać autorowi raport z każdej partii: co budujesz, kiedy przychodzą najazdy i gdzie robi się nudno."), 28f, new Vector2(0f, 130f), UiKit.Bone);
            Line(T("It also says which language you play in, how large the window is and how smoothly the game runs, but never who you are.", "Podaje też język, rozmiar okna i to, jak płynnie działa gra, ale nigdy nie mówi, kim jesteś."), 28f, new Vector2(0f, 80f), UiKit.Bone);
            Line(T("The server sees your IP address, as any website does, but it is not kept with the report.", "Serwer widzi adres IP, jak każda strona, ale nie zapisuje go z raportem."), 28f, new Vector2(0f, 30f), UiKit.Bone);
            Line(T("Nothing is ever sent from the Sugar Kingdom.", "Z Cukrowej Krainy nic nigdy nie jest wysyłane."), 28f, new Vector2(0f, -20f), UiKit.Bone);
            Line(T("You can change your mind at any time under Play report, in the pause menu.", "Zdanie możesz zmienić w każdej chwili: w menu pauzy wybierz „Raport z partii”."), 26f, new Vector2(0f, -80f), UiKit.Ash);
            Choice(T("Yes, send them", "Tak, wysyłaj"), -160f, () => Answer(true), -245f);
            Choice(T("No, thank you", "Nie, dziękuję"), -160f, () => Answer(false), 245f);
        }

        void ShowReport(string report, Action back)
        {
            Open(0.84f);
            Heading(T("Play report", "Raport z partii"), 72f, new Vector2(0f, 455f), UiKit.Gold);
            Line(Mailbox.Allowed ? T("Reports go to the author of the game, except from the Sugar Kingdom. You can also copy this one.", "Raporty trafiają do autora gry, z wyjątkiem Cukrowej Krainy. Ten możesz też skopiować.")
                 : T("It stays on this computer until you copy it and send it to somebody yourself.", "Raport zostaje na tym komputerze, dopóki go nie skopiujesz i komuś nie wyślesz."), 27f, new Vector2(0f, 385f), UiKit.Bone);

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
            copy = UiKit.Button(UiKit.Rect(_page, "Copy", Middle, new Vector2(Mailbox.Works ? -490f : -245f, -425f), new Vector2(460f, 68f)), T("Copy the report", "Kopiuj raport"), 32f, () =>
            {
                // A second try may be refused, and must not go on saying it worked.
                copy.Caption.text = T("Copy the report", "Kopiuj raport");
                Clipboard.Copy(report);
                _copying = copy;
            });
            copy.Tint = Chosen;
            Choice(T("Back", "Wróć"), -425f, back, Mailbox.Works ? 490f : 245f);
            if (!Mailbox.Works) return;

            Choice(Mailbox.Allowed ? T("Sending: yes", "Wysyłanie: tak") : T("Sending: no", "Wysyłanie: nie"), -425f, () =>
            {
                Mailbox.Allowed = !Mailbox.Allowed;
                if (_game.Logger != null) _game.Logger.Keep();
                ShowReport(report, back);
            });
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
