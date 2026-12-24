// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using System.Text.RegularExpressions;

namespace Zetori.Replay.Export
{
    internal static class FFmpegProbe
    {
        private const int CapabilityFlagCount = 6;

        private static readonly Regex VersionPattern = new Regex(@"^ffmpeg version (\S+)", RegexOptions.Multiline);
        private static readonly Regex FramePattern = new Regex(@"(?:^|\s)frame=\s*(\d+)");
        private static readonly Regex RatePattern = new Regex(@"(?:^|\s)fps=\s*(\d+(?:\.\d+)?)");
        private static readonly Regex SpeedPattern = new Regex(@"(?:^|\s)speed=\s*(\d+(?:\.\d+)?(?:e[+-]?\d+)?)x");
        private static readonly char[] Blank = { ' ', '\t', '\r' };

        internal static string? ParseVersion(string output)
        {
            Match match = VersionPattern.Match(output);
            return match.Success ? match.Groups[1].Value : null;
        }

        internal static IReadOnlyList<FFmpegEncoder> ParseEncoders(string output)
        {
            var found = new List<FFmpegEncoder>();
            foreach (string line in output.Split('\n'))
            {
                string[] parts = line.Split(Blank, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 2 || parts[0].Length != CapabilityFlagCount || parts[0][0] != 'V') continue;
                if (FFmpegEncoder.Find(parts[1]) is FFmpegEncoder encoder) found.Add(encoder);
            }
            return found;
        }

        internal static bool TryParseProgress(string? line, out FFmpegProgress progress)
        {
            double? frame = Number(FramePattern, line);
            double? rate = Number(RatePattern, line);
            double? speed = Number(SpeedPattern, line);
            progress = new FFmpegProgress(frame.HasValue ? (int)Math.Min(int.MaxValue, frame.Value) : null, rate, speed);
            return frame.HasValue || rate.HasValue || speed.HasValue;
        }

        private static double? Number(Regex pattern, string? line)
        {
            if (line == null) return null;
            Match match = pattern.Match(line);
            return match.Success && double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double value)
                ? value
                : null;
        }
    }
}
