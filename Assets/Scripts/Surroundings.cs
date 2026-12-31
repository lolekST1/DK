using System;
using UnityEngine;
using static DK.Lang;

namespace DK
{
    /// <summary>What a place up there remembers.</summary>
    [Serializable]
    public class SiteData
    {
        /// <summary>How often it has been robbed. The guard is doubled up a little more every time.</summary>
        public int Times;

        /// <summary>The first raid that is sent with the place standing again.</summary>
        public int RuinedUntil;

        /// <summary>Whether there is still a raid to come that answers for it, for the places that answer once.</summary>
        public bool Owed;
    }

    /// <summary>Something about a raid that is not as it would have been. The numbers are in saves.</summary>
    public enum Twist
    {
        Fewer,
        LightSacks,
        BluntBlades,
        WithSapper,
        NoPriests,
        ForTheHeart,
        Late,
        Early,
    }

    /// <summary>
    /// The five places as somewhere people live: what the world above has to do without once one
    /// has been robbed, and how it pays the dungeon back. All of it ends up in a <see cref="WavePlan"/>,
    /// so whoever shows a raid can also say why it is what it is.
    /// </summary>
    public class Surroundings
    {
        /// <summary>How many raids are sent before a place stands again.</summary>
        public const int RaidsToRebuild = 3;

        /// <summary>What heroes are left with: how much of their usual load, and how much of a blow.</summary>
        public const float LightSack = 0.5f, BluntBlade = 0.75f;

        /// <summary>Between raids, with nobody in the watchtower and with twice as many as before.</summary>
        public const float LatePace = 1.3f, EarlyPace = 0.85f;

        /// <summary>How much stronger the guard is for every time a place was robbed. A wagon gets an escort.</summary>
        const float Wiser = 0.3f, Escort = 0.6f;

        readonly OutingData _data;

        public Surroundings(OutingData data = null) => _data = data ?? new OutingData();

        SiteData Site(Errand errand) => _data.Sites[(int)errand];

        /// <summary>Whether it still lies in ruins when that raid sets out, counting from 0.</summary>
        public bool IsRuined(Errand errand, int wave) => errand != Errand.Rescue && wave < Site(errand).RuinedUntil;

        public int RaidsLeft(Errand errand, int wave) => IsRuined(errand, wave) ? Site(errand).RuinedUntil - wave : 0;

        public float GuardFactor(Errand errand) =>
            errand == Errand.Rescue ? 1f : 1f + Site(errand).Times * (errand == Errand.Convoy ? Escort : Wiser);

        /// <summary>How long they take over that raid, against the usual.</summary>
        public float Pace(int wave) => IsRuined(Errand.Watchtower, wave) ? LatePace : Site(Errand.Watchtower).Times > 0 ? EarlyPace : 1f;

        public void Plunder(Errand errand, int wave)
        {
            var site = Site(errand);
            site.Times++;
            site.RuinedUntil = wave + RaidsToRebuild;
            site.Owed = errand == Errand.Farm || errand == Errand.Chapel;
        }

        /// <summary>A raid as it is once every place has had its say.</summary>
        public WavePlan Bend(WavePlan plan, int wave, HeroChronicle chronicle)
        {
            foreach (var errand in OutingCatalog.All) Bend(plan, errand, wave, chronicle);
            return plan;
        }

        /// <summary>The say of one of them. Once for every raid, because some of it cannot be done twice.</summary>
        public WavePlan Bend(WavePlan plan, Errand errand, int wave, HeroChronicle chronicle)
        {
            var site = Site(errand);
            bool ruined = IsRuined(errand, wave);
            switch (errand)
            {
                case Errand.Farm:
                    // Owed until there is a raid with somebody to spare.
                    int hungry = site.Owed && plan.Members.Count > 1 ? LastStranger(plan) : -1;
                    if (hungry < 0) break;
                    plan.StayAtHome(plan.Members[hungry]);
                    plan.Twists.Add(Twist.Fewer);
                    site.Owed = false;
                    break;

                case Errand.Convoy:
                    if (ruined) plan.Twists.Add(Twist.LightSacks);
                    break;

                case Errand.Forge:
                    if (!ruined) break;
                    plan.Twists.Add(Twist.BluntBlades);
                    int place = plan.Members.Count > 1 && !plan.Members.Exists(m => m.Kind == HeroKind.Sapper) ? LastStranger(plan) : -1;
                    if (place < 0) break;
                    plan.Members[place] = HeroChronicle.Recruit(HeroKind.Sapper, _data.Dice);
                    plan.Twists.Add(Twist.WithSapper);
                    break;

                case Errand.Chapel:
                    for (int i = plan.Members.Count - 1; ruined && i >= 0 && plan.Members.Count > 1; i--)
                    {
                        var priest = plan.Members[i];
                        if (priest.Kind != HeroKind.Priest) continue;

                        plan.Members.RemoveAt(i);
                        // Somebody with a score to settle only puts it off.
                        if (priest.Level > 0 || priest.HasGrudge) chronicle.PutOff(priest);
                        if (!plan.Twists.Contains(Twist.NoPriests)) plan.Twists.Add(Twist.NoPriests);
                    }

                    if (!site.Owed || plan.Storm) break;
                    plan.Storm = true;
                    plan.Twists.Add(Twist.ForTheHeart);
                    site.Owed = false;
                    break;

                case Errand.Watchtower:
                    plan.Twists.Remove(Twist.Early);
                    if (Pace(wave) != 1f) plan.Twists.Add(ruined ? Twist.Late : Twist.Early);
                    break;
            }

            return plan;
        }

        /// <summary>The last of them whom nobody would miss, or -1.</summary>
        static int LastStranger(WavePlan plan) =>
            plan.Members.FindLastIndex(m => m.Level == 0 && !m.HasGrudge && !m.HasPast && !HeroCatalog.Commands(m.Kind));

        /// <summary>What is different about a raid, and why.</summary>
        public static string TextOf(Twist twist)
        {
            switch (twist)
            {
                case Twist.Fewer: return T("One of them stayed at home: the farm has nothing left to feed him with", "Jest ich o jednego mniej, bo okradziona zagroda nie wykarmi wszystkich");
                case Twist.LightSacks: return T("They carry off half as much gold, having lost their wagons", "Wyniosą o połowę mniej złota, bo stracili wozy");
                case Twist.BluntBlades: return T("Their blades are blunt, because the forge is cold", "Mają stępioną broń, bo w kuźni wygasł ogień");
                case Twist.WithSapper: return T("A sapper comes with them, to pay you back for the forge", "Idzie z nimi saper, żeby odpłacić za kuźnię");
                case Twist.NoPriests: return T("No priest comes with them while the chapel is empty", "Nie ma z nimi kapłana, dopóki kaplica stoi pusta");
                case Twist.ForTheHeart: return T("They want the heart and not the gold, because of the chapel", "Za kaplicę idą prosto na serce, a nie po złoto");
                case Twist.Late: return T("They come later, with nobody in the watchtower to show the way", "Przyjdą później, bo ze strażnicy nikt nie wskaże im drogi");
                default: return T("They come sooner: the new watchtower sees further", "Przyjdą szybciej, bo odbudowana strażnica widzi dalej");
            }
        }

        /// <summary>What robbing a place will mean, for whoever has just done it.</summary>
        public static string NewsOf(Errand errand)
        {
            switch (errand)
            {
                case Errand.Farm: return T("The next raid will be one short, but somebody of the family will come to settle it.", "Na następny najazd zabraknie im jednej osoby, ale ktoś z rodziny przyjdzie wyrównać rachunki.");
                case Errand.Convoy: return T("For three raids the heroes will carry off half as much gold. The next wagon will have an escort.", "Przez trzy najazdy bohaterowie wyniosą o połowę mniej złota. Następny wóz pojedzie już z eskortą.");
                case Errand.Forge: return T("For three raids the heroes will strike weaker, but they will send sappers.", "Przez trzy najazdy bohaterowie będą bić słabiej, za to przyślą saperów.");
                case Errand.Chapel: return T("For three raids no priest will come, but the next raid goes for the heart.", "Przez trzy najazdy nie przyjdzie żaden kapłan, za to najbliższy najazd ruszy prosto na serce.");
                default: return T("For three raids the heroes will come later. Once the tower is rebuilt they will be quicker than before.", "Przez trzy najazdy bohaterowie będą się spóźniać, a po odbudowie strażnicy zaczną przychodzić szybciej niż dotąd.");
            }
        }
    }
}
