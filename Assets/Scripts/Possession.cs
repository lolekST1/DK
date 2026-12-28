using System;
using UnityEngine;

namespace DK
{
    /// <summary>Anything of the player's that can be walked about from the inside.</summary>
    public interface IPossessable : IGrabbable
    {
        /// <summary>The player is in there, and it is still alive.</summary>
        bool IsPossessed { get; }

        /// <summary>From here on it does nothing by itself, until <see cref="Release"/>.</summary>
        void Possess();
        void Release();

        /// <summary>Turns it to face <paramref name="yaw"/> and walks it: x is sideways, y is ahead.</summary>
        void Steer(Vector2 move, float yaw, float dt);

        /// <summary>One blow at whatever is in front of it. True when it landed on anything.</summary>
        bool StrikeAhead(float force);

        /// <summary>Counts up with every blow, so the view can animate each one.</summary>
        int Swings { get; }
    }

    /// <summary>
    /// The player inside one of the creatures, or an imp. It hits harder than it would by itself and goes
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
        public IPossessable Body { get; private set; }

        public bool IsActive { get; private set; }

        /// <summary>Raised on the way in with true and on the way out with false. The body may be gone by then.</summary>
        public event Action<bool> Changed;

        public void Configure(ResourceManager economy) => _economy = economy;

        public bool CanEnter(IPossessable creature) => !IsActive && creature != null && creature.CanBeGrabbed && _economy.Gold >= LeastGold;

        public bool Enter(IPossessable creature)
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

            // The cast is what lets Unity say that the body is gone.
            if (Body as Component != null) Body.Release();
            Body = null;
            IsActive = false;
            Changed?.Invoke(false);
        }

        void Update()
        {
            if (!IsActive) return;

            // Dead, or so angry that not even this holds it.
            if (Body as Component == null || !Body.IsPossessed)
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

        /// <summary>How near a wall a body can get, in tiles.</summary>
        const float Girth = 0.24f;

        /// <summary>Faces <paramref name="yaw"/> and goes so far that way, sliding along what cannot be walked through.</summary>
        public static void Walk(GridManager grid, Transform body, Vector2 move, float yaw, float distance)
        {
            body.rotation = Quaternion.Euler(0f, yaw, 0f);
            move = Vector2.ClampMagnitude(move, 1f);
            var step = body.rotation * new Vector3(move.x, 0f, move.y) * distance;

            // Never more than a fraction of a tile at once, or a slow frame walks through a wall.
            int parts = Mathf.Max(1, Mathf.CeilToInt(step.magnitude / 0.2f));
            for (int i = 0; i < parts; i++)
            {
                var at = body.position;
                if (Fits(grid, at + new Vector3(step.x / parts, 0f, 0f))) at.x += step.x / parts;
                if (Fits(grid, at + new Vector3(0f, 0f, step.z / parts))) at.z += step.z / parts;
                body.position = at;
            }
        }

        static bool Fits(GridManager grid, Vector3 at) =>
            grid.IsWalkable(grid.WorldToCell(at + new Vector3(Girth, 0f, Girth))) && grid.IsWalkable(grid.WorldToCell(at + new Vector3(-Girth, 0f, Girth))) &&
            grid.IsWalkable(grid.WorldToCell(at + new Vector3(Girth, 0f, -Girth))) && grid.IsWalkable(grid.WorldToCell(at + new Vector3(-Girth, 0f, -Girth)));
    }
}
