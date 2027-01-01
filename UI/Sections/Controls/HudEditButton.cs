// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.GameCamera.Vr;
using Zetori.Hud.Editing;
using Zetori.Base.Config.Keys;

namespace Zetori.UI.Sections.Controls
{
    internal static class HudEditButton
    {
        internal static void Draw(IControlSurface surface)
        {
            if (VrCameraRig.HeadsetActive) return;
            surface.Button("Edit HUD Layout", HudEditor.Begin);
            surface.Hint($"Hide the app and move or resize the overlays with the mouse. {KeyNames.Of(CasterConfig.EditHudKey.Value)} does the same.");
        }
    }
}
