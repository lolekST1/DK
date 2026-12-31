using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace DK
{
    /// <summary>
    /// Sends the <see cref="PlayLog"/> report to the author, and only once the player has said yes.
    /// What picks it up is in Tools/n8n.
    /// </summary>
    public static class Mailbox
    {
        const string To = "https://bob162-20162.mikrus.cloud/webhook/grimburrow-raport";
        const string Key = "dk.mail";

        /// <summary>Whether there is still a question to put to the player.</summary>
        public static bool HasToAsk => Works && !PlayerPrefs.HasKey(Key);

        public static bool Allowed
        {
            get => Works && PlayerPrefs.GetInt(Key, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(Key, value ? 1 : 0);
                PlayerPrefs.Save();
                if (!value) Forget();
            }
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        public const bool Works = true;

        [DllImport("__Internal")] static extern void DKMail(string to, string id, string report, bool now);
        [DllImport("__Internal")] static extern void DKMailForget();

        /// <summary>Leaves the report as it stands now. It goes out when the tab is closed or hidden, or at once.</summary>
        public static void Leave(string id, string report, bool now)
        {
            if (Allowed) DKMail(To, id, report, now);
        }

        static void Forget() => DKMailForget();
#else
        public const bool Works = false;

        public static void Leave(string id, string report, bool now) { }

        static void Forget() { }
#endif
    }
}
