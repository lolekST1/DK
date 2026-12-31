using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DK
{
    /// <summary>
    /// In the candy look, whatever text is clicked is read out, for players who cannot read yet.
    /// A button reads everything written on it, and a tool its description, before it does its job.
    /// </summary>
    // Ahead of the event system (-1000), which carries out a quick click at once and may take the page away.
    [DefaultExecutionOrder(-1100)]
    public class ReadAloud : MonoBehaviour
    {
        /// <summary>How far beside the letters a click still counts, in units of the canvas.</summary>
        const float Slack = 8f;

        /// <summary>What is left of the music and the sounds while something is being read.</summary>
        const float Hushed = 0.2f;

        GameBootstrap _game;
        GameHud _hud;
        OutingPages _outings;
        readonly List<RaycastResult> _hits = new List<RaycastResult>();
        readonly List<TMP_Text> _texts = new List<TMP_Text>();

        public void Configure(GameBootstrap game, GameHud hud, OutingPages outings)
        {
            _game = game;
            _hud = hud;
            _outings = outings;
            Speech.Prepare();
        }

        void Update()
        {
            // The voice is always at its full strength, and no louder than that, so the game makes room for it.
            float wanted = Soundscape.Volume * (Speech.IsSpeaking ? Hushed : 1f);
            AudioListener.volume = Mathf.MoveTowards(AudioListener.volume, wanted, Time.unscaledDeltaTime * 2f);

            // On the way down: by the time the button is let go the page may be gone.
            if (!Input.GetMouseButtonDown(0) || _game.Dungeon.Possession.IsActive || EventSystem.current == null) return;

            _hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = Input.mousePosition }, _hits);
            if (_hits.Count == 0) return;

            string text = TextAt(_hits[0].gameObject.transform);
            if (text != null && Soundscape.Volume > 0f) Speech.Say(text);
        }

        string TextAt(Transform hit)
        {
            var button = hit.GetComponentInParent<UiButton>();
            if (button != null)
            {
                if ((_hud.TipOf(button) ?? (_outings != null ? _outings.TipOf(button) : null)) is string tip) return tip;

                button.GetComponentsInChildren(_texts);
                _texts.RemoveAll(t => !t.enabled || string.IsNullOrWhiteSpace(t.text));
                return _texts.Count > 0 ? string.Join("\n", _texts.ConvertAll(t => t.text)) : null;
            }

            // Labels let clicks through, so they are looked for on the same page as what was hit.
            var page = hit;
            while (page.parent != null && page.parent != _hud.Canvas) page = page.parent;
            page.GetComponentsInChildren(_texts);
            // The play report is the one text that scrolls. Nobody wants minutes of numbers, and the voice may come from the internet.
            for (int i = _texts.Count - 1; i >= 0; i--)
                if (_texts[i].enabled && _texts[i].GetComponentInParent<ScrollRect>() == null && IsOn(_texts[i])) return _texts[i].text;

            return null;
        }

        /// <summary>Goes by the letters: many labels are as wide as the screen.</summary>
        static bool IsOn(TMP_Text text)
        {
            if (string.IsNullOrWhiteSpace(text.text)) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(text.rectTransform, Input.mousePosition, null, out var at)) return false;

            var letters = text.textBounds;
            letters.Expand(Slack * 2f);
            return letters.Contains(new Vector3(at.x, at.y, letters.center.z));
        }
    }
}
