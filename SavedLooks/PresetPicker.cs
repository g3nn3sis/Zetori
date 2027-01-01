// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.SavedLooks
{
    internal static class PresetPicker
    {
        internal static void Use(ZfxPreset preset)
        {
            CasterConfig.Zfx.Pick(preset);
            CasterConfig.Sky.Use(preset.Sky);
        }
    }
}
