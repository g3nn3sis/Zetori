// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal static class ExportResolution
    {
        internal static IReadOnlyList<int> Tiers { get; } = Array.AsReadOnly(new[] { 720, 1080, 1440, 2160 });

        internal static (int Width, int Height) Size(ExportAspect aspect, int tier) => aspect switch
        {
            ExportAspect.Portrait => (tier, tier * 16 / 9),
            ExportAspect.Square => (tier, tier),
            ExportAspect.Tall => (tier, tier * 5 / 4),
            _ => (tier * 16 / 9, tier)
        };

        internal static bool TryMatch(int width, int height, out ExportAspect aspect, out int tier)
        {
            tier = Math.Min(width, height);
            aspect = ExportAspect.Landscape;
            if (!Tiers.Contains(tier)) return false;
            foreach (ExportAspect candidate in (ExportAspect[])Enum.GetValues(typeof(ExportAspect)))
            {
                if (Size(candidate, tier) != (width, height)) continue;
                aspect = candidate;
                return true;
            }
            return false;
        }
    }
}
