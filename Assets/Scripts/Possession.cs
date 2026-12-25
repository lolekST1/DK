using System;
using UnityEngine;

namespace DK
{
    /// <summary>
    /// The player inside one of the creatures. It hits harder than it would by itself and goes
    /// where it is told, and there is a price twice over: gold for every second, and nobody
    /// giving orders to the rest of the dungeon meanwhile. If it dies, the player is out.
    /// </summary>
    public class Possession : MonoBehaviour
    {
        public const float GoldPerSecond = 2f;

        /// <summary>Less than this in the vault and it is not worth going in.</summary>
        public const int LeastGold = 20;

        /// <summary>What a blow is worth with the player behind it.</summary>
        public const float Force = 1.5f;

        ResourceManager _economy;
        float _owed;

        /// <summary>Whoever the player is inside, or null.</summary>
        public CreatureAI Body { get; private set; }

        public bool IsActive { get; private set; }

        /// <summary>Raised on the way in with true and on the way out with false. The body may be gone by then.</summary>
        public event Action<bool> Changed;

        public void Configure(ResourceManager economy) => _economy = economy;

        public bool CanEnter(CreatureAI creature) => !IsActive && creature != null && creature.CanBeGrabbed && _economy.Gold >= LeastGold;

        public bool Enter(CreatureAI creature)
        {
            if (!CanEnter(creature)) return false;

            _owed = 0f;
            Body = creature;
            IsActive = true;
            creature.Possess();
            Changed?.Invoke(true);
            return true;
        }

        public void Leave()
        {
            if (!IsActive) return;

            if (Body != null) Body.Release();
            Body = null;
            IsActive = false;
            Changed?.Invoke(false);
        }

        void Update()
        {
            if (!IsActive) return;

            // Dead, or so angry that not even this holds it.
            if (Body == null || !Body.IsAlive || Body.State != CreatureState.Possessed)
            {
                Leave();
                return;
            }

            _owed += GoldPerSecond * Time.deltaTime;
            if (_owed < 1f) return;

            int due = Mathf.FloorToInt(_owed);
            _owed -= due;
            if (!_economy.TrySpend(due)) Leave();
        }
    }
}
