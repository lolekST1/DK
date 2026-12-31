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
        public static readonly HeroOrder Robbery = new RobberyOrder(), Siege = new SiegeOrder();

        /// <summary>Whether it goes home hurt or laden. Those who may not stay until it is settled.</summary>
        public abstract bool MayLeave { get; }

        /// <summary>It is where it was going. True when that has given it something to do.</summary>
        public abstract bool Arrive(HeroAI who);

        /// <summary>Nothing to do and nobody to fight: where now.</summary>
        public abstract void Decide(HeroAI who);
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
}
