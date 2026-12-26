using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>The names on screen are in the catalog; these only have to be tellable apart.</summary>
    public enum CreatureKind
    {
        Beetle = 0,
        Fly,
        Troll,
        Scribe,
        Tinker,
        Bones,
        Drake,
        Wraith,

        /// <summary>A hero talked round in the prison. The portal never sends one, so it is not in <see cref="CreatureCatalog.All"/>.</summary>
        Turncoat,
    }

    /// <summary>
    /// Every number that defines a creature, in one switch, the same way
    /// <see cref="RoomCatalog"/> holds the room economy. Tuning how demanding the dungeon's
    /// tenants are means editing this file and nothing else.
    /// </summary>
    public static class CreatureCatalog
    {
        /// <summary>
        /// What one level in the training room adds to health and damage, as a fraction. Not
        /// to wages: training is a capital cost, paid once per level, and a creature that grew
        /// more expensive to keep every time it improved would make the room a trap rather
        /// than a choice.
        /// </summary>
        public const float BonusPerLevel = 0.2f;

        /// <summary>Gold the dungeon pays each time a creature takes a level.</summary>
        public const int GoldPerLevel = 40;

        /// <summary>Seconds of standing in the room per level.</summary>
        public const float SecondsPerLevel = 20f;

        /// <summary>Levels a creature can take. Four fights like two of itself.</summary>
        public const int MaxLevel = 4;

        /// <summary>How many heroes have to have died here before the last kind hears of it.</summary>
        public const int FallenForWraith = 5;

        /// <summary>Lairs this close to somebody it cannot stand make a creature angry.</summary>
        public const int FeudRange = 2;

        public struct Entry
        {
            public string Name;

            /// <summary>
            /// Gold this creature takes out of the vault every payday. Read it together with
            /// <see cref="CreatureManager.PaydayInterval"/>: what matters is the bill per
            /// second for a full roster against what a crew of imps can actually mine.
            /// </summary>
            public int Wage;

            public float MoveSpeed;

            /// <summary>Fatigue gained per second awake. 1.0 means "needs a bed now".</summary>
            public float FatiguePerSecond;

            /// <summary>Fatigue shed per second asleep in a lair.</summary>
            public float RestPerSecond;

            /// <summary>Hunger gained per second. Zero for what is dead already.</summary>
            public float HungerPerSecond;

            /// <summary>Damage it can absorb before it dies.</summary>
            public int Health;

            /// <summary>
            /// Health recovered per second asleep in a lair, and nowhere else. Without this,
            /// every wound a creature takes is permanent: a garrison that met five raids came
            /// to the last one on two thirds health with no way back, so the last wave fought a
            /// worn-down dungeon however well the player had played up to then.
            /// </summary>
            public float HealPerSecond => Health / 30f;

            /// <summary>Damage dealt per swing.</summary>
            public int Damage;

            /// <summary>Seconds between swings.</summary>
            public float AttackInterval;

            /// <summary>How far it can hit from, in tiles. One means it has to walk up.</summary>
            public int Reach;

            /// <summary>What it takes up before anything else, and does best.</summary>
            public JobKind Favourite;

            /// <summary>How quickly it reads. Zero for those who cannot.</summary>
            public float Wits;

            /// <summary>How quickly it makes things. Zero for those without the hands for it.</summary>
            public float Craft;

            /// <summary>The room that brings it here, and how much of that room it wants to see.</summary>
            public RoomType Attraction;
            public int AttractionTiles;

            /// <summary>Whose lair it will not have next to its own.</summary>
            public CreatureKind Dislikes;

            public Color Skin;
        }

        // Shared by every kind, because no kind has yet needed its own.

        /// <summary>
        /// How far off a creature will notice a hero, in tiles. Bigger than any map on purpose: a
        /// defender that ignores a raid on the far side of the dungeon is one that does not defend.
        /// </summary>
        public const int AlertRange = 128;

        /// <summary>The same where there are no torches.</summary>
        public const int DarkRange = 5;

        /// <summary>Closer, for one told to hold a place: guarding a post means not leaving it.</summary>
        public const int GuardRange = 9;

        // Two minutes of homelessness, or three missed paydays, and it walks. Every road out is
        // deliberately slow: the player needs time to notice and do something about it.
        public const float HomelessAngerPerSecond = 1f / 120f;
        public const float StarvingAngerPerSecond = 1f / 100f;
        public const float FeudAngerPerSecond = 1f / 240f;
        public const float AngerPerMissedWage = 0.34f;

        /// <summary>Anger shed per second while it has nothing to complain of.</summary>
        public const float CalmPerSecond = 1f / 30f;

        /// <summary>
        /// Everything the portal can send. The order only settles ties: who comes is decided by
        /// which rooms there are.
        /// </summary>
        public static readonly CreatureKind[] All =
        {
            CreatureKind.Fly,
            CreatureKind.Beetle,
            CreatureKind.Scribe,
            CreatureKind.Troll,
            CreatureKind.Tinker,
            CreatureKind.Bones,
            CreatureKind.Drake,
            CreatureKind.Wraith,
        };

        /// <summary>
        /// A hero keeps the trade they came with and is paid for it like somebody who knows
        /// what the other side offers. The better the sword, the dearer.
        /// </summary>
        public static Entry Turned(HeroKind was)
        {
            var hero = HeroCatalog.Get(was);
            return new Entry
            {
                Name = T("Turned " + hero.Name.ToLowerInvariant(), "Odstępca (" + hero.Name.ToLowerInvariant() + ")"),
                Wage = 20 + hero.Health / 8,
                MoveSpeed = hero.MoveSpeed,
                FatiguePerSecond = 1f / 90f,
                RestPerSecond = 1f / 15f,
                HungerPerSecond = 1f / 90f,
                Health = hero.Health,
                Damage = hero.Damage,
                AttackInterval = hero.AttackInterval,
                Reach = hero.Reach,
                Favourite = was == HeroKind.Wizard ? JobKind.Research : was == HeroKind.Sapper ? JobKind.Manufacture : JobKind.Guard,
                Wits = was == HeroKind.Wizard ? 1f : was == HeroKind.Priest ? 0.6f : 0f,
                Craft = was == HeroKind.Sapper ? 1f : 0f,

                // Some of those were friends once.
                Dislikes = CreatureKind.Wraith,
                Skin = hero.Colour,
            };
        }

        public static Entry Get(CreatureKind kind)
        {
            switch (kind)
            {
                case CreatureKind.Fly:
                    return new Entry
                    {
                        // Cheap and quick to the fight, which is most of what it is for: it
                        // reaches a raid while the heavier things are still crossing the map,
                        // and it is the only thing here that can run a thief down.
                        Name = T("Gnat", "Komar"),
                        Wage = 10,
                        MoveSpeed = 3.7f,
                        FatiguePerSecond = 1f / 80f,
                        RestPerSecond = 1f / 12f,
                        HungerPerSecond = 1f / 110f,
                        Health = 40,
                        Damage = 5,
                        AttackInterval = 0.8f,
                        Reach = 1,
                        Favourite = JobKind.Train,
                        Attraction = RoomType.Lair,
                        AttractionTiles = 1,
                        Dislikes = CreatureKind.Scribe,
                        Skin = new Color(0.62f, 0.68f, 0.78f),
                    };

                case CreatureKind.Troll:
                    return new Entry
                    {
                        // Sleeps hard and often. The cost of the thing that actually holds a
                        // corridor is that it is not always awake in it.
                        Name = T("Brute", "Osiłek"),
                        Wage = 30,
                        MoveSpeed = 1.9f,
                        FatiguePerSecond = 1f / 80f,
                        RestPerSecond = 1f / 20f,
                        HungerPerSecond = 1f / 80f,
                        Health = 130,
                        Damage = 12,
                        AttackInterval = 1.4f,
                        Reach = 1,
                        Favourite = JobKind.Train,
                        Craft = 0.7f,
                        Attraction = RoomType.TrainingRoom,
                        AttractionTiles = 2,
                        Dislikes = CreatureKind.Bones,
                        Skin = new Color(0.34f, 0.40f, 0.26f),
                    };

                case CreatureKind.Scribe:
                    return new Entry
                    {
                        // Worth nothing at the front and everything behind it.
                        Name = T("Scribe", "Skryba"),
                        Wage = 15,
                        MoveSpeed = 2.2f,
                        FatiguePerSecond = 1f / 100f,
                        RestPerSecond = 1f / 15f,
                        HungerPerSecond = 1f / 120f,
                        Health = 38,
                        Damage = 8,
                        AttackInterval = 1.7f,
                        Reach = 3,
                        Favourite = JobKind.Research,
                        Wits = 1f,
                        Attraction = RoomType.Library,
                        AttractionTiles = 1,
                        Dislikes = CreatureKind.Fly,
                        Skin = new Color(0.28f, 0.22f, 0.46f),
                    };

                case CreatureKind.Tinker:
                    return new Entry
                    {
                        Name = T("Tinker", "Majster"),
                        Wage = 15,
                        MoveSpeed = 2.4f,
                        FatiguePerSecond = 1f / 100f,
                        RestPerSecond = 1f / 15f,
                        HungerPerSecond = 1f / 100f,
                        Health = 60,
                        Damage = 6,
                        AttackInterval = 1f,
                        Reach = 1,
                        Favourite = JobKind.Manufacture,
                        Craft = 1.3f,
                        Wits = 0.35f,
                        Attraction = RoomType.Workshop,
                        AttractionTiles = 1,
                        Dislikes = CreatureKind.Wraith,
                        Skin = new Color(0.58f, 0.36f, 0.20f),
                    };

                case CreatureKind.Bones:
                    return new Entry
                    {
                        // Never eats, which is what it costs so little for.
                        Name = T("Boneguard", "Kostnik"),
                        Wage = 15,
                        MoveSpeed = 2.3f,
                        FatiguePerSecond = 1f / 140f,
                        RestPerSecond = 1f / 15f,
                        Health = 80,
                        Damage = 9,
                        AttackInterval = 1.1f,
                        Reach = 1,
                        Favourite = JobKind.Guard,
                        Attraction = RoomType.GuardPost,
                        AttractionTiles = 2,
                        Dislikes = CreatureKind.Troll,
                        Skin = new Color(0.78f, 0.74f, 0.62f),
                    };

                case CreatureKind.Drake:
                    return new Entry
                    {
                        // Comes for the smell of gold, and takes a good deal of it away again.
                        Name = T("Drakeling", "Smoczątko"),
                        Wage = 35,
                        MoveSpeed = 2.4f,
                        FatiguePerSecond = 1f / 80f,
                        RestPerSecond = 1f / 18f,
                        HungerPerSecond = 1f / 70f,
                        Health = 90,
                        Damage = 11,
                        AttackInterval = 1.5f,
                        Reach = 3,
                        Favourite = JobKind.Train,
                        Attraction = RoomType.Treasury,
                        AttractionTiles = 4,
                        Dislikes = CreatureKind.Beetle,
                        Skin = new Color(0.66f, 0.20f, 0.14f),
                    };

                case CreatureKind.Wraith:
                    return new Entry
                    {
                        // No room brings it. It comes to a heart that has been fed.
                        Name = T("Wraith", "Upiór"),
                        Wage = 25,
                        MoveSpeed = 2.9f,
                        FatiguePerSecond = 1f / 100f,
                        RestPerSecond = 1f / 15f,
                        Health = 75,
                        Damage = 14,
                        AttackInterval = 1.3f,
                        Reach = 1,
                        Favourite = JobKind.Research,
                        Wits = 0.8f,
                        Attraction = RoomType.DungeonHeart,
                        AttractionTiles = 1,
                        Dislikes = CreatureKind.Tinker,
                        Skin = new Color(0.42f, 0.70f, 0.72f),
                    };

                case CreatureKind.Turncoat:
                    // For whoever only wants to know what they are called: the rest depends on the trade.
                    var turned = Turned(HeroKind.Knight);
                    turned.Name = T("Turncoat", "Odstępca");
                    return turned;

                default:
                    return new Entry
                    {
                        // Balanced for the worst case, which is also the normal one: creatures
                        // arrive from their lairs one at a time, so a raid is a run of duels
                        // rather than a brawl. One of these loses to a knight and leaves it on
                        // about a third health, so the second one finishes it. Fighting
                        // together is strictly better than that, never worse.
                        Name = T("Shellback", "Skorupiak"),
                        Wage = 20,
                        MoveSpeed = 2.2f,

                        // Roughly a minute and a half awake, fifteen seconds to sleep it off.
                        // Short enough that a player watching for a minute sees the cycle,
                        // long enough that creatures are not permanently in bed.
                        FatiguePerSecond = 1f / 90f,
                        RestPerSecond = 1f / 15f,
                        HungerPerSecond = 1f / 90f,
                        Health = 70,
                        Damage = 8,
                        AttackInterval = 1f,
                        Reach = 1,
                        Favourite = JobKind.Guard,
                        Craft = 0.5f,
                        Attraction = RoomType.Hatchery,
                        AttractionTiles = 1,
                        Dislikes = CreatureKind.Drake,
                        Skin = new Color(0.30f, 0.52f, 0.34f),
                    };
            }
        }

        public static string NameOf(CreatureKind kind) => Get(kind).Name;

        public static string NameOf(CreatureKind kind, HeroKind was) => (kind == CreatureKind.Turncoat ? Turned(was) : Get(kind)).Name;

        public static int WageOf(CreatureKind kind) => Get(kind).Wage;
    }
}
