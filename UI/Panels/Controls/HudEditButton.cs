// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.GameCamera.Vr;
using Zetori.Hud.Editing;
using Zetori.Base.Config.Keys;

namespace Zetori.UI.Panels.Controls
{
    internal static class HudEditButton
    {
        internal static void Draw(IPanelSurface panel)
        {
            if (VrCameraRig.HeadsetActive) return;
            panel.Button("Edit HUD Layout", HudEditor.Begin);
            panel.Hint($"Hide the panels and move or resize the overlays with the mouse. {KeyNames.Of(CasterConfig.EditHudKey.Value)} does the same.");
        }
    }
}
