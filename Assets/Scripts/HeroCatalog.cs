using UnityEngine;
using static DK.Lang;

namespace DK
{
    public enum HeroKind
    {
        Knight = 0,
        Thief,
        Lord,
        Archer,
        Priest,
        Wizard,
        Sapper,
    }

    /// <summary>
    /// What comes through the hero gate, in one switch, the same shape as
    /// <see cref="CreatureCatalog"/> and <see cref="RoomCatalog"/>.
    /// </summary>
    public static class HeroCatalog
    {
        public struct Entry
        {
            public string Name;

            public int Health;
            public int Damage;
            public float AttackInterval;
            public float MoveSpeed;

            /// <summary>How far it can hit from, in tiles.</summary>
            public int Reach;

            /// <summary>Half the damage again to every creature this near the one it hit.</summary>
            public int Splash;

            /// <summary>What it gives back to the worst hurt of its company every couple of seconds.</summary>
            public int Healing;

            /// <summary>Damage to a door. Everybody else has to make do with a sword.</summary>
            public int Demolition;

            /// <summary>How much gold it can carry out of a vault in one raid.</summary>
            public int LootCapacity;

            /// <summary>How far off it will notice a defender, in tiles.</summary>
            public int AlertRange;

            /// <summary>
            /// Ignores the vault and marches on the heart instead. This is what makes
            /// the last wave a different problem rather than a bigger one.
            /// </summary>
            public bool GoesForTheHeart;

            /// <summary>
            /// Whether being hit makes it turn and fight. False for something here to steal
            /// and leave, which has to be intercepted rather than merely met.
            /// </summary>
            public bool FightsBack;

            public Color Colour;
        }

        public static Entry Get(HeroKind kind)
        {
            switch (kind)
            {
                case HeroKind.Thief:
                    return new Entry
                    {
                        Name = T("Thief", "Złodziej"),

                        // Not a fight, a race. It is quicker than anything the dungeon houses
                        // except a gnat, carries far more, and will not stop to trade blows even
                        // when hit — so it has to be cut off, not answered.
                        Health = 70,
                        Damage = 6,
                        AttackInterval = 1.2f,
                        MoveSpeed = 3.6f,
                        Reach = 1,
                        Demolition = 8,
                        LootCapacity = 250,
                        Colour = new Color(0.42f, 0.36f, 0.54f),
                    };

                case HeroKind.Lord:
                    return new Entry
                    {
                        Name = T("The High Marshal", "Wielki Marszałek"),

                        // Defenders do not queue: every creature on the map answers a raid, so
                        // he fights a crowd that grows its damage with every member. What a
                        // garrison of N can land before he kills them all goes up with N
                        // squared, which is why this number is nothing like the 280 that a
                        // one-at-a-time reading of the fight suggested. LastStandChecks holds the
                        // figures: hopeless for a keeper with four, comfortable for one who
                        // housed and paid a garrison.
                        Health = 1100,
                        Damage = 12,
                        AttackInterval = 1.3f,
                        MoveSpeed = 2.2f,
                        Reach = 1,
                        Demolition = 40,
                        AlertRange = 8,
                        GoesForTheHeart = true,
                        FightsBack = true,
                        Colour = new Color(0.94f, 0.86f, 0.42f),
                    };

                case HeroKind.Archer:
                    return new Entry
                    {
                        Name = T("Archer", "Łucznik"),

                        // Harmless once somebody reaches it, and a corridor is a long way to go.
                        Health = 65,
                        Damage = 7,
                        AttackInterval = 1.3f,
                        MoveSpeed = 2.7f,
                        Reach = 4,
                        Demolition = 5,
                        LootCapacity = 100,
                        AlertRange = 7,
                        FightsBack = true,
                        Colour = new Color(0.34f, 0.52f, 0.30f),
                    };

                case HeroKind.Priest:
                    return new Entry
                    {
                        Name = T("Priest", "Kapłan"),

                        // The one to kill first. Two of them would never let anybody die.
                        Health = 75,
                        Damage = 5,
                        AttackInterval = 1.4f,
                        MoveSpeed = 2.5f,
                        Reach = 1,
                        Healing = 14,
                        Demolition = 5,
                        LootCapacity = 60,
                        AlertRange = 4,
                        FightsBack = true,
                        Colour = new Color(0.92f, 0.90f, 0.82f),
                    };

                case HeroKind.Wizard:
                    return new Entry
                    {
                        Name = T("Wizard", "Czarodziej"),

                        // The answer to a crowd in one place, so worth meeting from two sides.
                        Health = 60,
                        Damage = 12,
                        AttackInterval = 2f,
                        MoveSpeed = 2.4f,
                        Reach = 4,
                        Splash = 1,
                        Demolition = 15,
                        LootCapacity = 80,
                        AlertRange = 7,
                        FightsBack = true,
                        Colour = new Color(0.30f, 0.40f, 0.82f),
                    };

                case HeroKind.Sapper:
                    return new Entry
                    {
                        Name = T("Sapper", "Saper"),

                        // Walks through anything that was built. Only something alive stops it.
                        Health = 95,
                        Damage = 6,
                        AttackInterval = 1.1f,
                        MoveSpeed = 2.4f,
                        Reach = 1,
                        Demolition = 70,
                        LootCapacity = 120,
                        AlertRange = 3,
                        FightsBack = true,
                        Colour = new Color(0.70f, 0.46f, 0.22f),
                    };

                default:
                    return new Entry
                    {
                        Name = T("Knight", "Rycerz"),

                        // Beats one shellback and loses to two, counting them arriving one after
                        // the other. The dungeon's answer to a raid is "house and pay more
                        // creatures", which is the loop the gold economy already runs on.
                        Health = 120,
                        Damage = 8,
                        AttackInterval = 1.2f,
                        MoveSpeed = 2.6f,
                        Reach = 1,
                        Demolition = 14,

                        // Enough to hurt without emptying a developed vault in one visit.
                        LootCapacity = 150,
                        AlertRange = 6,
                        FightsBack = true,
                        Colour = new Color(0.72f, 0.76f, 0.86f),
                    };
            }
        }

        public static string NameOf(HeroKind kind) => Get(kind).Name;
    }
}
