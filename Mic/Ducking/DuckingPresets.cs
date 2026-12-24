// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Mic.Ducking
{
    internal static class DuckingPresets
    {
        internal static DuckingProfile For(DuckingPreset preset, DuckingProfile custom) => preset switch
        {
            DuckingPreset.Gentle => new DuckingProfile(-36f, 6f, 6f, 0.08f, 0.4f, 0.8f),
            DuckingPreset.Standard => new DuckingProfile(-36f, 6f, 12f, 0.05f, 0.35f, 0.5f),
            DuckingPreset.Strong => new DuckingProfile(-40f, 6f, 20f, 0.03f, 0.5f, 0.6f),
            _ => custom
        };
    }
}
