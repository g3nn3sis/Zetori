// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using System.Text.RegularExpressions;

namespace Zetori.UI
{
    internal static class DisplayFormat
    {
        private const long BytesPerUnit = 1024;

        private static readonly string[] SizeUnits = { "KB", "MB", "GB", "TB" };
        private static readonly Regex NoParseTag = new Regex("</?noparse>", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly NumberFormatInfo Numbers = new NumberFormatInfo { PercentPositivePattern = 1, PercentNegativePattern = 1 };

        internal static string Number(float value, string format) => value.ToString(format, Numbers);

        internal static string Clock(float seconds)
        {
            var span = TimeSpan.FromSeconds(Math.Max(0f, seconds));
            return span.TotalHours >= 1d
                ? span.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
                : span.ToString(@"m\:ss", CultureInfo.InvariantCulture);
        }

        internal static string NoParse(string text)
        {
            string stripped = text;
            string previous;
            do
            {
                previous = stripped;
                stripped = NoParseTag.Replace(stripped, string.Empty);
            }
            while (stripped != previous);
            return "<noparse>" + stripped + "</noparse>";
        }

        internal static string Decimal(float value) => value.ToString("0.0", CultureInfo.InvariantCulture);

        internal static string FileSize(long bytes)
        {
            if (bytes < BytesPerUnit) return $"{bytes} B";
            double size = bytes / (double)BytesPerUnit;
            int unit = 0;
            while (size >= BytesPerUnit && unit < SizeUnits.Length - 1)
            {
                size /= BytesPerUnit;
                unit++;
            }
            return size.ToString(size < 10d ? "0.0" : "0", CultureInfo.InvariantCulture) + " " + SizeUnits[unit];
        }
    }
}
