// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera.Vr;
using Zetori.Shared.Importing;

namespace Zetori.UI.Panels.Controls
{
    internal static class ImportControls
    {
        private const string PickOnScreen = "Pick the file in the window on your PC screen.";

        internal static bool Draw<T>(IPanelSurface panel, FileImport<T> import, string label, string hint) where T : class
        {
            bool imported = import.Poll();
            panel.Button(label, import.Start, !import.IsRunning);
            panel.Hint(hint);
            if (import.IsRunning && VrCameraRig.HeadsetActive) panel.Label(PickOnScreen);
            if (import.Status is string status) panel.Label(status);
            return imported;
        }
    }
}
