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
    public class GameMenu : MonoBehaviour
    {
        /// <summary>The game's own name, in the one place that shows it.</summary>
        const string GameTitle = "Grimburrow";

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
        }

        void Update()
        {
            if (_group != null) _group.alpha = Mathf.Clamp01((Time.unscaledTime - _opened) * 2.5f);

            if (_game.Director.Finished)
            {
                if (Input.GetKeyDown(KeyCode.R)) Begin(true);
                return;
            }

            if (_title || !Input.GetKeyDown(KeyCode.Escape) && !Input.GetKeyDown(KeyCode.P)) return;

            // Escape backs out of one thing at a time: the tool first, then the game.
            if (_page != null) Close();
            else if (_game.Tools.CurrentTool != PlayerTool.Dig) _game.Tools.SelectTool(PlayerTool.Dig);
            else Pause();
        }

        // ---------------------------------------------------------------- pages

        static string Clock(float seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";

        void ShowTitle()
        {
            Open(0.5f);
            _title = true;
            _game.Rig.Orbiting = true;
            GameClock.Stopped = false;

            var middle = new Vector2(0.5f, 0.5f);
            Heading(GameTitle, 120f, new Vector2(0f, 425f), UiKit.Gold);
            Line(T("Dig deep. Pay well. Leave nobody to tell the tale", "Kop głęboko, płać uczciwie i nie zostawiaj świadków"), 32f, new Vector2(0f, 342f), UiKit.Bone);

            var last = SaveGame.Latest();
            if (last != null)
                UiKit.Button(UiKit.Rect(_page, "Continue", middle, new Vector2(0f, 262f), new Vector2(760f, 72f)),
                             T("Go on: ", "Kontynuuj: ") + MapCatalog.NameOf(last.Map.Kind) + ", " + Clock(last.Elapsed), 34f, () => _game.Load(last));

            var maps = new UiButton[MapCatalog.All.Length];
            void Mark()
            {
                for (int i = 0; i < maps.Length; i++) maps[i].Tint = MapCatalog.All[i] == RunSettings.Map ? new Color(2.1f, 1.45f, 0.75f) : Color.white;
            }

            for (int i = 0; i < maps.Length; i++)
            {
                var kind = MapCatalog.All[i];
                var rect = UiKit.Rect(_page, "Map " + kind, middle, new Vector2((i - (maps.Length - 1) * 0.5f) * 380f, 110f), new Vector2(362f, 190f));
                maps[i] = UiKit.Button(rect, null, 0f, () =>
                {
                    RunSettings.Map = kind;
                    Mark();
                });
                UiKit.Label(UiKit.Rect(rect, "Name", new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(338f, 44f)),
                            MapCatalog.NameOf(kind), 32f, UiKit.Gold, TextAlignmentOptions.Center, true);
                UiKit.Label(UiKit.Rect(rect, "Blurb", new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(324f, 112f)),
                            MapCatalog.BlurbOf(kind), 21f, UiKit.Bone, TextAlignmentOptions.Center);
            }

            Mark();

            var all = new[] { Difficulty.Lazy, Difficulty.Keeper, Difficulty.Overlord };
            for (int i = 0; i < all.Length; i++)
            {
                var difficulty = all[i];
                var entry = Challenge.Get(difficulty);
                var rect = UiKit.Rect(_page, entry.Name, middle, new Vector2((i - 1) * 390f, -145f), new Vector2(364f, 150f));
                UiKit.Button(rect, null, 0f, () =>
                {
                    RunSettings.Difficulty = difficulty;
                    Begin(true);
                });
                UiKit.Label(UiKit.Rect(rect, "Name", new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(330f, 54f)),
                            entry.Name, 42f, UiKit.Gold, TextAlignmentOptions.Center, true);
                UiKit.Label(UiKit.Rect(rect, "Blurb", new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(330f, 66f)),
                            entry.Blurb, 23f, UiKit.Bone, TextAlignmentOptions.Center);
            }

            Line(T("Pick a place to dig, then how the land above will treat you. No two maps come out the same.", "Wybierz miejsce, a potem kliknij, jak potraktuje Cię świat na powierzchni. Żadna mapa się nie powtarza."), 25f, new Vector2(0f, -8f), UiKit.Ash);
            // Named in the language it leads to, for whoever cannot read this one.
            Choice(T("Polski", "English"), -285f, () =>
            {
                RunSettings.ChooseLanguage(!Polish);
                ToTitle();
            });
            Controls(-370f);
        }

        public void Pause() => Pause(null);

        void Pause(string note)
        {
            if (_game.Director.Finished) return;

            Open(0.62f);
            GameClock.Stopped = true;
            Heading(T("Paused", "Pauza"), 92f, new Vector2(0f, 420f), UiKit.Gold);
            Line(MapCatalog.NameOf(_game.Plan.Kind) + ", " + Challenge.Get(_game.Plan.Difficulty).Name + T(", map ", ", mapa ") + _game.Seed + ", " + Clock(_game.Director.Elapsed),
                 27f, new Vector2(0f, 352f), UiKit.Ash);
            Line(_game.Plan.GoalText, 27f, new Vector2(0f, 312f), UiKit.Bone);
            Choice(T("Back to the dungeon", "Wróć do lochu"), 240f, Close);
            Choice(note ?? T("Save the game", "Zapisz grę"), 164f, () => Pause(_game.Save(SaveSlot.Manual) ? T("Saved", "Zapisano") : T("Could not be saved", "Nie udało się zapisać")));
            var saved = SaveGame.Load(SaveSlot.Manual);
            if (saved != null) Choice(T("Load: ", "Wczytaj: ") + Clock(saved.Elapsed), 88f, () => _game.Load(saved));
            else Line(T("Nothing saved yet", "Brak zapisanej gry"), 26f, new Vector2(0f, 88f), UiKit.Ash);
            Choice(T("Dig a new map", "Nowa mapa"), 12f, () => Begin(true));
            Choice(T("Start this map again", "Ta sama mapa od nowa"), -64f, () => Begin(false));
            Choice(T("Title screen", "Ekran tytułowy"), -140f, ToTitle);
            Choice(Tutorial.Wanted ? T("Guidance: on", "Podpowiedzi: tak") : T("Guidance: off", "Podpowiedzi: nie"), -216f, () =>
            {
                Tutorial.Wanted = !Tutorial.Wanted;
                Pause();
            });
            Volume(-296f);
            Controls(-385f);
        }

        void ShowEnd(Outcome outcome)
        {
            Open(0.62f);
            bool won = outcome == Outcome.Won;
            Heading(won ? T("The dungeon is yours", "Loch należy do Ciebie") : T("The heart is broken", "Serce pękło"), 104f, new Vector2(0f, 300f), won ? UiKit.Gold : UiKit.Blood);
            Line(won && !_game.Heroes.LordDefeated ? T("The vault is full, and nobody up there can afford another raid.", "Skarbiec pęka w szwach, a na powierzchni nikogo już nie stać na kolejny najazd.")
                 : won ? T("The High Marshal lies dead in your halls, and nobody is left to send another.", "Wielki Marszałek poległ w Twoich komnatach i nie ma już kto przysłać następnego.") : T("The High Marshal will sleep well tonight.", "Wielki Marszałek będzie dziś spał spokojnie."),
                 34f, new Vector2(0f, 212f), UiKit.Bone);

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
                Heading(values[i], 58f, new Vector2(x, 95f), UiKit.Gold);
                Line(names[i], 26f, new Vector2(x, 42f), UiKit.Ash);
            }

            Choice(T("Dig a new map", "Nowa mapa"), -70f, () => Begin(true));
            Choice(T("Start this map again", "Ta sama mapa od nowa"), -150f, () => Begin(false));
            Choice(T("Title screen", "Ekran tytułowy"), -230f, ToTitle);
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
            UiKit.Paint(UiKit.Fill(_page, "Shade"), null, new Color(0.02f, 0.01f, 0.012f, darkness), true);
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
            if (newMap) RunSettings.NewMap();
            RunSettings.Started = true;
            _game.Director.Restart();
        }

        void ToTitle()
        {
            if (!_title) _game.Save(SaveSlot.Auto);
            RunSettings.Started = false;
            RunSettings.Seed = RunSettings.ClassicSeed;
            _game.Director.Restart();
        }

        TextMeshProUGUI Heading(string text, float size, Vector2 at, Color colour) => UiKit.Shadowed(UiKit.Label(
            UiKit.Rect(_page, "Heading", new Vector2(0.5f, 0.5f), at, new Vector2(1500f, size * 1.4f)),
            text, size, colour, TextAlignmentOptions.Center, true), Mathf.Max(2f, size * 0.035f));

        void Line(string text, float size, Vector2 at, Color colour) => UiKit.Shadowed(UiKit.Label(
            UiKit.Rect(_page, "Line", new Vector2(0.5f, 0.5f), at, new Vector2(1500f, size * 1.6f)),
            text, size, colour, TextAlignmentOptions.Center));

        void Choice(string text, float y, System.Action click) => UiKit.Button(
            UiKit.Rect(_page, text, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(460f, 68f)), text, 32f, click);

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
        }

        static void TintVolume(UiButton button)
        {
            if (!button.name.StartsWith("Volume ")) return;
            int level = button.name[button.name.Length - 1] - '0';
            button.Tint = level == Mathf.RoundToInt(Soundscape.Volume * 5f) ? new Color(2.1f, 1.45f, 0.75f) : Color.white;
        }
    }
}
