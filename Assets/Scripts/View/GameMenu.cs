using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static DK.Lang;

namespace DK
{
    /// <summary>
    /// The title, the pause menu and the end of the run. All three are the same darkened
    /// screen with different words on it, laid over a dungeon that is really there.
    /// </summary>
    public partial class GameMenu : MonoBehaviour
    {
        /// <summary>The game's own name, in the one place that shows it.</summary>
        static string GameTitle => Sweet ? T("Sugar Kingdom", "Cukrowa Kraina") : "Grimburrow";

        /// <summary>Null where nobody goes up. Its window is the first thing Escape closes.</summary>
        public OutingPages Outings { private get; set; }

        GameBootstrap _game;
        RectTransform _canvas, _page;
        CanvasGroup _group;
        bool _title;
        float _opened;

        public void Configure(GameBootstrap game, GameHud hud)
        {
            _game = game;
            _canvas = hud.Canvas;
            hud.MenuRequested += Pause;
            game.Director.Ended += ShowEnd;

            if (RunSettings.Started) Close();
            else ShowTitle();

            if (RunSettings.OpenWorld) ShowCampaign();
            RunSettings.OpenWorld = false;
        }

        void Update()
        {
            if (_group != null) _group.alpha = Mathf.Clamp01((Time.unscaledTime - _opened) * 2.5f);

            WatchCopy();
            if (_game.Director.Finished)
            {
                if (Input.GetKeyDown(KeyCode.R) && _game.Plan.Land == LandId.None) Begin(true);
                return;
            }

            if (_title || !Input.GetKeyDown(KeyCode.Escape) && !Input.GetKeyDown(KeyCode.P)) return;

            // Escape backs out of one thing at a time: the tool first, then the game.
            if (_page != null) Close();
            else if (Outings != null && Outings.IsOpen) Outings.Close();
            else if (_game.Dungeon.Possession.IsActive) _game.Dungeon.Possession.Leave();
            else if (_game.Tools.CurrentTool != PlayerTool.Dig) _game.Tools.SelectTool(PlayerTool.Dig);
            else Pause();
        }

        // ---------------------------------------------------------------- pages

        /// <summary>All the maps in one row, however many there are.</summary>
        static float MapPitch => 1770f / MapCatalog.All.Length;

        static float MapCard => MapPitch - 12f;

        static float MapCardAt(int i) => (i - (MapCatalog.All.Length - 1) * 0.5f) * MapPitch;

        static string Clock(float seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";

        void ShowTitle()
        {
            Open(0.5f);
            _title = true;
            _game.Rig.Orbiting = true;
            GameClock.Stopped = false;
            // Not on the title children know: a yes from there would hold for everybody else.
            if (Mailbox.HasToAsk && !Sweet)
            {
                AskToSend();
                return;
            }

            var middle = new Vector2(0.5f, 0.5f);
            Heading(GameTitle, 120f, new Vector2(0f, 425f), UiKit.Gold);
            Line(T("Dig deep. Pay well. Leave nobody to tell the tale", "Kop głęboko, płać uczciwie i nie zostawiaj świadków"), 32f, new Vector2(0f, 342f), UiKit.Bone);

            var last = SaveGame.Latest(RunSettings.Counts);
            float wide = last != null ? 500f : 576f;
            if (last != null)
            {
                UiKit.Button(UiKit.Rect(_page, "Continue", middle, new Vector2(-406f, 262f), new Vector2(wide, 72f)),
                             T("Go on: ", "Kontynuuj: ") + last.Map.Name + ", " + Clock(last.Elapsed), 26f, () => _game.Load(last));
                UiKit.Button(UiKit.Rect(_page, "Load", middle, new Vector2(0f, 262f), new Vector2(280f, 72f)),
                             T("Load a game", "Wczytaj grę"), 28f, () => ShowSlots(false, ShowTitle));
            }

            var campaign = RunSettings.Campaign;
            UiKit.Button(UiKit.Rect(_page, "Campaign", middle, new Vector2(last != null ? 406f : 0f, 262f), new Vector2(wide, 72f)),
                         campaign == null ? T("Begin the campaign", "Rozpocznij kampanię") : campaign.IsOver ? T("The campaign: won", "Kampania ukończona")
                         : T($"The campaign: land {campaign.Step + 1} of {Lands.Steps}", $"Kampania: kraina {campaign.Step + 1} z {Lands.Steps}"), 32f, ShowCampaign).Tint = Chosen;

            var maps = new UiButton[MapCatalog.All.Length];
            void Mark()
            {
                for (int i = 0; i < maps.Length; i++) maps[i].Tint = MapCatalog.All[i] == RunSettings.Map ? new Color(2.1f, 1.45f, 0.75f) : Color.white;
            }

            for (int i = 0; i < maps.Length; i++)
            {
                var kind = MapCatalog.All[i];
                var rect = UiKit.Rect(_page, "Map " + kind, middle, new Vector2(MapCardAt(i), 110f), new Vector2(MapCard, 190f));
                maps[i] = UiKit.Button(rect, null, 0f, () =>
                {
                    RunSettings.Map = kind;
                    Mark();
                });
                UiKit.Label(UiKit.Rect(rect, "Name", new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(MapCard - 16f, 44f)),
                            MapCatalog.NameOf(kind), 28f, UiKit.Gold, TextAlignmentOptions.Center, true);
                UiKit.Label(UiKit.Rect(rect, "Blurb", new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(MapCard - 26f, 116f)),
                            MapCatalog.BlurbOf(kind), 20f, UiKit.Bone, TextAlignmentOptions.Center);
            }

            Mark();

            var all = Challenge.All;
            for (int i = 0; i < all.Length; i++)
            {
                var difficulty = all[i];
                var entry = Challenge.Get(difficulty);
                var rect = UiKit.Rect(_page, entry.Name, middle, new Vector2((i - (all.Length - 1) * 0.5f) * 390f, -145f), new Vector2(364f, 150f));
                UiKit.Button(rect, null, 0f, () =>
                {
                    RunSettings.Difficulty = difficulty;
                    Begin(true);
                });
                UiKit.Label(UiKit.Rect(rect, "Name", new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(330f, 54f)),
                            entry.Name, 38f, UiKit.Gold, TextAlignmentOptions.Center, true);
                UiKit.Label(UiKit.Rect(rect, "Blurb", new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(330f, 66f)),
                            entry.Blurb, 23f, UiKit.Bone, TextAlignmentOptions.Center);
            }

            Line(T("Or a single dungeon: pick a place to dig, then how the land above will treat you.", "Możesz też rozegrać pojedynczy loch: wybierz miejsce, a potem kliknij, jak potraktuje Cię świat na powierzchni."), 25f, new Vector2(0f, -8f), UiKit.Ash);
            ShowMore(-285f);
            Controls(-370f);
            string report = PlayLog.Last;
            if (report.Length > 0)
                UiKit.Button(UiKit.Rect(_page, "Last report", middle, new Vector2(0f, -475f), new Vector2(460f, 56f)), T("Report of the last run", "Raport z ostatniej partii"), 25f, () => ShowReport(report, ShowTitle));
        }

        public void Pause() => Pause(null);

        void Pause(string note)
        {
            if (_game.Director.Finished) return;

            // Every way out of a living run leads through here.
            _game.Logger.Keep();
            Open(0.62f);
            GameClock.Stopped = true;
            Heading(T("Paused", "Pauza"), 92f, new Vector2(0f, 420f), UiKit.Gold);
            Line(_game.Plan.Name + ", " + Challenge.Get(_game.Plan.Difficulty).Name + T(", map ", ", mapa ") + _game.Seed + ", " + Clock(_game.Director.Elapsed) +
                 (_game.Plan.Burdens.Count > 0 ? T(", burdens: ", ", utrudnienia: ") + string.Join(", ", _game.Plan.Burdens.ConvertAll(Burdens.NameOf)).ToLowerInvariant() : ""), 27f, new Vector2(0f, 352f), UiKit.Ash);
            Line(_game.Plan.GoalText, 27f, new Vector2(0f, 312f), UiKit.Bone);
            Choice(T("Back to the dungeon", "Wróć do lochu"), 240f, Close);
            Choice(note ?? T("Save the game", "Zapisz grę"), 164f, () => ShowSlots(true, Pause));
            if (SaveGame.HasAny) Choice(T("Load a game", "Wczytaj grę"), 88f, () => ShowSlots(false, Pause));
            else Line(T("Nothing saved yet", "Brak zapisanej gry"), 26f, new Vector2(0f, 88f), UiKit.Ash);
            if (_game.Plan.Land != LandId.None) Choice(T("Map of the world", "Mapa świata"), 12f, ToWorld);
            else Choice(T("Dig a new map", "Nowa mapa"), 12f, () => Begin(true));
            if (CanRepeat) Choice(T("Start this map again", "Ta sama mapa od nowa"), -64f, () => Begin(false));
            Choice(T("Title screen", "Ekran tytułowy"), -140f, ToTitle);
            Choice(Tutorial.Wanted ? T("Guidance: on", "Podpowiedzi: tak") : T("Guidance: off", "Podpowiedzi: nie"), -216f, () =>
            {
                Tutorial.Wanted = !Tutorial.Wanted;
                Pause();
            });
            Choice(T("Play report", "Raport z partii"), -216f, () => ShowReport(_game.Logger.Report, Pause), 480f);
            Volume(-296f);
            Controls(-385f);
        }

        void ShowEnd(Outcome outcome)
        {
            Open(0.62f);
            bool won = outcome == Outcome.Won;
            var plan = _game.Plan;
            var campaign = plan.Land != LandId.None ? RunSettings.Campaign : null;
            bool crowned = won && campaign != null && campaign.IsOver;
            Heading(crowned ? T("The world above is yours", "Powierzchnia należy do Ciebie") : won ? T("The dungeon is yours", "Loch należy do Ciebie") : T("The heart is broken", "Serce pękło"), 104f, new Vector2(0f, 400f), won ? UiKit.Gold : UiKit.Blood);
            Line(crowned ? T("Seven lands, four commanders, and nobody left up there who would dare to come down.", "Siedem krain i czworo dowódców za Tobą, a na górze nie ma już nikogo, kto odważyłby się zejść pod ziemię.")
                 : won && plan.Land != LandId.None ? T("Another land is yours: ", "Zdobyta kraina: ") + plan.Name + "."
                 : plan.Land != LandId.None ? T("Not this time. What it takes: ", "Tym razem się nie udało. Zadanie w tej krainie: ") + plan.GoalText + "."
                 : plan.Endless ? Records.RaidsHeld(_game.Dungeon.State) is int held && held > 0
                     ? T($"It outlived {held} {(held == 1 ? "raid" : "raids")} before somebody got to it.", $"Zanim ktoś się do niego przedarł, loch przetrwał {held} {Plural(held, "najazd", "najazdy", "najazdów")}.")
                     : T("The very first raid was enough.", "Wystarczył już pierwszy najazd.")
                 : plan.Rival ? won ? T("The other heart is dust, and there is nobody left down here to share the gold with.", "Serce rywala rozpadło się w pył i nie musisz już z nikim dzielić się złotem tej góry.")
                                    : T("The mountain belongs to one keeper now, and it is somebody else.", "Góra ma odtąd jednego władcę i jest nim ktoś inny.")
                 : plan.Castle ? won ? T("The bell is broken, and there is nobody left in the castle for it to call.", "Dzwon twierdzy pękł i nie ma już w niej nikogo, kogo mógłby wezwać na pomoc.")
                                     : T("The bell of the castle rings on, and tonight it rings for those who kept it.", "Dzwon twierdzy bije dalej, a dziś bije na cześć jej obrońców.")
                 : won && !_game.Heroes.LordDefeated ? T("The vault is full, and nobody up there can afford another raid.", "Skarbiec pęka w szwach, a na powierzchni nikogo już nie stać na kolejny najazd.")
                 : won ? T("The High Marshal lies dead in your halls, and nobody is left to send another.", "Wielki Marszałek poległ w Twoich komnatach i nie ma już kto przysłać następnego.") : T("The High Marshal will sleep well tonight.", "Wielki Marszałek będzie dziś spał spokojnie."),
                 34f, new Vector2(0f, 312f), UiKit.Bone);

            var heroes = _game.Heroes;

            string[] names = { T("Time", "Czas"), T("Gold banked", "Zebrane złoto"), T("Heroes slain", "Zabici wrogowie"), T("Gold stolen", "Skradzione złoto"), T("Creatures lost", "Stracone stwory") };
            string[] values =
            {
                Clock(_game.Director.Elapsed), _game.Economy.TotalBanked.ToString(), heroes.Repelled.ToString(),
                heroes.GoldStolen.ToString(), (_game.Creatures.Fallen + _game.Creatures.Departed).ToString(),
            };

            for (int i = 0; i < names.Length; i++)
            {
                float x = (i - 2) * 230f;
                Heading(values[i], 58f, new Vector2(x, 205f), UiKit.Gold);
                Line(names[i], 26f, new Vector2(x, 152f), UiKit.Ash);
            }

            ShowVerdict();
            const float Aside = 470f;
            if (plan.Land != LandId.None)
                Choice(won && campaign?.Spoils != null ? T("Divide the spoils", "Podziel zdobycze") : T("Map of the world", "Mapa świata"), -70f, ShowCampaign, Aside);
            else Choice(T("Dig a new map", "Nowa mapa"), -70f, () => Begin(true), Aside);
            if (CanRepeat) Choice(T("Start this map again", "Ta sama mapa od nowa"), -150f, () => Begin(false), Aside);
            Choice(T("Title screen", "Ekran tytułowy"), -230f, ToTitle, Aside);
            Choice(T("Play report", "Raport z partii"), -310f, () => ShowReport(_game.Logger.Report, () => ShowEnd(outcome)), Aside);
        }

        // ---------------------------------------------------------------- pieces

        void Open(float darkness)
        {
            if (_page != null) Destroy(_page.gameObject);

            GameHud.MenuOpen = true;
            _game.Rig.Locked = true;
            _opened = Time.unscaledTime;
            _page = UiKit.Fill(_canvas, "Menu page");
            _group = _page.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            UiKit.Paint(UiKit.Fill(_page, "Shade"), null, Sweet ? new Color(0.20f, 0.06f, 0.17f, 1f - (1f - darkness) * 0.7f) : new Color(0.02f, 0.01f, 0.012f, darkness), true);
            UiKit.Shadowed(UiKit.Label(UiKit.Rect(_page, "Version", new Vector2(1f, 0f), new Vector2(-24f, 14f), new Vector2(500f, 32f)),
                                       T("Version ", "Wersja ") + Application.version, 21f, UiKit.Ash, TextAlignmentOptions.Right));
        }

        void Close()
        {
            if (_page != null) Destroy(_page.gameObject);
            _page = null;
            _group = null;
            _title = false;
            GameHud.MenuOpen = false;
            _game.Rig.Locked = _game.Rig.Orbiting = false;
            GameClock.Stopped = false;
        }

        void Begin(bool newMap)
        {
            if (!newMap && RunSettings.Land != LandId.None)
            {
                March(RunSettings.Land);
                return;
            }

            RunSettings.Land = LandId.None;
            if (newMap)
            {
                RunSettings.NewMap();
                RunSettings.Day = 0;
            }

            RunSettings.Started = true;
            _game.Director.Restart();
        }

        /// <summary>A land that is won is not there to be won twice.</summary>
        bool CanRepeat => _game.Plan.Land == LandId.None || RunSettings.Campaign != null && RunSettings.Campaign.CanEnter(_game.Plan.Land);

        void ToWorld()
        {
            RunSettings.OpenWorld = true;
            ToTitle();
        }

        void ToTitle()
        {
            if (!_title) _game.Save(SaveGame.AutoSlot(_game.Plan));
            RunSettings.Started = false;
            RunSettings.Seed = RunSettings.ClassicSeed;
            _game.Director.Restart();
        }

        TextMeshProUGUI Heading(string text, float size, Vector2 at, Color colour) => UiKit.Shadowed(UiKit.Label(
            UiKit.Rect(_page, "Heading", new Vector2(0.5f, 0.5f), at, new Vector2(1500f, size * 1.4f)),
            text, size, colour, TextAlignmentOptions.Center, true), Mathf.Max(2f, size * 0.035f));

        /// <summary>One line of text. One too long for the page gets smaller, so it never wraps onto the line below.</summary>
        void Line(string text, float size, Vector2 at, Color colour)
        {
            var label = UiKit.Shadowed(UiKit.Label(
                UiKit.Rect(_page, "Line", new Vector2(0.5f, 0.5f), at, new Vector2(1500f, size * 1.6f)),
                text, size, colour, TextAlignmentOptions.Center));
            label.fontSizeMax = size;
            label.fontSizeMin = size * 0.6f;
            label.enableAutoSizing = true;
        }

        void Choice(string text, float y, System.Action click, float x = 0f) => UiKit.Button(
            UiKit.Rect(_page, text, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(460f, 68f)), text, 32f, click);

        void Controls(float y)
        {
            Line(T("Left mouse digs, builds, casts and lifts creatures. Right mouse undoes, drops and slaps.", "Lewy przycisk myszy kopie, buduje, rzuca czary i podnosi stwory. Prawy cofa, upuszcza i daje klapsa."), 25f, new Vector2(0f, y), UiKit.Bone);
            Line(T("WASD or screen edge to move, Q and E to turn, wheel to zoom, Tab for speed, Esc for the menu.", "Kamerę przesuwasz klawiszami WASD, obracasz Q i E, przybliżasz kółkiem. Tab zmienia tempo, Esc otwiera menu."), 25f, new Vector2(0f, y - 38f), UiKit.Ash);
        }

        void Volume(float y)
        {
            Line(T("Volume", "Głośność"), 27f, new Vector2(-190f, y), UiKit.Bone);
            for (int i = 0; i <= 5; i++)
            {
                float level = i / 5f;
                var rect = UiKit.Rect(_page, "Volume " + i, new Vector2(0.5f, 0.5f), new Vector2(-90f + i * 58f, y), new Vector2(50f, 44f));
                var button = UiKit.Button(rect, i.ToString(), 24f, null);
                button.Clicked = () =>
                {
                    Soundscape.Volume = level;
                    foreach (var other in _page.GetComponentsInChildren<UiButton>()) TintVolume(other);
                };
                TintVolume(button);
            }

            var music = UiKit.Button(UiKit.Rect(_page, "Music", new Vector2(0.5f, 0.5f), new Vector2(345f, y), new Vector2(200f, 44f)), "", 24f, null);
            void Name() => music.Caption.text = Soundscape.Music ? T("Music: on", "Muzyka: tak") : T("Music: off", "Muzyka: nie");
            music.Clicked = () =>
            {
                Soundscape.Music = !Soundscape.Music;
                Name();
            };
            Name();
        }

        static void TintVolume(UiButton button)
        {
            if (!button.name.StartsWith("Volume ")) return;
            int level = button.name[button.name.Length - 1] - '0';
            button.Tint = level == Mathf.RoundToInt(Soundscape.Volume * 5f) ? new Color(2.1f, 1.45f, 0.75f) : Color.white;
        }
    }
}
