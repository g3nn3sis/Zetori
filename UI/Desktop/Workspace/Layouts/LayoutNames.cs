// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;

namespace Zetori.UI.Desktop.Workspace.Layouts
{
    internal static class LayoutNames
    {
        internal const int Longest = 64;
        internal const string Extension = ".layout";
        private const int LongestFile = 100, KeptStart = 80;
        private static readonly string[] Devices = { "con", "prn", "aux", "nul" };

        internal static bool IsUsable(string? name)
        {
            if (string.IsNullOrWhiteSpace(name) || name!.Length > Longest) return false;
            foreach (char c in name)
                if (char.IsControl(c) || c == '\u2028' || c == '\u2029') return false;
            return true;
        }

        internal static void Check(string name)
        {
            if (!IsUsable(name)) throw new ArgumentException("A layout name is 1 to 64 characters on one line, without tabs.", nameof(name));
        }

        internal static string FileName(string name)
        {
            string key = name.ToLowerInvariant();
            var file = new StringBuilder();
            for (int i = 0; i < key.Length; i++)
            {
                char c = key[i];
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_' && i > 0) file.Append(c);
                else file.Append('%').Append(((int)c).ToString("x4"));
            }
            string text = file.ToString();
            if (IsDevice(text)) text = "_" + text;
            if (text.Length > LongestFile) text = text.Substring(0, KeptStart) + "-" + Hash(key).ToString("x16");
            return text + Extension;
        }

        private static bool IsDevice(string text) => Array.IndexOf(Devices, text) >= 0 ||
            text.Length == 4 && char.IsDigit(text[3]) &&
            (text.StartsWith("com", StringComparison.Ordinal) || text.StartsWith("lpt", StringComparison.Ordinal));

        private static ulong Hash(string text)
        {
            ulong hash = 14695981039346656037;
            foreach (char c in text) hash = unchecked((hash ^ c) * 1099511628211);
            return hash;
        }
    }
}
