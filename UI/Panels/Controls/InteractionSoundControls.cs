// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;

namespace Zetori.UI.Panels.Controls
{
    internal static class InteractionSoundControls
    {
        internal static void Draw(IPanelSurface panel)
        {
            CasterConfig.InteractionSoundsEnabled.Value = panel.Toggle("Interaction Sounds", CasterConfig.InteractionSoundsEnabled.Value);
            panel.Hint(CasterConfig.InteractionSoundsEnabled);
            if (!CasterConfig.AdvancedMode.Value) return;
            CasterConfig.InteractionVolume.Value = panel.Slider("Interaction Volume", CasterConfig.InteractionVolume.Value, 0f, 1f, "P0");
            panel.Hint(CasterConfig.InteractionVolume);
        }
    }
}
