using System;
using TMPro;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>
    /// The first map with somebody at your elbow. Each step waits for the thing itself to be
    /// true, however the player got there, so nothing is ever locked and nothing has to be
    /// done twice. Finishing or skipping turns it off until it is asked for from the menu.
    /// </summary>
    public class Tutorial : MonoBehaviour
    {
        const string Key = "dk.guidance";
        const float FarewellSeconds = 25f;

        class Step
        {
            /// <summary>See <see cref="PlayLog.StepName"/>.</summary>
            public int Id;
            public string Text;
            public Func<bool> Done;
            public bool On = true;
        }

        public static bool Wanted
        {
            get => PlayerPrefs.GetInt(Key, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        GameBootstrap _game;
        RectTransform _panel;
        TextMeshProUGUI _title, _text;
        Step[] _steps;
        int _at;
        bool _shown;
        float _farewell;

        public void Configure(GameBootstrap game, GameHud hud)
        {
            _game = game;
            int rock = game.Grid.StandingBlocks;
            var rooms = game.Rooms;

            bool library = !game.Plan.Banned.Contains(RoomType.Library);

            _steps = new[]
            {
                new Step { Id = 0, Done = () => game.Grid.StandingBlocks <= rock - 6 || rooms.CountOf(RoomType.Treasury) > 0,
                    Text = T("Hold the left button and drag over the rock. Your imps will dig out whatever you mark, and rock that glitters has gold in it.", "Przytrzymaj lewy przycisk myszy i przeciągnij po skale, a chochliki wykopią wszystko, co zaznaczysz. Tam, gdzie skała się skrzy, kryje się złoto.") },
                new Step { Id = 1, Done = () => rooms.CountOf(RoomType.Treasury) >= 3,
                    Text = T("Press 2 and paint a treasury on open floor, three tiles or more. Imps carry gold there, and with no room for it the gold stays where it fell.", "Naciśnij 2 i zbuduj na podłodze skarbiec, co najmniej trzy pola. Chochliki znoszą tam złoto, a gdy zabraknie miejsca, zostaje ono na ziemi.") },
                new Step { Id = 2, Done = () => rooms.LairCount >= 3,
                    Text = T("Press 3 and paint a lair. Every creature wants a tile of its own before it will move in, and only sleep closes its wounds.", "Naciśnij 3 i zbuduj legowisko. Każdy stwór wprowadzi się dopiero wtedy, gdy znajdzie własne pole, a jego rany goją się tylko we śnie.") },
                new Step { Id = 3, Done = () => rooms.CountOf(RoomType.Hatchery) >= 3,
                    Text = T("Press 4 for a hatchery. Hungry creatures turn sour, and sour creatures leave. A big hatchery also draws Shellbacks.", "Pod 4 czeka wylęgarnia. Głodne stwory robią się nieznośne i w końcu odchodzą, a duża wylęgarnia przyciąga do tego skorupiaki.") },
                new Step { On = rooms.HasPortal, Id = 4, Done = () => game.Creatures.PortalConnected,
                    Text = T("Your creatures come through a portal somewhere in the rock. The map in the corner shows roughly where it is, so dig towards it.", "Stwory przybywają przez portal ukryty gdzieś w skale. Mapa w rogu ekranu pokazuje z grubsza, gdzie go szukać, więc kop w tamtą stronę.") },
                new Step { On = library, Id = 5, Done = () => rooms.CountOf(RoomType.Library) >= 2,
                    Text = T("Press 6 for a library. Every tile of it can bring a Scribe, and Scribes work out the tools that are still dark in the bar below.", "Naciśnij 6 i zbuduj bibliotekę. Każde jej pole może przyciągnąć skrybę, a skrybowie opracują narzędzia, które na pasku są jeszcze ciemne.") },
                new Step { On = library, Id = 6, Done = () => game.Research.KnownCount > 0,
                    Text = T("Click any dark tool to have it studied next. Lightning is quick relief, a workshop gives you doors and traps, and training makes few creatures worth many.", "Kliknij ciemne narzędzie, żeby skrybowie zajęli się nim najpierw. Piorun ratuje od razu, warsztat daje drzwi i pułapki, a trening sprawia, że kilka stworów wystarczy za tuzin.") },
                new Step { Id = 7, Done = () => game.Heroes.WavesSent > 0 && game.Heroes.HeroCount == 0,
                    Text = T("Raids come through the hero gate, and the faces over the map tell you who is next. Left click lifts a creature and right click drops it, so put them where the heroes are.", "Bohaterowie wchodzą przez swoją bramę, a twarze nad mapą zapowiadają, kto będzie następny. Podnoś stwory lewym przyciskiem i upuszczaj prawym tam, gdzie są potrzebne.") },
                new Step { Id = 8, Done = () => (_farewell += Time.unscaledDeltaTime) > FarewellSeconds,
                    Text = T("Keep gold by for payday, which comes round sooner than it seems. And what wins this dungeon: ", "Odkładaj złoto na wypłaty, bo ich dzień nadchodzi szybciej, niż się wydaje. Twoje zadanie w tym lochu: ") + game.Plan.GoalText + "." },
            };

            // No use asking for what this map does not have.
            _steps = Array.FindAll(_steps, step => step.On);

            // Under the purse, on the side of the screen nothing else uses.
            _panel = UiKit.Rect(hud.Root, "Guidance", new Vector2(0f, 1f), new Vector2(18f, -246f), new Vector2(400f, 262f));
            UiKit.Paint(_panel, UiKit.Panel, Color.white, true);
            _title = UiKit.Label(UiKit.Rect(_panel, "Title", new Vector2(0f, 1f), new Vector2(20f, -14f), new Vector2(360f, 40f)),
                                 "", 30f, UiKit.Gold, TextAlignmentOptions.Left, true);
            _text = UiKit.Label(UiKit.Rect(_panel, "Text", new Vector2(0f, 1f), new Vector2(20f, -56f), new Vector2(362f, 150f)),
                                "", 23f, UiKit.Bone, TextAlignmentOptions.TopLeft);
            UiKit.Button(UiKit.Rect(_panel, "Skip", new Vector2(1f, 0f), new Vector2(-14f, 12f), new Vector2(170f, 42f)), T("No more advice", "Wyłącz porady"), 20f, () => Wanted = false);
            _panel.gameObject.SetActive(false);
        }

        void Update()
        {
            bool show = Wanted && !_game.Director.Finished;
            if (show != _shown)
            {
                _shown = show;
                if (!show && !_game.Director.Finished && _at < _steps.Length) _game.Log.AdviceRefused(_steps[_at].Id);
                _panel.gameObject.SetActive(show);
                // Asked for again later on, it runs through whatever has been done already.
                _at = 0;
                _farewell = 0f;
                if (show) Write();
            }

            if (!show || GameHud.MenuOpen || !_steps[_at].Done()) return;

            if (++_at < _steps.Length) Write();
            else
            {
                _game.Log.AdviceDone();
                Wanted = false;
            }
        }

        void Write()
        {
            _game.Log.Advised(_steps[_at].Id);
            _title.text = PlayLog.StepName(_steps[_at].Id);
            _text.text = _steps[_at].Text;
            // Polish runs longer than English, so the slab is as tall as the advice on it.
            float tall = _text.GetPreferredValues(_text.text, 362f, 0f).y;
            _text.rectTransform.sizeDelta = new Vector2(362f, tall);
            _panel.sizeDelta = new Vector2(400f, tall + 122f);
        }
    }
}
