// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera.Vr;
using Zetori.UI.InGame;

namespace Zetori.UI.Discovery
{
    internal sealed class VrHintSignals
    {
        private bool wasOpen;

        internal int PanelOpenings { get; private set; }
        internal bool HeldPanel { get; private set; }
        internal bool VisitedPlayers { get; private set; }
        internal bool VisitedVrCamera { get; private set; }
        internal bool SawTablet { get; private set; }
        internal bool ToggledTablet { get; private set; }

        internal void Update(InGamePanel? panel)
        {
            bool open = panel != null && panel.IsOpen;
            if (open && !wasOpen) PanelOpenings++;
            wasOpen = open;
            HeldPanel |= panel != null && panel.IsHeld;
            VisitedPlayers |= panel != null && panel.ShowsPlayers;
            VisitedVrCamera |= panel != null && panel.ShowsVrCamera;
            SawTablet |= VrCameraDirector.TabletPose != null;
            ToggledTablet |= VrCameraRig.TabletToggled;
        }
    }
}
