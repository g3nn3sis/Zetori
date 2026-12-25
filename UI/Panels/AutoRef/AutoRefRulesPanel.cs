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

        private static readonly PresetList<int> roundsToWin = new PresetList<int>(("1", 1), ("2", 2), ("3", 3), ("5", 5));
        private static readonly PresetList<float> turnLengths = new PresetList<float>(("2 min", 120f), ("3 min", 180f), ("5 min", 300f));
        private static readonly PresetList<float> headStarts = new PresetList<float>(("5 s", 5f), ("10 s", 10f), ("15 s", 15f));

        internal static void Draw(IPanelSurface panel)
        {
            if (!CasterConfig.AdvancedMode.Value)
            {
                DrawSimple(panel);
                return;
            }
            SettingSliders.Stepped(panel, "Timecap", CasterConfig.AutoRefTimecap, WholeSecond, WholeSecond, "F0", " s");
            SettingSliders.Stepped(panel, "Head Start", CasterConfig.AutoRefHeadStart, WholeSecond, WholeSecond, "F0", " s");
            SettingSliders.Stepped(panel, "Grace Period", CasterConfig.AutoRefGrace, SecondsPerMinute, HalfMinute, "F1", " min");
            SettingSliders.Whole(panel, "First To", CasterConfig.AutoRefFirstTo);
            SettingSliders.Stepped(panel, "Tie Window", CasterConfig.AutoRefTieWindow, WholeSecond, HalfSecond, "F1", " s");
            CasterConfig.AutoRefShowBounds.Value = panel.Toggle("Show Bounds", CasterConfig.AutoRefShowBounds.Value);
            panel.Hint(CasterConfig.AutoRefShowBounds);
            AutoRefVoiceControls.Draw(panel);
        }

        private static void DrawSimple(IPanelSurface panel)
        {
            PresetControls.DrawSetting(panel, "Rounds To Win", roundsToWin, CasterConfig.AutoRefFirstTo);
            PresetControls.DrawSetting(panel, "Longest Turn", turnLengths, CasterConfig.AutoRefTimecap);
            PresetControls.DrawSetting(panel, "Head Start", headStarts, CasterConfig.AutoRefHeadStart);
            if (panel.Fold("More Rules")) panel.Indented(() => DrawFineRules(panel));
            AutoRefVoiceControls.Draw(panel);
        }

        private static void DrawFineRules(IPanelSurface panel)
        {
            SettingSliders.Stepped(panel, "Grace Period", CasterConfig.AutoRefGrace, SecondsPerMinute, HalfMinute, "F1", " min");
            SettingSliders.Stepped(panel, "Tie Window", CasterConfig.AutoRefTieWindow, WholeSecond, HalfSecond, "F1", " s");
            CasterConfig.AutoRefShowBounds.Value = panel.Toggle("Show Bounds", CasterConfig.AutoRefShowBounds.Value);
            panel.Hint(CasterConfig.AutoRefShowBounds);
        }
    }
}
