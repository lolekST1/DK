using TMPro;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>What has come up, what can be done about it and how long there is to think.</summary>
    public class IncidentPanel : MonoBehaviour
    {
        const float Width = 430f, ButtonHeight = 58f;

        GameBootstrap _game;
        GameHud _hud;
        Vector2Int? _place;
        RectTransform _panel;
        TextMeshProUGUI _clock;
        UiButton[] _options;
        TextMeshProUGUI _why;

        public void Configure(GameBootstrap game, GameHud hud)
        {
            _game = game;
            _hud = hud;
            transform.SetParent(hud.Root, false);
            game.Incidents.Begun += () =>
            {
                Show();
                // The one that is about a spot on the map, and there are half a minute to save it.
                if (game.Incidents.Current == IncidentKind.CaveIn) hud.Say(game.Incidents.Title, UiKit.Blood, _place);
            };
            game.Incidents.Settled += (news, good) =>
            {
                Hide();
                if (!string.IsNullOrEmpty(news)) hud.Say(news, good ? UiKit.Gold : UiKit.Blood, _place);
            };

            if (game.Incidents.Current != IncidentKind.None) Show();
        }

        void Hide()
        {
            if (_panel != null) Destroy(_panel.gameObject);
            _panel = null;
        }

        void Show()
        {
            Hide();
            var incidents = _game.Incidents;
            int count = incidents.OptionCount;
            // Asked for now: by the time it is settled the incident has forgotten.
            _place = incidents.Current == IncidentKind.CaveIn && incidents.Cells.Count > 0 ? incidents.Cells[incidents.Cells.Count / 2]
                   : incidents.Current == IncidentKind.Wanderer ? _game.Rooms.PortalCell
                   : incidents.Current == IncidentKind.Traitor ? _game.Rooms.HeroGateCell : (Vector2Int?)null;
            var top = new Vector2(0.5f, 1f);

            _panel = UiKit.Rect(_hud.Root, "Incident", Vector2.one,
                                new Vector2(-18f, -_hud.GoalBottom - 12f), new Vector2(Width, 232f + count * (ButtonHeight + 8f)));
            UiKit.Paint(_panel, UiKit.Panel, Color.white, true);
            UiKit.Label(UiKit.Rect(_panel, "Title", top, new Vector2(0f, -14f), new Vector2(Width - 40f, 44f)),
                        incidents.Title, 32f, UiKit.Gold, TextAlignmentOptions.Center, true);
            UiKit.Label(UiKit.Rect(_panel, "Story", top, new Vector2(0f, -60f), new Vector2(Width - 44f, 112f)),
                        incidents.Story, 22f, UiKit.Bone, TextAlignmentOptions.Top);

            _options = new UiButton[count];
            for (int i = 0; i < count; i++)
            {
                int option = i, price = incidents.PriceOf(i);
                var rect = UiKit.Rect(_panel, "Option " + i, top, new Vector2(0f, -178f - i * (ButtonHeight + 8f)), new Vector2(Width - 44f, ButtonHeight));
                _options[i] = UiKit.Button(rect, incidents.LabelOf(i) + (price > 0 ? T($", {price} gold", $", {price} zł") : ""), 25f,
                                           () => incidents.Choose(option));
            }

            _clock = UiKit.Label(UiKit.Rect(_panel, "Clock", new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(Width - 44f, 30f)),
                                 "", 20f, UiKit.Ash, TextAlignmentOptions.Center);
        }

        void Update()
        {
            if (_panel == null) return;

            var incidents = _game.Incidents;
            string refusal = null;
            for (int i = 0; i < _options.Length; i++)
            {
                bool can = incidents.CanChoose(i, out var why);
                _options[i].Tint = can ? Color.white : new Color(0.45f, 0.42f, 0.42f);
                if (!can && refusal == null) refusal = incidents.LabelOf(i) + ": " + why;
            }

            int left = Mathf.CeilToInt(incidents.SecondsLeft);
            _clock.text = refusal != null && left % 6 < 3 ? refusal
                : T($"Settles itself in {left} s", $"Za {left} s rozstrzygnie się samo");
        }
    }
}
