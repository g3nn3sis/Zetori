// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.GameCamera.Transitions;

namespace Zetori.UI.Panels.Controls
{
    internal static class TransitionControls
    {
        private static TransitionSettings Settings => CasterConfig.Transitions;

        internal static void Draw(IPanelSurface panel)
        {
            Settings.Enabled.Value = panel.FoldToggle("Transitions", Settings.Enabled.Value, out bool open);
            panel.Hint(Settings.Enabled);
            if (open) panel.Indented(() => DrawBlend(panel));
        }

        internal static void DrawWalls(IPanelSurface panel)
        {
            Settings.AvoidWalls.Value = panel.Toggle("Avoid Walls", Settings.AvoidWalls.Value);
            panel.Hint(Settings.AvoidWalls);
            if (!Settings.AvoidWalls.Value) return;
            SettingSliders.Stepped(panel, "Wall Distance", Settings.WallDistance, 1f, 0.01f, "F2", "m");
            SettingSliders.Stepped(panel, "Return Time", Settings.ReturnTime, 1f, 0.05f, "F2", "s");
        }

        private static void DrawBlend(IPanelSurface panel)
        {
            EnumChoice.Draw(panel, "Style", Settings.Style);
            SettingSliders.Stepped(panel, "Duration", Settings.Duration, 1f, 0.05f, "F2", "s");
            SettingSliders.Stepped(panel, "Position Lag", Settings.PositionSmoothing, 1f, 0.01f, "F2", "s");
            SettingSliders.Stepped(panel, "Aim Lag", Settings.RotationSmoothing, 1f, 0.01f, "F2", "s");
            SettingSliders.Stepped(panel, "Zoom Lag", Settings.ZoomSmoothing, 1f, 0.01f, "F2", "s");
        }
    }
}
