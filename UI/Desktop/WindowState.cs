// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;

namespace Zetori.UI.Desktop
{
    internal static class WindowState
    {
        private const string PanelRow = "@panel";
        private const string FreeField = "free=";
        private const string ClosedField = "closed=true";
        private const int BareFields = 2;

        internal static string? WithoutFreePlace(string line, out string id, out (float X, float Y)? free)
        {
            id = string.Empty;
            free = null;
            string[] fields = line.Split('\t');
            if (!IsPanel(fields)) return line;
            id = fields[1];
            var kept = new List<string>(fields.Length);
            foreach (string field in fields)
                if (field.StartsWith(FreeField, StringComparison.Ordinal)) free = Place(field.Substring(FreeField.Length));
                else kept.Add(field);
            return kept.Count > BareFields ? string.Join("\t", kept) : null;
        }

        internal static HashSet<string> Closed(string state)
        {
            var closed = new HashSet<string>(StringComparer.Ordinal);
            foreach (string line in state.Split('\n'))
            {
                string[] fields = line.Split('\t');
                if (IsPanel(fields) && Array.IndexOf(fields, ClosedField, BareFields) >= 0) closed.Add(fields[1]);
            }
            return closed;
        }

        private static bool IsPanel(string[] fields) => fields.Length > BareFields && fields[0] == PanelRow;

        private static (float X, float Y)? Place(string text)
        {
            string[] parts = text.Split(',');
            return parts.Length == 2 && Coordinate(parts[0], out float x) && Coordinate(parts[1], out float y)
                ? (x, y)
                : ((float X, float Y)?)null;
        }

        internal static bool Coordinate(string text, out float value) =>
            float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            && !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
