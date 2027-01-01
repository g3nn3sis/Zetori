// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config.Keys;

namespace Zetori.UI.Panels
{
    internal static class KeybindPanel
    {
        internal static void DrawConflicts(IPanelSurface panel)
        {
            IReadOnlyList<string> conflicts = KeyConflicts.Current;
            if (conflicts.Count == 0) return;
            panel.Label(conflicts.Count == 1 ? "One key does two things at once:" : $"{conflicts.Count} keys do two things at once:");
            foreach (string conflict in conflicts) panel.Label(conflict);
        }
    }
}
