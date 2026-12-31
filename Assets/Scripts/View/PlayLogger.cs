using UnityEngine;

namespace DK
{
    /// <summary>Tells the <see cref="PlayLog"/> what only Unity knows, and keeps the report where a closed tab cannot take it.</summary>
    public class PlayLogger : MonoBehaviour
    {
        const float SecondsBetween = 60f;

        /// <summary>Shorter than this, nobody has played yet.</summary>
        const float WorthSending = 20f;

        PlayLog _log;
        GameDirector _director;
        float _before;
        float _next = SecondsBetween;

        public string Report => _log.Report(Application.version, Screen.width, Screen.height);

        /// <param name="secret">Set in the Sugar Kingdom, on its level and in its look alike: children play there, and nothing of it is ever sent.</param>
        public void Configure(PlayLog log, GameDirector director, bool secret)
        {
            if (secret) log.Data.Sendable = false;
            _before = log.Data.Real;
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
            string report = Report;
            PlayLog.Keep(report);
            if (_log.Data.Sendable && _log.Data.Real - _before >= WorthSending) Mailbox.Leave(_log.Sitting, report, _director.Finished);
        }
    }
}
