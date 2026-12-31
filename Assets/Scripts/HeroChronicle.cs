using System;
using System.Collections.Generic;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>One hero, for as long as they live. Outlasts the body that walks the dungeon.</summary>
    [Serializable]
    public class HeroRecord
    {
        public string Name = "";
        public HeroKind Kind;

        /// <summary>Goes up every time they get out alive.</summary>
        public int Level;

        /// <summary>What hurt them worst last time, and what they have armed themselves against.</summary>
        public CreatureKind? Grudge
        {
            get => HasGrudge ? GrudgeKind : (CreatureKind?)null;
            set
            {
                HasGrudge = value.HasValue;
                GrudgeKind = value.GetValueOrDefault();
            }
        }

        // A save cannot carry a maybe.
        public bool HasGrudge;
        public CreatureKind GrudgeKind;

        /// <summary>One of the keeper's own once, taken up there and talked round. See <see cref="Outings"/>.</summary>
        public bool HasPast;
        public CreatureKind Past;
        public Soul PastSoul = new Soul();

        /// <summary>Nobody anybody would miss. Everybody else has to turn up sooner or later.</summary>
        public bool IsStranger => Level == 0 && !HasGrudge && !HasPast;

        /// <summary>Never turns to run, so is never seen twice.</summary>
        public bool Stubborn;

        /// <summary>For Polish verbs. Every woman's name in the Polish list ends in "a", and no man's does.</summary>
        public bool Female => Name.Split(' ')[0].EndsWith("a");

        public string Epithet
        {
            get
            {
                if (HasPast) return T(Name + ", who once was yours", Name + ", kiedyś z Twojej załogi");
                if (Grudge.HasValue)
                    return Name + ", " + T(CreatureCatalog.NameOf(Grudge.Value).ToLowerInvariant() + "-slayer", "postrach " + OfMany(Grudge.Value));
                return Level > 0 ? T(Name + " the returned", Name + " (powrót)") : Name;
            }
        }
    }

    /// <summary>
    /// What the world above knows about this dungeon. Heroes who get out come back stronger and
    /// armed against whatever hurt them, and gold carried home is talked about: every robbery
    /// that works brings another thief along with a later raid.
    /// </summary>
    public class HeroChronicle
    {
        public const float HealthPerLevel = 0.3f;
        public const float DamagePerLevel = 0.15f;
        public const float GrudgeDamage = 1.6f;
        public const int MaxLevel = 3;

        /// <summary>How much has to be carried out before word of it brings another thief.</summary>
        public const int GoldPerRumour = 200;

        // The same length in both languages, so that a seed sends the same company.
        static string[] Given => T(new[]
        {
            "Aldric", "Berta", "Corwin", "Dagna", "Edda", "Falk", "Gisla", "Hale", "Isolde", "Joran", "Kestrel", "Leofric",
            "Maren", "Nesta", "Osric", "Petra", "Quill", "Rowena", "Sten", "Tilda", "Ulric", "Vesna", "Wystan", "Yrsa",
        }, new[]
        {
            "Aldryk", "Berta", "Korwin", "Dagna", "Edda", "Falko", "Gizela", "Halik", "Izolda", "Joran", "Kestrel", "Leofryk",
            "Marena", "Nesta", "Osryk", "Petra", "Kwil", "Rowena", "Sten", "Tylda", "Ulryk", "Wiesna", "Wystan", "Irsa",
        });

        static string[] Homes => T(
            new[] { "of Ashford", "of the Mill", "Greycloak", "Fairhand", "of Tarn", "Oakes", "Longstride", "of the Vale", "Redmane", "Thorne" },
            new[] { "z Jesionowa", "z Młyna", "Szary Płaszcz", "Jasna Dłoń", "znad Stawu", "z Dąbrowy", "Długi Krok", "z Doliny", "Ruda Grzywa", "Cierń" });

        readonly ChronicleData _data;

        public HeroChronicle(ChronicleData data) => _data = data;

        public HeroChronicle(int seed, ChronicleData data = null) : this(data ?? new ChronicleData()) => _data.Dice = new Dice(seed ^ 0x5EED);

        /// <summary>Alive, angry and on their way back.</summary>
        public IReadOnlyList<HeroRecord> Waiting => _data.Waiting;

        /// <summary>Thieves drawn by gold that has already left, and not yet sent.</summary>
        public int Rumours { get => _data.Rumours; private set => _data.Rumours = value; }

        public HeroRecord Recruit(HeroKind kind) => Recruit(kind, _data.Dice);

        public static HeroRecord Recruit(HeroKind kind, Dice dice) => new HeroRecord
        {
            Name = HeroCatalog.Commands(kind) ? HeroCatalog.NameOf(kind)
                 : Given[dice.Next(Given.Length)] + " " + Homes[dice.Next(Homes.Length)],
            Kind = kind,
            Stubborn = dice.Next(3) == 0 || HeroCatalog.Commands(kind),
        };

        /// <summary>
        /// Somebody beaten in their own home, who will come to talk about it. Takes the dice of
        /// whoever did it: these ones belong to the raids, and a seed has to go on sending the same.
        /// </summary>
        public void Wrong(HeroKind kind, CreatureKind by, Dice dice)
        {
            var who = Recruit(kind, dice);
            who.Grudge = by;
            _data.Waiting.Add(who);
        }

        /// <summary>Not this time, but they have not forgotten.</summary>
        public void PutOff(HeroRecord who) => _data.Waiting.Add(who);

        /// <summary>Takes the next veteran off the list, or null.</summary>
        public HeroRecord CallBack()
        {
            if (_data.Waiting.Count == 0) return null;

            var veteran = _data.Waiting[0];
            _data.Waiting.RemoveAt(0);
            return veteran;
        }

        public bool TakeRumour()
        {
            if (Rumours == 0) return false;

            Rumours--;
            return true;
        }

        public void OnEscaped(HeroRecord hero, CreatureKind? tormentor, int loot)
        {
            if (hero == null) return;

            hero.Level = Mathf.Min(MaxLevel, hero.Level + 1);
            if (tormentor.HasValue) hero.Grudge = tormentor;
            _data.Waiting.Add(hero);

            _data.Spread += loot;
            Rumours += _data.Spread / GoldPerRumour;
            _data.Spread %= GoldPerRumour;
        }
    }

    /// <summary>Who is coming, settled before they come so that the player can be told.</summary>
    [Serializable]
    public class WavePlan
    {
        public bool Lord;

        /// <summary>All of them are after the heart.</summary>
        public bool Storm;
        public List<HeroRecord> Members = new List<HeroRecord>();

        /// <summary>What the <see cref="Surroundings"/> have changed about it.</summary>
        public List<Twist> Twists = new List<Twist>();

        /// <summary>One fewer. A sapper who stays at home is nothing to warn anybody of.</summary>
        public void StayAtHome(HeroRecord who)
        {
            Members.Remove(who);
            if (!Members.Exists(m => m.Kind == HeroKind.Sapper)) Twists.Remove(Twist.WithSapper);
        }

        /// <summary>The same raid as another object: whoever shows one goes by that.</summary>
        public WavePlan Copy() => new WavePlan { Lord = Lord, Storm = Storm, Members = new List<HeroRecord>(Members), Twists = new List<Twist>(Twists) };
    }

    /// <summary>
    /// Puts a raid together: a company for how far along the war is, then whoever has a score to
    /// settle, then thieves who heard about the gold.
    /// </summary>
    public class WavePlanner
    {
        const int VeteransPerWave = 2;

        /// <summary>
        /// Each company asks something different: archers have to be reached, a priest has to
        /// die first, a wizard punishes a crowd, and a sapper walks through whatever was built.
        /// </summary>
        static readonly HeroKind[][] Companies =
        {
            new[] { HeroKind.Knight },
            new[] { HeroKind.Thief },
            new[] { HeroKind.Knight, HeroKind.Archer },
            new[] { HeroKind.Knight, HeroKind.Priest },
            new[] { HeroKind.Sapper, HeroKind.Thief, HeroKind.Thief },
            new[] { HeroKind.Knight, HeroKind.Wizard, HeroKind.Archer },
            new[] { HeroKind.Knight, HeroKind.Knight, HeroKind.Priest },
            new[] { HeroKind.Thief, HeroKind.Thief, HeroKind.Archer, HeroKind.Archer },
            new[] { HeroKind.Knight, HeroKind.Knight, HeroKind.Sapper, HeroKind.Wizard },
            new[] { HeroKind.Knight, HeroKind.Knight, HeroKind.Priest, HeroKind.Wizard, HeroKind.Archer },
        };

        /// <summary>After this many raids there is nothing new to send, only more of it.</summary>
        public static int LongestWar => Companies.Length;

        readonly HeroChronicle _chronicle;
        readonly int[] _order;

        public WavePlanner(int seed, HeroChronicle chronicle)
        {
            _chronicle = chronicle;
            _order = new int[Companies.Length];
            for (int i = 0; i < _order.Length; i++) _order[i] = i;

            // The first two teach, so they stay put. After that neighbours change places, which
            // keeps the climb and stops the order being something to learn by heart.
            var random = new System.Random(seed);
            for (int i = 2; i + 1 < _order.Length; i += 2)
                if (random.Next(2) == 0) (_order[i], _order[i + 1]) = (_order[i + 1], _order[i]);
        }

        public WavePlan Plan(int wave, bool lord, HeroKind boss = HeroKind.Lord, int more = 0, int most = 0)
        {
            var plan = new WavePlan { Lord = lord };

            if (lord)
            {
                plan.Members.Add(_chronicle.Recruit(boss));

                // A dungeon that has seen the whole war gets what is left of the army with him.
                // The other commanders never go anywhere alone.
                if (wave >= Companies.Length || boss != HeroKind.Lord)
                    foreach (var kind in HeroCatalog.BodyguardOf(boss)) plan.Members.Add(_chronicle.Recruit(kind));
            }
            else
                foreach (var kind in Companies[_order[Mathf.Min(wave, _order.Length - 1)]])
                    plan.Members.Add(_chronicle.Recruit(kind));

            for (int i = 0; i < VeteransPerWave; i++)
            {
                var veteran = _chronicle.CallBack();
                if (veteran == null) break;

                // In the place of a stranger of the same trade if there is one, or a dungeon that
                // lets people go meets raids that only ever get bigger.
                int stranger = plan.Members.FindIndex(m => m.Kind == veteran.Kind && m.IsStranger);
                if (stranger >= 0) plan.Members[stranger] = veteran;
                else plan.Members.Add(veteran);
            }

            if (!lord && _chronicle.TakeRumour()) plan.Members.Add(_chronicle.Recruit(HeroKind.Thief));

            // Last, and only while there is room at the gate: whoever does not fit is never seen
            // again, and that must not be somebody with a grudge.
            var trades = Companies[Companies.Length - 1];
            for (int i = 0; i < more && plan.Members.Count < most; i++) plan.Members.Add(_chronicle.Recruit(trades[i % trades.Length]));
            return plan;
        }
    }
}
