using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>What there is to come back for: the rules of a single map, today's map, the book of records, and what a finished run came to.</summary>
    public partial class GameMenu
    {
        static readonly Color Unearned = new Color(0.55f, 0.52f, 0.50f);

        /// <summary>The bottom row of the title.</summary>
        void ShowMore(float y)
        {
            var day = RunSettings.Records.Data;
            int factor = Records.FameFactor(Difficulty.Keeper, RunSettings.Endless, RunSettings.Burdens) - 100;
            string rules = !RunSettings.Endless && factor == 0 ? T("Rules: ordinary", "Zasady: zwykłe")
                : T("Rules: ", "Zasady: ") + (RunSettings.Endless ? T("no end", "bez końca") + (factor > 0 ? ", " : "") : "") + (factor > 0 ? T("fame +", "sława +") + factor + "%" : "");

            void Button(int place, string text, System.Action click, bool lit = false)
            {
                var button = UiKit.Button(UiKit.Rect(_page, text, Middle, new Vector2((place - 2f) * 338f, y), new Vector2(324f, 68f)), text, 25f, click);
                if (lit) button.Tint = Chosen;
            }

            Button(0, T("Today's map", "Mapa dnia") + (day.Day == Records.Today ? ": " + day.DayFame : ""), ShowDaily, day.Day != Records.Today);
            Button(1, rules, ShowRules, RunSettings.Endless || factor > 0);
            Button(2, T("The book of deeds", "Księga dokonań"), ShowBook);
            // Named in the language it leads to, for whoever cannot read this one.
            Button(3, T("Polski", "English"), () =>
            {
                RunSettings.ChooseLanguage(!Polish);
                ToTitle();
            });
            Button(4, RunSettings.Sweet ? T("Look: candy", "Wygląd: cukierkowy") : T("Look: grim", "Wygląd: mroczny"), () =>
            {
                RunSettings.Sweet = !RunSettings.Sweet;
                ToTitle();
            }, RunSettings.Sweet);
        }

        // ---------------------------------------------------------------- the rules of a single map

        void ShowRules()
        {
            // The same page with one thing changed on it does not fade in from the dark again.
            void Again()
            {
                ShowRules();
                _opened = float.MinValue;
                _group.alpha = 1f;
            }

            Open(0.78f);
            Heading(T("Rules of a single dungeon", "Zasady pojedynczego lochu"), 72f, new Vector2(0f, 440f), UiKit.Gold);
            Line(T("What makes a run harder makes it better known: fame goes into the book of deeds.", "Im trudniejsze warunki, tym głośniej będzie o Twoim lochu, a zdobyta sława trafi do księgi dokonań."), 28f, new Vector2(0f, 366f), UiKit.Bone);

            Card(new Vector2(-195f, 260f), T("To the end", "Do końca"), T("The commander comes after ten raids, and that settles it", "Po dziesięciu najazdach przychodzi dowódca i wszystko się rozstrzyga"), () =>
            {
                RunSettings.Endless = false;
                Again();
            }).Tint = RunSettings.Endless ? Color.white : Chosen;
            Card(new Vector2(195f, 260f), T("Without end", "Bez końca"), T("Raids grow for as long as the heart beats. How many will it outlive?", "Najazdy rosną w siłę, dopóki bije serce. Ile z nich przetrwa?"), () =>
            {
                RunSettings.Endless = true;
                Again();
            }).Tint = RunSettings.Endless ? Chosen : Color.white;

            for (int i = 0; i < Burdens.All.Length; i++)
            {
                var burden = Burdens.All[i];
                bool on = RunSettings.Burdens.Contains(burden);
                Card(new Vector2((i % 3 - 1) * 390f, 60f - i / 3 * 170f), Burdens.NameOf(burden) + " +" + Burdens.WorthOf(burden) + "%", Burdens.BlurbOf(burden), () =>
                {
                    if (on) RunSettings.Burdens.Remove(burden);
                    else RunSettings.Burdens.Add(burden);
                    Again();
                }).Tint = on ? Chosen : Color.white;
            }

            var all = Challenge.All;
            var fame = new StringBuilder(T("Fame for a run: ", "Sława za rozgrywkę: "));
            foreach (var difficulty in all)
                fame.Append(difficulty == all[0] ? "" : ", ").Append(Challenge.Get(difficulty).Name.ToLowerInvariant()).Append(' ')
                    .Append(Records.FameFactor(difficulty, RunSettings.Endless, RunSettings.Burdens)).Append('%');
            Line(fame + ".", 28f, new Vector2(0f, -228f), UiKit.Gold);
            if (RunSettings.Endless) Line(T("Two Thrones and the Fortress always have an end, because somebody has to fall there. So does the Sugar Kingdom, because nobody can.", "Dwa Trony i Twierdza zawsze mają swój koniec, bo ktoś musi tam przegrać. Cukrowa Kraina też go ma, bo tam nie przegrywa nikt."), 25f, new Vector2(0f, -270f), UiKit.Ash);
            Choice(T("Done", "Gotowe"), -345f, ShowTitle);
        }

        // ---------------------------------------------------------------- today's map

        void ShowDaily()
        {
            int today = Records.Today;
            var plan = MapCatalog.Daily(today);
            var kept = RunSettings.Records.Data;
            Open(0.78f);
            Heading(T("Today's map", "Mapa dnia"), 92f, new Vector2(0f, 400f), UiKit.Gold);
            Line(T("Everybody who plays today digs in the same rock, under the same burdens and against the same raids.", "Kto gra dzisiaj, kopie w tej samej skale, pod tymi samymi utrudnieniami i przeciw tym samym najazdom."), 29f, new Vector2(0f, 310f), UiKit.Bone);
            Line(T("The raids have no end, and what counts is how much fame the heart lives to see. A new map comes at midnight UTC.", "Najazdy nie mają końca, a liczy się sława zdobyta, zanim pęknie serce. Nowa mapa pojawia się o północy czasu UTC."), 29f, new Vector2(0f, 266f), UiKit.Bone);

            Heading(MapCatalog.NameOf(plan.Kind), 58f, new Vector2(0f, 180f), UiKit.Gold);
            for (int i = 0; i < plan.Burdens.Count; i++)
                Card(new Vector2((i - 0.5f) * 390f, 50f), Burdens.NameOf(plan.Burdens[i]), Burdens.BlurbOf(plan.Burdens[i]), null);

            Line(kept.Day == today ? T($"Your best today: {kept.DayFame} fame, {kept.DayRaids} raids", $"Twój dzisiejszy wynik: sława {kept.DayFame}, przetrwane najazdy: {kept.DayRaids}")
                                   : T("You have not finished it yet today.", "Dzisiejsza mapa wciąż czeka na Twój wynik."), 30f, new Vector2(0f, -75f), UiKit.Gold);
            if (kept.DaysPlayed > 0)
                Line(T($"Daily maps played: {kept.DaysPlayed}, in a row: {(kept.Day >= today - 1 ? kept.DaysInRow : 0)}", $"Rozegrane mapy dnia: {kept.DaysPlayed}, dzień po dniu: {(kept.Day >= today - 1 ? kept.DaysInRow : 0)}"), 26f, new Vector2(0f, -120f), UiKit.Ash);

            Choice(T("Start digging", "Zacznij kopać"), -200f, () =>
            {
                RunSettings.Land = LandId.None;
                RunSettings.Day = today;
                Begin(false);
            });
            Choice(T("Title screen", "Ekran tytułowy"), -280f, ShowTitle);
        }

        // ---------------------------------------------------------------- the book

        void ShowBook()
        {
            var records = RunSettings.Records;
            Open(0.84f);
            Heading(T("The book of deeds", "Księga dokonań"), 72f, new Vector2(0f, 455f), UiKit.Gold);

            string Told(Best best, bool endless) => best == null || best.Fame == 0 ? T("nothing yet", "jeszcze nic")
                : endless ? T($"{best.Fame} fame, {best.Raids} raids", $"sława {best.Fame}, najazdy: {best.Raids}") : T($"{best.Fame} fame", $"sława {best.Fame}") + ", " + Clock(best.Seconds);

            for (int i = 0; i < MapCatalog.All.Length; i++)
            {
                var kind = MapCatalog.All[i];
                var rect = UiKit.Rect(_page, "Best " + kind, Middle, new Vector2(MapCardAt(i), 290f), new Vector2(MapCard, 190f));
                UiKit.Paint(rect, UiKit.Panel, Color.white);
                UiKit.Label(UiKit.Rect(rect, "Name", new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(MapCard - 16f, 44f)),
                            MapCatalog.NameOf(kind), 28f, UiKit.Gold, TextAlignmentOptions.Center, true);
                string text = "<color=#bdab99>" + T("To the end: ", "Zwykła gra: ") + "</color>\n" + Told(records.BestOf(kind, false), false);
                if (MapCatalog.CanBeEndless(kind)) text += "\n<color=#bdab99>" + T("Without end: ", "Bez końca: ") + "</color>\n" + Told(records.BestOf(kind, true), true);
                UiKit.Label(UiKit.Rect(rect, "What", new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(MapCard - 20f, 118f)), text, 21f, UiKit.Bone, TextAlignmentOptions.Center);
            }

            var feats = (Feat[])System.Enum.GetValues(typeof(Feat));
            Line(T($"Feats: {records.Data.Feats.Count} of {feats.Length}", $"Osiągnięcia: {records.Data.Feats.Count} z {feats.Length}"), 30f, new Vector2(0f, 155f), UiKit.Gold);
            const int PerRow = 5;
            for (int i = 0; i < feats.Length; i++)
            {
                bool earned = records.Data.Feats.Contains(feats[i]);
                int row = i / PerRow, inRow = Mathf.Min(PerRow, feats.Length - row * PerRow);
                var rect = UiKit.Rect(_page, "Feat " + feats[i], Middle, new Vector2((i % PerRow - (inRow - 1) * 0.5f) * 338f, 70f - row * 122f), new Vector2(324f, 112f));
                UiKit.Paint(rect, UiKit.Panel, earned ? Chosen * new Color(0.75f, 0.75f, 0.75f, 1f) : Unearned);
                UiKit.Label(UiKit.Rect(rect, "Name", new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(304f, 38f)),
                            Records.NameOf(feats[i]), 26f, earned ? UiKit.Gold : UiKit.Ash, TextAlignmentOptions.Center, true);
                UiKit.Label(UiKit.Rect(rect, "What", new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(300f, 56f)),
                            Records.BlurbOf(feats[i]), 20f, earned ? UiKit.Bone : UiKit.Ash, TextAlignmentOptions.Center);
            }

            Line(T("Daily maps played: ", "Rozegrane mapy dnia: ") + records.Data.DaysPlayed, 25f, new Vector2(0f, -275f), UiKit.Ash);
            Choice(T("Title screen", "Ekran tytułowy"), -350f, ShowTitle);
        }

        // ---------------------------------------------------------------- the end of a run

        /// <summary>Fame, what is new in the book, and what will be told about this place.</summary>
        void ShowVerdict()
        {
            var plan = _game.Plan;
            var verdict = _game.Verdict;
            if (verdict == null) return;

            if (plan.Land == LandId.None)
                Line(T("Fame: ", "Sława: ") + verdict.Fame + (verdict.Late ? T(". A newer daily map is already in the book, so this one is not entered.", ". W księdze jest już nowsza mapa dnia, więc ten wynik do niej nie trafi.")
                    : verdict.Fame + verdict.Before == 0 ? "."
                    : !verdict.IsRecord ? T($", and the record stands at {verdict.Before}.", $", a rekord wynosi nadal {verdict.Before}.")
                    : verdict.Before > 0 ? T($", a new record. The old one was {verdict.Before}.", $". To nowy rekord, poprzedni wynosił {verdict.Before}.")
                    : plan.Day > 0 ? T(", your first result today.", ". To Twój pierwszy wynik na dzisiejszej mapie.") : T(", the first entry for this map.", ". To Twój pierwszy wpis na tej mapie.")),
                    34f, new Vector2(0f, 84f), verdict.IsRecord ? UiKit.Gold : UiKit.Bone);

            if (verdict.NewFeats.Count > 0)
                Line(T("New feats: ", "Nowe osiągnięcia: ") + string.Join(", ", verdict.NewFeats.ConvertAll(Records.NameOf)), 28f, new Vector2(0f, 38f), UiKit.Gold);

            var panel = UiKit.Rect(_page, "Chronicle", Middle, new Vector2(-290f, -230f), new Vector2(980f, 460f));
            UiKit.Paint(panel, UiKit.Panel, Color.white);
            UiKit.Label(UiKit.Rect(panel, "Title", new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(900f, 46f)),
                        T("The chronicle of this dungeon", "Kronika tego lochu"), 34f, UiKit.Gold, TextAlignmentOptions.Center, true);
            List<Entry> told = Annals.Highlights(_game.Dungeon.State);
            for (int i = 0; i < told.Count; i++)
            {
                UiKit.Label(UiKit.Rect(panel, "When", TopLeft, new Vector2(28f, -68f - i * 41f), new Vector2(84f, 38f)), Clock(told[i].At), 24f, UiKit.Ash, TextAlignmentOptions.Right);
                var text = UiKit.Label(UiKit.Rect(panel, "What", TopLeft, new Vector2(130f, -68f - i * 41f), new Vector2(820f, 38f)), Annals.Tell(told[i]), 24f, UiKit.Bone, TextAlignmentOptions.Left);
                text.textWrappingMode = TextWrappingModes.NoWrap;
                text.enableAutoSizing = true;
                text.fontSizeMin = 14f;
                text.fontSizeMax = 24f;
            }

            if (told.Count == 0)
                UiKit.Label(UiKit.Rect(panel, "None", Middle, Vector2.zero, new Vector2(820f, 80f)),
                            T("It was over before there was anything to tell.", "Wszystko skończyło się, zanim było o czym opowiadać."), 26f, UiKit.Ash, TextAlignmentOptions.Center);
        }
    }
}
