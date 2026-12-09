using System;
using System.Runtime.InteropServices;

namespace LiveCaptionsOverlay
{
    internal static class NativeWindow
    {
        internal const int Restore = 9;
        internal const int MinimizeWithoutActivating = 7;

        internal static IntPtr FindCaptions()
        {
            return FindWindow("LiveCaptionsDesktopWindow", null);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr FindWindow(string className, string title);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool IsIconic(IntPtr window);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool ShowWindowAsync(IntPtr window, int command);
    }
}
