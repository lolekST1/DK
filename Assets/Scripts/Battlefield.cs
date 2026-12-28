using System;
using System.Collections.Generic;
using UnityEngine;

namespace DK
{
    public enum Side
    {
        Dungeon,
        Hero,

        /// <summary>The other keeper's, on a map that has one.</summary>
        Rival,
    }

    /// <summary>
    /// What it takes to be worth hitting. Keeping creatures and heroes behind one interface is
    /// what stops <see cref="CreatureAI"/> and <see cref="HeroAI"/> having to know about each
    /// other at all — they only ever ask the battlefield who the nearest enemy is.
    /// </summary>
    public interface ICombatant
    {
        /// <summary>What it goes by in a save. Never 0, which is nobody.</summary>
        int Id { get; }

        Side Side { get; }
        Vector2Int Cell { get; }
        Vector3 Position { get; }
        bool IsAlive { get; }

        /// <summary>
        /// True for things that stand still and never swing back, like the dungeon heart.
        /// Enemy searches skip them by default: a knight is here for the gold and should not
        /// stop to hack at the masonry, and a creature has nothing to find in one at all.
        /// </summary>
        bool IsStructure { get; }

        void TakeDamage(int amount, ICombatant from);
    }

    /// <summary>
    /// The roster of everything that can fight, and the one place that answers "who is near
    /// enough to hit". Imps are not on it: they dig and run errands, and a keeper whose
    /// workforce could be killed would need a whole replacement policy the prototype does not
    /// have yet. When the heart is about to go they hit all the same, see <see cref="DungeonHeart.Besieger"/>.
    /// </summary>
    public class Battlefield : MonoBehaviour
    {
        readonly List<ICombatant> _combatants = new List<ICombatant>();

        public IReadOnlyList<ICombatant> Combatants => _combatants;

        public void Register(ICombatant combatant)
        {
            if (!_combatants.Contains(combatant)) _combatants.Add(combatant);
        }

        public void Unregister(ICombatant combatant) => _combatants.Remove(combatant);

        /// <summary>
        /// Whether it can still be fought. A creature lifted off the floor by the player is
        /// alive and not on the battlefield, and whoever was swinging at it has to let go.
        /// </summary>
        public bool IsPresent(ICombatant combatant) => _combatants.Contains(combatant);

        /// <summary>Whoever goes by this number, or null when they are not here.</summary>
        public ICombatant Find(int id) => _combatants.Find(c => c.Id == id);

        /// <summary>Who is here and in what order, which is what settles a tie over who is nearest.</summary>
        public void Store(List<int> order)
        {
            order.Clear();
            foreach (var combatant in _combatants) order.Add(combatant.Id);
        }

        /// <summary>Puts everybody back in the order they were stored in.</summary>
        public void Resume(List<int> order) =>
            _combatants.Sort((a, b) => order.IndexOf(a.Id).CompareTo(order.IndexOf(b.Id)));

        /// <summary>Raised on every blow landed. Carries who took it and how much.</summary>
        public event Action<ICombatant, int> HitLanded;

        public void ReportHit(ICombatant victim, int amount) => HitLanded?.Invoke(victim, amount);

        public int CountOf(Side side)
        {
            int count = 0;
            for (int i = 0; i < _combatants.Count; i++)
                if (_combatants[i].IsAlive && _combatants[i].Side == side) count++;

            return count;
        }

        /// <summary>
        /// How far off keepers' creatures notice each other. Heroes make for the vault, and everybody
        /// comes running; two garrisons each at home would otherwise never leave one another alone.
        /// </summary>
        public const int FeudRange = 9;

        /// <summary>Whether there is anybody at all to fight, or a heart to break.</summary>
        public bool HasEnemyOf(Side side)
        {
            for (int i = 0; i < _combatants.Count; i++)
                if (_combatants[i].Side != side && _combatants[i].IsAlive && (!_combatants[i].IsStructure || _combatants[i] is DungeonHeart)) return true;

            return false;
        }

        public bool TryFindNearestEnemy(ICombatant self, int range, out ICombatant enemy) =>
            TryFindNearestEnemy(self, range, false, out enemy);

        /// <summary>
        /// Nearest living enemy within range, by manhattan distance on the grid. Range is in
        /// tiles; pass <see cref="int.MaxValue"/> for "anywhere in the dungeon". Structures
        /// only turn up when asked for, so only what came to besiege one goes looking.
        /// </summary>
        public bool TryFindNearestEnemy(ICombatant self, int range, bool includeStructures,
                                        out ICombatant enemy, Predicate<ICombatant> within = null)
        {
            enemy = null;
            int best = int.MaxValue;

            var from = self.Cell;

            for (int i = 0; i < _combatants.Count; i++)
            {
                var candidate = _combatants[i];
                if (candidate.Side == self.Side || !candidate.IsAlive) continue;
                if (candidate.IsStructure && !includeStructures) continue;

                var cell = candidate.Cell;
                int distance = Mathf.Abs(cell.x - from.x) + Mathf.Abs(cell.y - from.y);
                if (distance > range || distance >= best) continue;
                if (distance > FeudRange && (self.Side == Side.Rival || candidate.Side == Side.Rival)) continue;
                if (within != null && !within(candidate)) continue;

                best = distance;
                enemy = candidate;
            }

            return enemy != null;
        }

        /// <summary>Adjacent, or on the same tile.</summary>
        public static bool InReach(ICombatant a, ICombatant b) => InReach(a, b, 1);

        /// <summary>Within so many steps, rock or no rock. Whoever throws things checks the line too.</summary>
        public static bool InReach(ICombatant a, ICombatant b, int range)
        {
            var one = a.Cell;
            var two = b.Cell;
            return Mathf.Abs(one.x - two.x) + Mathf.Abs(one.y - two.y) <= range;
        }
    }
}
