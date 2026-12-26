using System;
using static DK.Lang;

namespace DK
{
    /// <summary>What a keeper can take on before a run, to be better spoken of after it.</summary>
    public enum Burden
    {
        Dark,
        Council,
        Greed,
        Barren,
        Haste,
        Unlettered,
    }

    /// <summary>
    /// Every burden is a change to the <see cref="MapPlan"/> and nothing else, so the rules never
    /// hear of them.
    /// </summary>
    public static class Burdens
    {
        public static readonly Burden[] All = (Burden[])Enum.GetValues(typeof(Burden));

        public static void Put(Burden burden, MapPlan plan)
        {
            if (plan.Burdens.Contains(burden)) return;
            plan.Burdens.Add(burden);

            switch (burden)
            {
                case Burden.Dark: plan.Dark = true; break;
                case Burden.Council: plan.Council = true; break;
                case Burden.Greed: plan.WageFactor *= 1.6f; break;

                case Burden.Barren:
                    plan.NoGems = true;
                    plan.GoldChance *= 0.85f;
                    break;

                case Burden.Haste:
                    plan.FirstRaidDelay *= 0.6f;
                    plan.RaidInterval *= 0.7f;
                    break;

                case Burden.Unlettered:
                    foreach (var room in new[] { RoomType.Library, RoomType.TrainingRoom, RoomType.Workshop, RoomType.GuardPost })
                        if (!plan.Banned.Contains(room)) plan.Banned.Add(room);
                    break;
            }
        }

        /// <summary>
        /// What it adds to the fame of a run, in hundredths. Set by how many raids sooner a good
        /// robot falls under it without end, so measure again after changing what one does.
        /// </summary>
        public static int WorthOf(Burden burden)
        {
            switch (burden)
            {
                case Burden.Dark:
                case Burden.Council: return 20;
                case Burden.Barren: return 50;
                case Burden.Unlettered: return 60;
                default: return 30;
            }
        }

        public static string NameOf(Burden burden)
        {
            switch (burden)
            {
                case Burden.Dark: return T("No torches", "Bez pochodni");
                case Burden.Council: return T("Council of war", "Narada wojenna");
                case Burden.Greed: return T("Greedy crew", "Chciwa załoga");
                case Burden.Barren: return T("Barren rock", "Jałowa skała");
                case Burden.Haste: return T("No respite", "Bez wytchnienia");
                default: return T("No books", "Bez ksiąg");
            }
        }

        public static string BlurbOf(Burden burden)
        {
            switch (burden)
            {
                case Burden.Dark:
                    return T("Creatures see a hero only up close or beside a guard post", "Stwory widzą bohatera dopiero z bliska albo przy posterunku");
                case Burden.Council:
                    return T("Commanders lead raids of their own, long before the last one", "Dowódcy prowadzą własne najazdy na długo przed ostatnim");
                case Burden.Greed:
                    return T("Every creature wants more than half as much again on payday", "W dniu wypłaty każdy stwór żąda o ponad połowę więcej");
                case Burden.Barren:
                    return T("No gems, and fewer seams of gold", "W skale nie ma klejnotów, a żyły złota trafiają się rzadziej");
                case Burden.Haste:
                    return T("Raids come sooner and closer together", "Najazdy zaczynają się wcześniej i następują szybciej po sobie");
                default:
                    return T("No library: no training, no workshop, no guard posts and no spells to learn", "Bez biblioteki nie będzie treningu, warsztatu, posterunków ani nowych czarów");
            }
        }
    }
}
