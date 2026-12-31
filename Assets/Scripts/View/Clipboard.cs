using UnityEngine;
using static DK.Lang;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace DK
{
    /// <summary>
    /// Puts a text where it can be pasted from. A browser may refuse, and then the text comes up
    /// in a window over the game, to be copied by hand.
    /// </summary>
    public static class Clipboard
    {
        public enum State
        {
            Trying,
            Done,
            ByHand,
            Closed,
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void DKCopy(string text, string hint, string close);
        [DllImport("__Internal")] static extern int DKCopied();

        public static void Copy(string text) =>
            DKCopy(text, T("The browser would not copy it. Press Ctrl+C.", "Przeglądarka nie pozwoliła skopiować raportu. Naciśnij Ctrl+C."), T("Close", "Zamknij"));

        /// <summary>To be asked every frame after <see cref="Copy"/>, until it is done or closed.</summary>
        public static State Look()
        {
            var state = (State)DKCopied();
            // Otherwise the game swallows every key, Ctrl+C with them.
            WebGLInput.captureAllKeyboardInput = state != State.ByHand;
            return state;
        }
#else
        public static void Copy(string text) => GUIUtility.systemCopyBuffer = text;

        public static State Look() => State.Done;
#endif
    }
}
