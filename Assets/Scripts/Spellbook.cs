using System;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    public enum Spell
    {
        Lightning,
        Heal,
        Rally,
        SummonImp,
    }

    /// <summary>
    /// Four ways to turn gold into something happening right now. Everything else the player
    /// buys is slow — a lair, a level, another creature — so a raid that had already started
    /// was a thing to watch. Costs are set so that magic patches a hole in a garrison and does
    /// not replace one: burning down the Lord with lightning alone costs more than housing
    /// everybody who would have beaten him.
    /// </summary>
    public class Spellbook : MonoBehaviour
    {
        public const int LightningDamage = 45;
        public const int LightningRadius = 1;
        public const int HealAmount = 40;
        public const int HealRadius = 2;
        public const int MaxImps = 12;

        public static readonly Spell[] All = { Spell.Lightning, Spell.Heal, Spell.Rally, Spell.SummonImp };

        GridManager _grid;
        ResourceManager _economy;
        HeroManager _heroes;
        CreatureManager _creatures;
        Exploration _exploration;
        Research _research;
        Func<int> _impCount;
        Action<Vector2Int> _summonImp;
        SpellData _data = new SpellData();

        /// <summary>Raised when a spell goes off, with the tile it was aimed at.</summary>
        public event Action<Spell, Vector2Int> WasCast;

        public void Configure(GridManager grid, ResourceManager economy, HeroManager heroes,
                              CreatureManager creatures, Exploration exploration,
                              Func<int> impCount, Action<Vector2Int> summonImp, Research research = null, SpellData data = null)
        {
            _data = data ?? new SpellData();
            _research = research;
            _grid = grid;
            _economy = economy;
            _heroes = heroes;
            _creatures = creatures;
            _exploration = exploration;
            _impCount = impCount;
            _summonImp = summonImp;
            if (_data.StartingImps < 0) _data.StartingImps = impCount();
        }

        void Update()
        {
            for (int i = 0; i < _data.Cooldowns.Length; i++)
                _data.Cooldowns[i] = Mathf.Max(0f, _data.Cooldowns[i] - Time.deltaTime);
        }

        /// <summary>See <see cref="MapPlan.Castle"/>.</summary>
        public bool FreeRally;

        /// <summary>Each extra imp costs more than the last, so a crew is bought and not farmed.</summary>
        public int CostOf(Spell spell)
        {
            switch (spell)
            {
                case Spell.Lightning: return 60;
                case Spell.Heal: return 50;
                case Spell.Rally: return FreeRally ? 0 : 30;
                default: return 150 + 50 * Mathf.Max(0, _impCount() - _data.StartingImps);
            }
        }

        public static float CooldownOf(Spell spell) =>
            spell == Spell.Lightning ? 3f : spell == Spell.Heal ? 5f : spell == Spell.Rally ? 12f : 2f;

        /// <summary>1 straight after casting, 0 when ready.</summary>
        public float CooldownLeft(Spell spell) => _data.Cooldowns[(int)spell] / CooldownOf(spell);

        /// <summary>Whether it could be cast here, and why not when it could not.</summary>
        public bool CanCast(Spell spell, Vector2Int cell, out string reason)
        {
            if (_research != null && Research.Needs(spell, out var topic) && !_research.Knows(topic)) reason = T("the library has not worked it out yet", "biblioteka jeszcze tego nie opracowała");
            else if (_exploration != null && !_exploration.IsExplored(cell)) reason = T("cannot see into the dark", "ciemność niczego nie zdradza");
            else if (!_grid.IsConnectedToBase(cell)) reason = T("needs dug-out floor", "tu trzeba najpierw wykopać podłogę");
            else if (_data.Cooldowns[(int)spell] > 0f) reason = T("still recovering", "czar jeszcze nie odzyskał mocy");
            else if (spell == Spell.SummonImp && _impCount() >= MaxImps) reason = T("the crew is as large as it gets", "więcej chochlików już się nie zmieści");
            else if (_economy.Gold < CostOf(spell)) reason = T($"needs {CostOf(spell)} gold", $"potrzeba {CostOf(spell)} sztuk złota");
            else reason = null;

            return reason == null;
        }

        public bool Cast(Spell spell, Vector2Int cell)
        {
            if (!CanCast(spell, cell, out _) || !_economy.TrySpend(CostOf(spell))) return false;

            _data.Cooldowns[(int)spell] = CooldownOf(spell);

            switch (spell)
            {
                case Spell.Lightning:
                    // Backwards: a hero can leave the battlefield from inside its own TakeDamage. Stone does not mind lightning.
                    for (int i = _heroes.Battlefield.Combatants.Count - 1; i >= 0; i--)
                    {
                        var enemy = _heroes.Battlefield.Combatants[i];
                        if (enemy.Side != Side.Dungeon && !enemy.IsStructure && Within(enemy.Cell, cell, LightningRadius))
                            enemy.TakeDamage(LightningDamage, null);
                    }
                    break;

                case Spell.Heal:
                    for (int i = 0; i < _creatures.Creatures.Count; i++)
                    {
                        var creature = _creatures.Creatures[i];
                        if (creature != null && !creature.IsHeld && Within(creature.CurrentCell, cell, HealRadius))
                            creature.Heal(HealAmount);
                    }
                    break;

                case Spell.Rally:
                    // Round the spot rather than all on top of it.
                    for (int i = 0; i < _creatures.Creatures.Count; i++)
                    {
                        var creature = _creatures.Creatures[i];
                        var spot = new Vector2Int(cell.x + i % 3 - 1, cell.y + i / 3 % 3 - 1);
                        if (creature != null) creature.Rally(_grid.IsConnectedToBase(spot) ? spot : cell);
                    }
                    break;

                default:
                    _summonImp(cell);
                    break;
            }

            WasCast?.Invoke(spell, cell);
            return true;
        }

        static bool Within(Vector2Int a, Vector2Int b, int radius) =>
            Mathf.Abs(a.x - b.x) <= radius && Mathf.Abs(a.y - b.y) <= radius;
    }
}
