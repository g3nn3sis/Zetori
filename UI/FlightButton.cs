// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine.InputSystem;
using Zetori.Hud.Editing;

namespace Zetori.UI
{
    internal static class FlightButton
    {
        private static bool startedOnInterface;

        internal static bool Held(Mouse mouse)
        {
            if (!mouse.rightButton.isPressed) startedOnInterface = false;
            else if (mouse.rightButton.wasPressedThisFrame)
                startedOnInterface = HudEditor.PointerOverOverlay || PanelOrchestrator.IsPointerOverPanel(mouse.position.ReadValue());
            return mouse.rightButton.isPressed && !startedOnInterface;
        }
    }
}
