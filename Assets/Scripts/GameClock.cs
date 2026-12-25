using UnityEngine;

namespace DK
{
    /// <summary>
    /// How fast the world runs. The one place that touches the timescale, because a menu, the
    /// end of a run and the speed button all want a say in it. Static, like
    /// <see cref="RunSettings"/>: the speed the player likes outlives the run.
    /// </summary>
    public static class GameClock
    {
        public const int Fastest = 3;

        static bool _stopped;

        public static int Speed { get; private set; } = 1;

        public static bool Stopped
        {
            get => _stopped;
            set
            {
                _stopped = value;
                Apply();
            }
        }

        public static void SetSpeed(int speed)
        {
            Speed = Mathf.Max(1, Mathf.Min(Fastest, speed));
            Apply();
        }

        /// <summary>Round and round, for a single key.</summary>
        public static void NextSpeed() => SetSpeed(Speed % Fastest + 1);

        static void Apply() => Time.timeScale = _stopped ? 0f : Speed;
    }
}
