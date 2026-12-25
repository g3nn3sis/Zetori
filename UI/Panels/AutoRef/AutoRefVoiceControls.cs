// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels.AutoRef
{
    internal static class AutoRefVoiceControls
    {
        internal static void Draw(IPanelSurface panel)
        {
            VoiceControls.Draw(panel, CasterConfig.AutoRefVoice, CasterConfig.AutoRefVoiceRate, CasterConfig.AutoRefVoicePitch,
                CasterConfig.AutoRefVoiceEffect, CasterConfig.AutoRefVolume);
            DrawTest(panel);
        }

        internal static void DrawTest(IPanelSurface panel)
        {
            panel.Button("Test Voice", AutoRefController.TestVoice);
            panel.Hint("Say a test line so you can check everyone hears AutoRef.");
        }
    }
}
