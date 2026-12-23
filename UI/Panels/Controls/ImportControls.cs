// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera.Vr;
using Zetori.Shared.Importing;
using Zetori.UI.InGame;

namespace Zetori.UI.Panels.Controls
{
    internal static class ImportControls
    {
        private const string PickOnScreen = "Pick the file in the window on your PC screen.";

        internal static bool Draw<T>(IPanelSurface panel, FileImport<T> import, string label, string hint) where T : class
        {
            bool headset = panel is InGameSurface;
            bool imported = (headset || panel is Panel && Event.current.type == EventType.Layout) && import.Poll();
            panel.Button(label, import.Pick, !import.IsRunning);
            panel.Hint(hint);
            if (headset && import.IsRunning && VrCameraRig.HeadsetActive) panel.Label(PickOnScreen);
            if (import.Status is string status) panel.Label(status);
            return imported;
        }
    }
}
