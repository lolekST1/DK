namespace DK
{
    /// <summary>
    /// Which language the game speaks. Both versions of a text stand side by side where it is
    /// used, so neither can go missing and Polish is free to build the sentence its own way.
    /// Texts are read as they are shown; nothing may keep one in a static field.
    /// </summary>
    // ponytail: two languages. A third one means moving the texts to a table.
    public static class Lang
    {
        /// <summary>Set by <see cref="RunSettings"/> before anything is built.</summary>
        public static bool Polish;

        /// <summary>
        /// The candy look: pastel colours, figures out of the pantry, and texts to match, see
        /// <see cref="SweetTalk"/>. Only ever a matter of looks. The gentle rules that come with it
        /// on the easiest level are <see cref="MapPlan.Gentle"/>.
        /// </summary>
        public static bool Sweet;

        public static V T<V>(V english, V polish) =>
            Sweet && english is string plain ? (V)(object)SweetTalk.Of(plain, polish as string) : Polish ? polish : english;

        /// <summary>The Polish noun that goes with a number: 1 najazd, 3 najazdy, 12 najazdów.</summary>
        public static string Plural(int n, string one, string few, string many)
        {
            if (n == 1) return one;

            int tens = n % 100, units = n % 10;
            return units >= 2 && units <= 4 && (tens < 12 || tens > 14) ? few : many;
        }

        /// <summary>Of one of them, in Polish: "obok skryby".</summary>
        public static string OfOne(CreatureKind kind)
        {
            switch (kind)
            {
                case CreatureKind.Fly: return "komara";
                case CreatureKind.Troll: return "osiłka";
                case CreatureKind.Scribe: return "skryby";
                case CreatureKind.Tinker: return "majstra";
                case CreatureKind.Bones: return "kostnika";
                case CreatureKind.Drake: return "smoczątka";
                case CreatureKind.Wraith: return "upiora";
                case CreatureKind.Turncoat: return "odstępcy";
                default: return "skorupiaka";
            }
        }

        /// <summary>Of all of them, in Polish: "postrach skrybów".</summary>
        public static string OfMany(CreatureKind kind)
        {
            switch (kind)
            {
                case CreatureKind.Fly: return "komarów";
                case CreatureKind.Troll: return "osiłków";
                case CreatureKind.Scribe: return "skrybów";
                case CreatureKind.Tinker: return "majstrów";
                case CreatureKind.Bones: return "kostników";
                case CreatureKind.Drake: return "smoczątek";
                case CreatureKind.Wraith: return "upiorów";
                case CreatureKind.Turncoat: return "odstępców";
                default: return "skorupiaków";
            }
        }
    }
}
