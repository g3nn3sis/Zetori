// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;

namespace Zetori.UI.Sections.Controls
{
    internal static class InteractionSoundControls
    {
        internal static void Draw(IControlSurface surface)
        {
            CasterConfig.InteractionSoundsEnabled.Value = surface.Toggle("Interaction Sounds", CasterConfig.InteractionSoundsEnabled.Value);
            surface.Hint(CasterConfig.InteractionSoundsEnabled);
            if (!CasterConfig.AdvancedMode.Value) return;
            CasterConfig.InteractionVolume.Value = surface.Slider("Interaction Volume", CasterConfig.InteractionVolume.Value, 0f, 1f, "P0");
            surface.Hint(CasterConfig.InteractionVolume);
        }
    }
}
