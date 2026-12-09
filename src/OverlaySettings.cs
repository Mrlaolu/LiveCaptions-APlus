using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Xml;
using System.Xml.Linq;

namespace LiveCaptionsOverlay
{
    internal sealed class OverlaySettings
    {
        internal const int MinWidth = 490;
        internal const int MinHeight = 124;
        internal const int MinFontSize = 12;
        internal const int MaxFontSize = 96;

        internal string FontName = "Microsoft YaHei UI";
        internal string Language = UiText.Chinese;
        internal string FontColor = "#ECEFF5";
        internal string BackgroundColor = "#11141A";
        internal int FontSize = 20;
        internal int FontOpacity = 100;
        internal int BackgroundOpacity = 94;
        internal bool BackgroundMode = true;
        internal double Width = 1120;
        internal double Height = 220;
        internal double? Left;
        internal double? Top;

        internal static string NormalizeColor(string value)
        {
            value = value.Trim();
            if (!Regex.IsMatch(value, @"\A#?[0-9a-fA-F]{6}\z"))
                return null;
            return "#" + value.TrimStart('#').ToUpperInvariant();
        }

        internal static Color ParseColor(string value)
        {
            return (Color)ColorConverter.ConvertFromString(value);
        }

        internal static OverlaySettings Load(string path)
        {
            var settings = new OverlaySettings();
            try
            {
                var root = XElement.Load(path);
                if ((string)root.Element("Language") == UiText.English)
                    settings.Language = UiText.English;
                string fontName = (string)root.Element("FontName");
                if (Fonts.SystemFontFamilies.Any(font => font.Source == fontName))
                    settings.FontName = fontName;
                settings.FontColor = NormalizeColor((string)root.Element("FontColor") ?? "") ?? settings.FontColor;
                settings.BackgroundColor = NormalizeColor((string)root.Element("BackgroundColor") ?? "") ?? settings.BackgroundColor;
                settings.FontSize = ReadInteger(root, "FontSize", settings.FontSize, MinFontSize, MaxFontSize);
                settings.FontOpacity = ReadInteger(root, "FontOpacity", settings.FontOpacity, 0, 100);
                settings.BackgroundOpacity = ReadInteger(root, "BackgroundOpacity", settings.BackgroundOpacity, 0, 100);
                settings.Width = ReadNumber(root, "Width") ?? settings.Width;
                settings.Height = ReadNumber(root, "Height") ?? settings.Height;
                settings.Left = ReadNumber(root, "Left");
                settings.Top = ReadNumber(root, "Top");
                bool enabled;
                if (bool.TryParse((string)root.Element("BackgroundMode"), out enabled))
                    settings.BackgroundMode = enabled;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (XmlException) { }
            return settings;
        }

        private static int ReadInteger(XElement root, string name, int fallback, int min, int max)
        {
            int value;
            return int.TryParse((string)root.Element(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out value)
                ? Math.Max(min, Math.Min(max, value)) : fallback;
        }

        private static double? ReadNumber(XElement root, string name)
        {
            double value;
            return double.TryParse((string)root.Element(name), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                && !double.IsNaN(value) && !double.IsInfinity(value) ? (double?)value : null;
        }

        internal bool Save(string path)
        {
            string pending = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                new XElement("LiveCaptionsOverlay",
                    new XElement("Language", Language),
                    new XElement("FontName", FontName), new XElement("FontColor", FontColor),
                    new XElement("BackgroundColor", BackgroundColor), new XElement("FontSize", FontSize),
                    new XElement("FontOpacity", FontOpacity), new XElement("BackgroundOpacity", BackgroundOpacity),
                    new XElement("BackgroundMode", BackgroundMode), new XElement("Width", Width), new XElement("Height", Height),
                    new XElement("Left", Left), new XElement("Top", Top)).Save(pending);
                if (File.Exists(path))
                    File.Replace(pending, path, null);
                else
                    File.Move(pending, path);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
            finally
            {
                try { File.Delete(pending); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
