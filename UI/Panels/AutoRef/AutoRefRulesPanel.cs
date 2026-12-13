// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.UI.Panels.Controls;

namespace Zetori.UI.Panels.AutoRef
{
    internal static class AutoRefRulesPanel
    {
        private const float SecondsPerMinute = 60f;
        private const float WholeSecond = 1f;
        private const float HalfMinute = 0.5f;
        private const float HalfSecond = 0.5f;

        internal static void Draw(IPanelSurface panel)
        {
            SettingSliders.Stepped(panel, "Timecap", CasterConfig.AutoRefTimecap, WholeSecond, WholeSecond, "F0", " s");
            SettingSliders.Stepped(panel, "Head Start", CasterConfig.AutoRefHeadStart, WholeSecond, WholeSecond, "F0", " s");
            SettingSliders.Stepped(panel, "Grace Period", CasterConfig.AutoRefGrace, SecondsPerMinute, HalfMinute, "F1", " min");
            SettingSliders.Whole(panel, "First To", CasterConfig.AutoRefFirstTo);
            SettingSliders.Stepped(panel, "Tie Window", CasterConfig.AutoRefTieWindow, WholeSecond, HalfSecond, "F1", " s");
            CasterConfig.AutoRefShowBounds.Value = panel.Toggle("Show Bounds", CasterConfig.AutoRefShowBounds.Value);
            panel.Hint(CasterConfig.AutoRefShowBounds);
            AutoRefVoiceControls.Draw(panel);
        }
    }
}
