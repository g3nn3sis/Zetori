// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Music
{
    internal sealed class MediaState
    {
        public bool Active { get; set; }
        public bool Failed { get; set; }
        public bool Accepted { get; set; }
        public bool Playing { get; set; }
        public bool Previous { get; set; }
        public bool Next { get; set; }
        public bool Play { get; set; }
        public bool Pause { get; set; }
        public bool Toggle { get; set; }
        public string App { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Artist { get; set; } = string.Empty;
        public double Position { get; set; }
        public double Duration { get; set; }
        public bool CoverChanged { get; set; }
        public byte[]? Cover { get; set; }

        internal int Volume { get; set; } = -1;

        internal List<string> Outputs { get; } = new List<string> { "Automatic" };

        internal string? Mixer { get; set; }

        internal bool Matches(string name)
        {
            if (Mixer != null) return string.Equals(Mixer, name, StringComparison.OrdinalIgnoreCase);
            return string.Equals(App, name, StringComparison.OrdinalIgnoreCase)
                || App.EndsWith("!" + name, StringComparison.OrdinalIgnoreCase)
                || string.Equals(App, name + ".exe", StringComparison.OrdinalIgnoreCase)
                || App.EndsWith("\\" + name + ".exe", StringComparison.OrdinalIgnoreCase);
        }

        internal bool HasDuration => Duration > 0 && Duration <= TimeSpan.FromDays(7).TotalSeconds;

        internal float Seconds => HasDuration && Position > 0 ? (float)Math.Min(Position, Duration) : 0f;

        internal float Progress => HasDuration ? Seconds / (float)Duration : 0f;

        internal string? PlayCommand => !Active ? null
            : Playing && Pause ? "Pause"
            : !Playing && Play ? "Play"
            : Toggle ? "Toggle" : null;

        internal static string Caption(string title, int limit)
        {
            string text = title.Replace('<', '‹').Replace('>', '›').Replace('\n', ' ').Replace('\r', ' ').Trim();
            if (text.Length <= limit) return text;
            int end = char.IsHighSurrogate(text[limit - 1]) ? limit - 1 : limit;
            return text.Substring(0, end) + "…";
        }
    }
}
