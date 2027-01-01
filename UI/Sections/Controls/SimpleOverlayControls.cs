// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.GameCamera.Vr;
using Zetori.Hud.Editing;
using Zetori.Hud.Layout;

namespace Zetori.UI.Sections.Controls
{
    internal static class SimpleOverlayControls
    {
        private static readonly PresetList<float> sizes = new PresetList<float>(("Small", 0.75f), ("Medium", 1f), ("Large", 1.35f));

        internal static void Draw(IControlSurface surface, ConfigEntry<float> scale, HudSlot? slot)
        {
            PresetControls.DrawSetting(surface, "Size", sizes, scale);
            if (slot.HasValue) PositionPicker.Draw(surface, slot.Value);
            DrawMove(surface);
        }

        internal static void DrawMove(IControlSurface surface)
        {
            if (VrCameraRig.HeadsetActive) return;
            surface.Button("Move It On Screen", HudEditor.Begin);
            surface.Hint("Hide the app, then drag the overlay to where you want it.");
        }
    }
}
