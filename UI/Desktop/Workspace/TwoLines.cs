// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace
{
    internal static class TwoLines
    {
        internal static string Split(string text, int longest)
        {
            if (text.Length <= longest) return text;
            int best = -1;
            for (int i = text.IndexOf(' '); i >= 0; i = text.IndexOf(' ', i + 1))
                if (best < 0 || LongerPart(text, i) < LongerPart(text, best)) best = i;
            return best < 0 ? text : text.Substring(0, best) + "\n" + text.Substring(best + 1);
        }

        private static int LongerPart(string text, int gap) => Math.Max(gap, text.Length - gap - 1);
    }
}
