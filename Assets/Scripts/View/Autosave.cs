using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>
    /// Writes the run down every few minutes of play, and whenever the player looks away: in a
    /// browser that is the last moment there is before the tab is gone.
    /// </summary>
    public class Autosave : MonoBehaviour
    {
        GameBootstrap _game;
        GameHud _hud;
        float _next;
        bool _complained;

        public void Configure(GameBootstrap game, GameHud hud)
        {
            _game = game;
            _hud = hud;
            _next = game.Director.Elapsed + SaveGame.SecondsBetweenAutosaves;

            // There is nothing to go back to, and going back a minute to undo it would be cheating.
            game.Director.Ended += _ => SaveGame.Forget(SaveGame.AutoSlot(game.Plan));
        }

        void Update()
        {
            if (_game.Director.Elapsed >= _next) Write();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && _game != null && _game.Director.Elapsed > 20f) Write();
        }

        void Write()
        {
            if (_game.Director.Finished) return;

            _next = _game.Director.Elapsed + SaveGame.SecondsBetweenAutosaves;
            if (_game.Save(SaveGame.AutoSlot(_game.Plan)) || _complained) return;

            _complained = true;
            _hud.Say(T("This browser will not keep saved games", "Ta przeglądarka nie pozwala zapisywać gry"), UiKit.Blood);
        }
    }
}
