// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;
using UnityEngine.InputSystem;

namespace Zetori.Base.Config.Keys
{
    internal static class KeyNames
    {
        private const string DigitPrefix = "Digit";

        private static readonly Dictionary<Key, string> named = new Dictionary<Key, string>();

        internal static string Of(Key key)
        {
            if (named.TryGetValue(key, out string? name)) return name;
            name = Name(key);
            named[key] = name;
            return name;
        }

        private static string Name(Key key)
        {
            switch (key)
            {
                case Key.None: return "None";
                case Key.Slash: return "/";
                case Key.Backslash: return "\\";
                case Key.LeftBracket: return "[";
                case Key.RightBracket: return "]";
                case Key.Comma: return ",";
                case Key.Period: return ".";
                case Key.Semicolon: return ";";
                case Key.Quote: return "'";
                case Key.Backquote: return "`";
                case Key.Minus: return "-";
                case Key.Equals: return "=";
                case Key.Escape: return "Esc";
            }
            string name = key.ToString();
            if (name.StartsWith(DigitPrefix, StringComparison.Ordinal)) return name.Substring(DigitPrefix.Length);
            return SplitWords(name);
        }

        private static string SplitWords(string name)
        {
            var builder = new StringBuilder(name.Length + 4);
            for (int i = 0; i < name.Length; i++)
            {
                if (i > 0 && StartsNewWord(name[i - 1], name[i])) builder.Append(' ');
                builder.Append(name[i]);
            }
            return builder.ToString();
        }

        private static bool StartsNewWord(char previous, char current) =>
            char.IsLower(previous) && (char.IsUpper(current) || char.IsDigit(current));
    }
}
