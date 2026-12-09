using System;
using System.IO;
using System.Windows;

namespace LiveCaptionsOverlay
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            string settingsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "LiveCaptionsOverlay", "settings.xml");
            new Application().Run(new CaptionWindow(OverlaySettings.Load(settingsPath), settingsPath));
        }
    }
}
