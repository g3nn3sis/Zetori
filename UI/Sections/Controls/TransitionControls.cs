// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.GameCamera.Transitions;

namespace Zetori.UI.Sections.Controls
{
    internal static class TransitionControls
    {
        private static TransitionSettings Settings => CasterConfig.Transitions;

        internal static void Draw(IControlSurface surface)
        {
            Settings.Enabled.Value = surface.FoldToggle("Transitions", Settings.Enabled.Value, out bool open);
            surface.Hint(Settings.Enabled);
            if (open) surface.Indented(() => DrawBlend(surface));
        }

        internal static void DrawWalls(IControlSurface surface)
        {
            Settings.AvoidWalls.Value = surface.Toggle("Avoid Walls", Settings.AvoidWalls.Value);
            surface.Hint(Settings.AvoidWalls);
            if (!Settings.AvoidWalls.Value) return;
            SettingSliders.Stepped(surface, "Wall Distance", Settings.WallDistance, 1f, 0.01f, "F2", "m");
            SettingSliders.Stepped(surface, "Return Time", Settings.ReturnTime, 1f, 0.05f, "F2", "s");
        }

        private static void DrawBlend(IControlSurface surface)
        {
            EnumChoice.Draw(surface, "Style", Settings.Style);
            SettingSliders.Stepped(surface, "Duration", Settings.Duration, 1f, 0.05f, "F2", "s");
            SettingSliders.Stepped(surface, "Position Lag", Settings.PositionSmoothing, 1f, 0.01f, "F2", "s");
            SettingSliders.Stepped(surface, "Aim Lag", Settings.RotationSmoothing, 1f, 0.01f, "F2", "s");
            SettingSliders.Stepped(surface, "Zoom Lag", Settings.ZoomSmoothing, 1f, 0.01f, "F2", "s");
        }
    }
}
