// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.GameCamera.Vr;
using Zetori.Hud.Editing;
using Zetori.Hud.Layout;

namespace Zetori.UI.Panels.Controls
{
    internal static class SimpleOverlayControls
    {
        private static readonly PresetList<float> sizes = new PresetList<float>(("Small", 0.75f), ("Medium", 1f), ("Large", 1.35f));

        internal static void Draw(IPanelSurface panel, ConfigEntry<float> scale, HudSlot? slot)
        {
            PresetControls.DrawSetting(panel, "Size", sizes, scale);
            DrawMove(panel, slot);
        }

        internal static void DrawMove(IPanelSurface panel, HudSlot? slot)
        {
            if (VrCameraRig.HeadsetActive)
            {
                if (slot.HasValue) PositionPicker.Draw(panel, slot.Value);
                return;
            }
            panel.Button("Move It On Screen", HudEditor.Begin);
            panel.Hint("Hide the panels, then drag the overlay to where you want it.");
        }
    }
}
