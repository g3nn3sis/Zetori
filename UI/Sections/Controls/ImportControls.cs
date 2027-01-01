// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera.Vr;
using Zetori.Shared.Importing;
using Zetori.UI.InGame;

namespace Zetori.UI.Sections.Controls
{
    internal static class ImportControls
    {
        private const string PickOnScreen = "Pick the file in the window on your PC screen.";

        internal static bool Draw<T>(IControlSurface surface, FileImport<T> import, string label, string hint) where T : class
        {
            bool headset = surface is InGameSurface;
            bool imported = (headset || surface is DesktopSurface && Event.current.type == EventType.Layout) && import.Poll();
            surface.Button(label, import.Pick, !import.IsRunning);
            surface.Hint(hint);
            if (headset && import.IsRunning && VrCameraRig.HeadsetActive) surface.Label(PickOnScreen);
            if (import.Status is string status) surface.Label(status);
            return imported;
        }
    }
}
