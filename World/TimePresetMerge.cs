// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.World
{
    internal static class TimePresetMerge
    {
        internal static List<TimePreset> Into(List<TimePreset> saved, IReadOnlyList<TimePreset> imported, int limit)
        {
            int free = limit - saved.Count;
            var accepted = new List<TimePreset>();
            foreach (TimePreset preset in imported)
            {
                if (saved.RemoveAll(existing => existing.IsNamed(preset.Name)) == 0 && free-- <= 0) continue;
                accepted.Add(preset);
            }
            saved.InsertRange(0, accepted);
            return accepted;
        }
    }
}
