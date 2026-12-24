// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Text;

namespace Zetori.Replay.Export
{
    internal static class CommandLineQuoting
    {
        private static readonly char[] NeedsQuotes = { ' ', '\t', '\n', '\v', '"' };

        internal static string Join(IEnumerable<string> arguments) => string.Join(" ", arguments.Select(Quote));

        internal static string Quote(string argument)
        {
            if (argument.Length > 0 && argument.IndexOfAny(NeedsQuotes) < 0) return argument;
            var quoted = new StringBuilder("\"");
            int backslashes = 0;
            foreach (char character in argument)
            {
                if (character == '\\')
                {
                    backslashes++;
                    continue;
                }
                quoted.Append('\\', character == '"' ? backslashes * 2 + 1 : backslashes).Append(character);
                backslashes = 0;
            }
            return quoted.Append('\\', backslashes * 2).Append('"').ToString();
        }
    }
}
