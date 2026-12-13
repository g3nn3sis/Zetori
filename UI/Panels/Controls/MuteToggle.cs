// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Player.Moderation;

namespace Zetori.UI.Panels.Controls
{
    internal static class MuteToggle
    {
        private const string Label = "Mute";
        private const string Help = "Silence this player's voice. Only affects what you hear.";

        internal static void Draw(IPanelSurface panel, GorillaPlayerScoreboardLine? line)
        {
            if (line == null)
            {
                panel.Toggle(Label, false, interactable: false);
                panel.Hint(Help);
                return;
            }
            bool muted = PlayerMute.IsMuted(line);
            bool chosen = panel.Toggle(Label, muted);
            panel.Hint(Help);
            if (chosen != muted) PlayerMute.Set(line, !muted);
        }
    }
}
