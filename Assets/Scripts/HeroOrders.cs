using UnityEngine;

namespace DK
{
    /// <summary>
    /// What a hero is in the dungeon for. <see cref="HeroAI"/> walks, fights and opens doors, and
    /// asks this where to go next: a new reason to be here is a new one of these and not another
    /// flag in the hero. They keep nothing of their own, what an order needs to remember is in
    /// <see cref="HeroData"/>.
    /// </summary>
    public abstract class HeroOrder
    {
        public static readonly HeroOrder Robbery = new RobberyOrder(), Siege = new SiegeOrder(), Guard = new GuardOrder();

        /// <summary>Whether it goes home hurt or laden. Those who may not stay until it is settled.</summary>
        public abstract bool MayLeave { get; }

        /// <summary>It is where it was going. True when that has given it something to do.</summary>
        public abstract bool Arrive(HeroAI who);

        /// <summary>Nothing to do and nobody to fight: where now.</summary>
        public abstract void Decide(HeroAI who);

        /// <summary>Whether this one is any of its business, near or not.</summary>
        public virtual bool Minds(HeroAI who, ICombatant enemy) => true;

        /// <summary>Told of every blow, before it hits back.</summary>
        public virtual void Struck(HeroAI who, ICombatant by) { }
    }

    /// <summary>In for the gold, and for friends in the cells on the way to it.</summary>
    public class RobberyOrder : HeroOrder
    {
        public override bool MayLeave => true;

        public override bool Arrive(HeroAI who) => who.TryFreeCaptive() ? false : who.TryRob();

        public override void Decide(HeroAI who)
        {
            // Nothing left worth stealing. Go home rather than stand in the corridor.
            if (!who.TrySelectCaptive() && !who.TrySelectVault()) who.BeginEscape();
        }
    }

    /// <summary>
    /// No loot, no leaving: it came for the heart and stays until one of them is finished.
    /// Standing still is right if it cannot reach it, because the defenders will come to it,
    /// which is the fight either way.
    /// </summary>
    public class SiegeOrder : HeroOrder
    {
        public override bool MayLeave => false;

        public override bool Arrive(HeroAI who) => who.TrySiegeHeart();

        public override void Decide(HeroAI who)
        {
            if (!who.TryLeaveCorner()) who.TrySiegeHeart();
        }
    }

    /// <summary>
    /// Has a post and keeps it. Goes where it is called, looks round and comes back, and does not
    /// let itself be led away by whoever runs. At its post its wounds close.
    /// </summary>
    public class GuardOrder : HeroOrder
    {
        /// <summary>How far from its place it goes after anybody.</summary>
        public const int Leash = 7;

        const int MendPerDecision = 1;

        public override bool MayLeave => false;

        public override bool Arrive(HeroAI who) => false;

        public override void Decide(HeroAI who)
        {
            if (who.TryReturn()) return;
            if (who.IsCalled) who.KeepWatch();
            else who.Mend(MendPerDecision);
        }

        /// <summary>It sees no further than the nearest wall, which is what makes another way in worth the trouble.</summary>
        public override bool Minds(HeroAI who, ICombatant enemy) =>
            Near(who, enemy) && who.CanGetAt(enemy) && (ReferenceEquals(who.Enemy, enemy) || who.Sees(enemy));

        /// <summary>How far a guard under attack is heard by the others.</summary>
        const int Shout = 4;

        /// <summary>Nobody at a post fights alone, and whoever shoots at one from out there has to be seen to all the same.</summary>
        public override void Struck(HeroAI who, ICombatant by)
        {
            if (!who.CanGetAt(by)) return;
            if (!Near(who, by)) who.Call(by.Cell);
            foreach (var other in who.Company)
                if (other is HeroAI { IsGuard: true, IsCalled: false } guard && guard.State != HeroState.Fighting && Battlefield.InReach(who, guard, Shout)) guard.Call(by.Cell);
        }

        static bool Near(HeroAI who, ICombatant enemy) =>
            Mathf.Max(Mathf.Abs(enemy.Cell.x - who.Station.x), Mathf.Abs(enemy.Cell.y - who.Station.y)) <= Leash;
    }
}
