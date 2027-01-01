// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef;
using Zetori.Base.Config;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections.AutoRef
{
    internal static class AutoRefVoiceControls
    {
        internal static void Draw(IControlSurface surface)
        {
            VoiceControls.Draw(surface, CasterConfig.AutoRefVoice, CasterConfig.AutoRefVoiceRate, CasterConfig.AutoRefVoicePitch,
                CasterConfig.AutoRefVoiceEffect, CasterConfig.AutoRefVolume);
            surface.Button("Test Voice", AutoRefController.TestVoice);
            surface.Hint("Say a test line so you can check everyone hears AutoRef.");
        }
    }
}
