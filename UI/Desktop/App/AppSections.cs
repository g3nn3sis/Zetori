// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.App
{
    internal static class AppSections
    {
        internal static string Description(string section) => section switch
        {
            "Play" => "Rooms, maps and your player",
            "Look" => "Light, effects, skies and time of day",
            "Camera" => "Camera modes, framing, replays and video export",
            "Overlays" => "What is drawn over the game window",
            "Match" => "Referee, tag control, sound and OBS",
            "Settings" => "Presets, keys and how Zetori looks",
            _ => string.Empty
        };
    }
}
