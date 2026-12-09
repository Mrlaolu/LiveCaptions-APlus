using System;

namespace LiveCaptionsOverlay
{
    internal sealed class CaptionTranscript
    {
        private const int OverlapAnchorLength = 12;
        private const int MaximumLength = 32000;
        private const int LengthAfterTrim = 28000;

        private string history = string.Empty;
        private string snapshot = string.Empty;

        internal string Text { get; private set; }

        internal CaptionTranscript()
        {
            Text = string.Empty;
        }

        internal void AddSnapshot(string next, bool newSource)
        {
            if (string.IsNullOrEmpty(next) || next == snapshot)
                return;

            if (snapshot.Length > 0)
            {
                int retainedStart = newSource ? -1 : FindRetainedStart(snapshot, next);
                if (retainedStart > 0)
                    history += snapshot.Substring(0, retainedStart);
                else if (retainedStart < 0)
                    history += snapshot + Environment.NewLine;
            }

            snapshot = next;
            if (history.Length + snapshot.Length > MaximumLength && history.Length > 0)
            {
                int remove = Math.Min(history.Length, history.Length + snapshot.Length - LengthAfterTrim);
                if (remove < history.Length && char.IsLowSurrogate(history[remove]))
                    remove++;
                history = history.Substring(remove);
            }
            Text = history + snapshot;
        }

        private static int FindRetainedStart(string previous, string next)
        {
            int sharedStart = CommonPrefixLength(previous, 0, next);
            if (sharedStart == Math.Min(previous.Length, next.Length))
                return 0;

            // The new snapshot can retain a suffix of the old one and revise words at its end.
            int bestStart = 0;
            int bestLength = sharedStart;
            if (next.Length >= OverlapAnchorLength && previous.Length > OverlapAnchorLength)
            {
                string anchor = next.Substring(0, OverlapAnchorLength);
                int start = previous.IndexOf(anchor, 1, StringComparison.Ordinal);
                while (start >= 0)
                {
                    int matchLength = CommonPrefixLength(previous, start, next);
                    if (matchLength > bestLength && previous.Length - start - matchLength <= OverlapAnchorLength * 2)
                    {
                        bestStart = start;
                        bestLength = matchLength;
                    }
                    start = previous.IndexOf(anchor, start + 1, StringComparison.Ordinal);
                }
            }

            if (bestStart > 0)
                return bestStart;

            // A common beginning indicates a correction to the active snapshot.
            return sharedStart >= OverlapAnchorLength || sharedStart >= Math.Max(2, previous.Length / 2) ? 0 : -1;
        }

        internal static int CommonPrefixLength(string previous, int start, string next)
        {
            int limit = Math.Min(previous.Length - start, next.Length);
            int length = 0;
            while (length < limit && previous[start + length] == next[length])
                length++;
            return length;
        }
    }
}
