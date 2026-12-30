using System.Text.RegularExpressions;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace DK
{
    /// <summary>
    /// Reads a text aloud with the voice of the player's own system, which a browser lends to any page.
    /// Silent outside a browser.
    /// </summary>
    public static class Speech
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void DKVoices();
        [DllImport("__Internal")] static extern void DKSay(string text, string language);
        [DllImport("__Internal")] static extern int DKSpeaking();
#else
        static void DKVoices() { }
        static void DKSay(string text, string language) { }
        static int DKSpeaking() => 0;
#endif

        /// <summary>Worth calling early: the first list of voices a browser gives is often empty.</summary>
        public static void Prepare() => DKVoices();

        public static bool IsSpeaking => DKSpeaking() != 0;

        /// <summary>Cuts short whatever is still being read.</summary>
        public static void Say(string text)
        {
            text = Aloud(text);
            if (text.Length > 0) DKSay(text, Lang.Polish ? "pl-PL" : "en-US");
        }

        /// <summary>The text as one would read it out: no markup, no key hints, no shorthand.</summary>
        public static string Aloud(string text)
        {
            text = Regex.Replace(text ?? "", "<[^>]+>", "");
            text = Regex.Replace(text, @"\s*\[\w+\]", "");
            text = Regex.Replace(text, @"(\d+) ?/ ?(\d+)", Lang.Polish ? "$1 z $2" : "$1 of $2");
            text = Regex.Replace(text, @"(\d+) ?s\b", m => m.Groups[1].Value + " " + Seconds(int.Parse(m.Groups[1].Value)));
            text = Regex.Replace(text, @"(\d+)g\b", "$1");
            // A new line is a pause, unless the one before it ended with one.
            text = Regex.Replace(text.Trim(), @"([.,:;!?]?)\s*\n\s*", m => (m.Groups[1].Length > 0 ? m.Groups[1].Value : ".") + " ");
            return Regex.Replace(text, @"\s+", " ");
        }

        static string Seconds(int n) => Lang.Polish ? Lang.Plural(n, "sekundę", "sekundy", "sekund") : n == 1 ? "second" : "seconds";
    }
}
