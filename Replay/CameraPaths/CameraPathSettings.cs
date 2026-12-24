// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.Replay.CameraPaths
{
    internal sealed class CameraPathSettings
    {
        private const string Section = "Camera Path";

        internal CameraPathSettings(ConfigFile config)
        {
            ShowTimeline = config.Bind(Section, "Show Timeline Editor", false, "Show the keyframe timeline while a replay plays.");
            ShowPath = config.Bind(Section, "Show Path In World", true, "Draw the camera path and its keyframes in the replay.");
            PathColor = config.Bind(Section, "Path Color", "B48CFF", "Colour of the drawn path, as a hex code.");
            SelectedColor = config.Bind(Section, "Selected Color", "FFD933", "Colour of selected keyframes, as a hex code.");
            Opacity = config.Bind(Section, "Path Opacity", 0.85f, new ConfigDescription("How solid the drawn path is.", new AcceptableValueRange<float>(0.1f, 1f)));
            Quality = config.Bind(Section, "Path Detail", 12, new ConfigDescription("Line pieces drawn between two keyframes.", new AcceptableValueRange<int>(2, 32)));
            Snapping = config.Bind(Section, "Snap Keyframes", true, "Dragged keyframes snap to frames, markers and the playhead.");
        }

        internal ConfigEntry<bool> ShowTimeline { get; }

        internal ConfigEntry<bool> ShowPath { get; }

        internal ConfigEntry<string> PathColor { get; }

        internal ConfigEntry<string> SelectedColor { get; }

        internal ConfigEntry<float> Opacity { get; }

        internal ConfigEntry<int> Quality { get; }

        internal ConfigEntry<bool> Snapping { get; }
    }
}
