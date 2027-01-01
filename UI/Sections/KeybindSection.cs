// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config.Keys;

namespace Zetori.UI.Sections
{
    internal static class KeybindSection
    {
        internal static void DrawConflicts(IControlSurface surface)
        {
            IReadOnlyList<string> conflicts = KeyConflicts.Current;
            if (conflicts.Count == 0) return;
            surface.Label(conflicts.Count == 1 ? "One key does two things at once:" : $"{conflicts.Count} keys do two things at once:");
            foreach (string conflict in conflicts) surface.Label(conflict);
        }
    }
}
