// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.GameCamera.Webs
{
    internal static class WebNames
    {
        private const string Stem = "Cameras";

        internal static string Free(IReadOnlyCollection<string> taken)
        {
            int number = 1;
            while (taken.Contains($"{Stem} {number}", StringComparer.OrdinalIgnoreCase)) number++;
            return $"{Stem} {number}";
        }
    }
}
