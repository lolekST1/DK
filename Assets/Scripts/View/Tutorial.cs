using System;
using TMPro;
using UnityEngine;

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

        struct Step
        {
            public string Title, Text;
            public Func<bool> Done;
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

            _steps = new[]
            {
                new Step { Title = "Dig", Done = () => game.Grid.StandingBlocks <= rock - 6,
                    Text = "Hold the left button and drag over the rock. Your imps will dig out whatever you mark, and rock that glitters has gold in it." },
                new Step { Title = "Somewhere for the gold", Done = () => rooms.CountOf(RoomType.Treasury) >= 3,
                    Text = "Press 2 and paint a treasury on open floor, three tiles or more. Imps carry gold there, and with no room for it the gold stays where it fell." },
                new Step { Title = "Beds", Done = () => rooms.LairCount >= 3,
                    Text = "Press 3 and paint a lair. Every creature wants a tile of its own before it will move in, and only sleep closes its wounds." },
                new Step { Title = "Food", Done = () => rooms.CountOf(RoomType.Hatchery) >= 3,
                    Text = "Press 4 for a hatchery. Hungry creatures turn sour, and sour creatures leave. A big hatchery also draws Shellbacks." },
                new Step { Title = "The portal", Done = () => game.Creatures.PortalConnected,
                    Text = "Your creatures come through a portal somewhere in the rock. The map in the corner shows roughly where it is, so dig towards it." },
                new Step { Title = "A library", Done = () => rooms.CountOf(RoomType.Library) >= 2,
                    Text = "Press 6 for a library. Every tile of it can bring a Scribe, and Scribes work out the tools that are still dark in the bar below." },
                new Step { Title = "Choose what to learn", Done = () => game.Research.KnownCount > 0,
                    Text = "Click any dark tool to have it studied next. Lightning is quick relief, a workshop gives you doors and traps, and training makes few creatures worth many." },
                new Step { Title = "Hold the line", Done = () => game.Heroes.WavesSent > 0 && game.Heroes.HeroCount == 0,
                    Text = "Raids come through the hero gate, and the faces over the map tell you who is next. Left click lifts a creature and right click drops it, so put them where the heroes are." },
                new Step { Title = "The rest is yours", Done = () => (_farewell += Time.unscaledDeltaTime) > FarewellSeconds,
                    Text = "Wages fall due every minute and a half. After ten raids the High Marshal comes for the heart himself, and killing him wins the dungeon." },
            };

            // Under the purse, on the side of the screen nothing else uses.
            _panel = UiKit.Rect(hud.Root, "Guidance", new Vector2(0f, 1f), new Vector2(18f, -246f), new Vector2(400f, 262f));
            UiKit.Paint(_panel, UiKit.Panel, Color.white, true);
            _title = UiKit.Label(UiKit.Rect(_panel, "Title", new Vector2(0f, 1f), new Vector2(20f, -14f), new Vector2(360f, 40f)),
                                 "", 30f, UiKit.Gold, TextAlignmentOptions.Left, true);
            _text = UiKit.Label(UiKit.Rect(_panel, "Text", new Vector2(0f, 1f), new Vector2(20f, -56f), new Vector2(362f, 150f)),
                                "", 23f, UiKit.Bone, TextAlignmentOptions.TopLeft);
            UiKit.Button(UiKit.Rect(_panel, "Skip", new Vector2(1f, 0f), new Vector2(-14f, 12f), new Vector2(170f, 42f)), "No more advice", 20f, () => Wanted = false);
            _panel.gameObject.SetActive(false);
        }

        void Update()
        {
            bool show = Wanted && !_game.Director.Finished;
            if (show != _shown)
            {
                _shown = show;
                _panel.gameObject.SetActive(show);
                // Asked for again later on, it runs through whatever has been done already.
                _at = 0;
                _farewell = 0f;
                if (show) Write();
            }

            if (!show || GameHud.MenuOpen || !_steps[_at].Done()) return;

            if (++_at < _steps.Length) Write();
            else Wanted = false;
        }

        void Write()
        {
            _title.text = _steps[_at].Title;
            _text.text = _steps[_at].Text;
        }
    }
}
