using System;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Automation;

namespace LiveCaptionsOverlay
{
    internal sealed class CaptionReader
    {
        private static readonly PropertyCondition CaptionId =
            new PropertyCondition(AutomationElement.AutomationIdProperty, "CaptionsTextBlock");
        private static readonly PropertyCondition ReadyId =
            new PropertyCondition(AutomationElement.AutomationIdProperty, "ReadyToCaptionTextBlock");
        private static readonly Regex LineBreaks = new Regex(@"[^\S\r\n]*(?:(?:\r\n|\r|\n)[^\S\r\n]*)+");
        private readonly Action<IntPtr, bool, bool, string> publish;
        private volatile bool stopped;

        public CaptionReader(Action<IntPtr, bool, bool, string> publish)
        {
            this.publish = publish;
        }

        public void Start()
        {
            var thread = new Thread(Poll) { IsBackground = true, Name = "Windows caption reader" };
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
        }

        public void Stop()
        {
            stopped = true;
        }

        private void Poll()
        {
            var previousWindow = IntPtr.Zero;
            var previousMinimized = false;
            var previouslyReady = false;
            var transcript = new CaptionTranscript();
            var transcriptWindow = IntPtr.Zero;
            string previousRaw = null;
            string previousText = null;
            AutomationElement element = null;

            while (!stopped)
            {
                IntPtr window = NativeWindow.FindCaptions();
                bool isMinimized = window != IntPtr.Zero && NativeWindow.IsIconic(window);
                if (window != previousWindow)
                    element = null;

                bool ready;
                string raw = ReadText(window, ref element, out ready);
                if (!string.IsNullOrEmpty(raw) && (raw != previousRaw || window != transcriptWindow))
                {
                    transcript.AddSnapshot(Reflow(raw), window != transcriptWindow);
                    transcriptWindow = window;
                }

                string text = transcript.Text;
                if (window != previousWindow || isMinimized != previousMinimized
                    || ready != previouslyReady || text != previousText)
                {
                    publish(window, isMinimized, ready, text);
                    previousWindow = window;
                    previousMinimized = isMinimized;
                    previouslyReady = ready;
                    previousText = text;
                }
                previousRaw = raw;

                Thread.Sleep(window == IntPtr.Zero ? 500 : 160);
            }
        }

        private static string ReadText(IntPtr window, ref AutomationElement element, out bool ready)
        {
            ready = false;
            if (window == IntPtr.Zero)
                return string.Empty;

            try
            {
                if (element == null)
                {
                    var root = AutomationElement.FromHandle(window);
                    element = root.FindFirst(TreeScope.Descendants, CaptionId);
                    if (element == null)
                    {
                        ready = root.FindFirst(TreeScope.Descendants, ReadyId) != null;
                        return string.Empty;
                    }
                }
                string text = element.Current.Name ?? string.Empty;
                ready = true;
                return text;
            }
            catch (ElementNotAvailableException) { element = null; }
            catch (COMException) { element = null; }
            catch (ArgumentException) { element = null; }
            return string.Empty;
        }

        internal static string Reflow(string raw)
        {
            string text = raw.Trim();
            return LineBreaks.Replace(text, line =>
            {
                int previous = line.Index - 1;
                int next = line.Index + line.Length;
                return IsEastAsian(text[previous]) && IsEastAsian(text[next]) ? string.Empty : " ";
            });
        }

        private static bool IsEastAsian(char character)
        {
            return (character >= '\u2E80' && character <= '\uA4CF')
                || (character >= '\uAC00' && character <= '\uD7AF')
                || (character >= '\uF900' && character <= '\uFAFF')
                || (character >= '\uFF00' && character <= '\uFFEF');
        }
    }
}
