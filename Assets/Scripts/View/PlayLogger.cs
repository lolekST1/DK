using UnityEngine;

namespace DK
{
    /// <summary>Tells the <see cref="PlayLog"/> what only Unity knows, and keeps the report where a closed tab cannot take it.</summary>
    public class PlayLogger : MonoBehaviour
    {
        const float SecondsBetween = 60f;

        PlayLog _log;
        GameDirector _director;
        float _next = SecondsBetween;

        public string Report => _log.Report(Application.version, Screen.width, Screen.height);

        public void Configure(PlayLog log, GameDirector director)
        {
            _log = log;
            _director = director;
            director.Ended += _ => Keep();
        }

        void Update()
        {
            bool acted = Input.anyKey || Input.mouseScrollDelta.y != 0f;
            _log.Tick(Time.unscaledDeltaTime, acted, !GameHud.MenuOpen && !GameClock.Stopped && Application.isFocused);
            if (_director.Finished || (_next -= Time.unscaledDeltaTime) > 0f) return;

            Keep();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && _log != null) Keep();
        }

        public void Keep()
        {
            _next = SecondsBetween;
            PlayLog.Keep(Report);
        }
    }
}
