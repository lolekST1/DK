using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DK
{
    public enum Outcome
    {
        Playing,
        Won,
        Lost,
    }

    /// <summary>
    /// Watches the two things that end a run: the dungeon heart falling, and the High
    /// Marshal dying in it. Everything else in the game is indifferent to who is winning, which is
    /// why this is a separate component and not a flag threaded through the managers.
    ///
    /// Stopping the world is done with the timescale rather than by disabling every AI in the
    /// scene: it is one line, it cannot miss anything that gets added later, and a frozen
    /// dungeon behind the result is the correct picture of what just happened.
    /// </summary>
    public class GameDirector : MonoBehaviour
    {
        public Outcome Result => _state.Result;

        /// <summary>Seconds this run has been played for.</summary>
        public float Elapsed => _state.Elapsed;

        public bool Finished => Result != Outcome.Playing;

        /// <summary>Raised once when the run ends.</summary>
        public event Action<Outcome> Ended;

        DungeonHeart _heart;
        HeroManager _heroes;
        GameState _state = new GameState();

        ResourceManager _economy;

        public void Configure(DungeonHeart heart, HeroManager heroes, GameState state = null, ResourceManager economy = null)
        {
            _economy = economy;
            if (state != null) _state = state;
            _heart = heart;
            _heroes = heroes;

            if (_heart != null) _heart.Destroyed += OnHeartDestroyed;
        }

        void OnDestroy()
        {
            if (_heart != null) _heart.Destroyed -= OnHeartDestroyed;

            // Never leave the next run frozen because this one ended.
            if (Finished) GameClock.Stopped = false;
        }

        void Update()
        {
            if (Finished) return;

            _state.Elapsed += Time.deltaTime;

            // Losing is event-driven; winning is a state nobody raises an event for, because
            // the Lord is just another hero as far as the roster is concerned.
            if (_heroes != null && _heroes.LordDefeated) Finish(Outcome.Won);
            else if (_state.Map.Goal == Goal.HoardGold && _economy != null && _economy.Gold >= _state.Map.GoalAmount) Finish(Outcome.Won);
        }

        /// <summary>
        /// Reloads the scene, which is the whole restart: every manager, room, creature and
        /// material is built in <see cref="GameBootstrap"/>'s Awake, so there is no state to
        /// unwind by hand. The timescale has to go back first — the scene loads either way,
        /// but the new run would open frozen.
        /// </summary>
        public void Restart()
        {
            GameClock.Stopped = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void OnHeartDestroyed() => Finish(Outcome.Lost);

        /// <summary>Ends the run. Public so tests do not have to stage a whole siege.</summary>
        public void Finish(Outcome outcome)
        {
            if (Finished || outcome == Outcome.Playing) return;

            _state.Result = outcome;
            GameClock.Stopped = true;
            Ended?.Invoke(outcome);
        }
    }
}
