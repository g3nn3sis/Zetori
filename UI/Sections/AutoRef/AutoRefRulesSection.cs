// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections.AutoRef
{
    internal static class AutoRefRulesSection
    {
        private const float SecondsPerMinute = 60f;
        private const float WholeSecond = 1f;
        private const float HalfMinute = 0.5f;
        private const float HalfSecond = 0.5f;

        private static readonly PresetList<int> roundsToWin = new PresetList<int>(("1", 1), ("2", 2), ("3", 3), ("5", 5));
        private static readonly PresetList<float> turnLengths = new PresetList<float>(("2 min", 120f), ("3 min", 180f), ("5 min", 300f));
        private static readonly PresetList<float> headStarts = new PresetList<float>(("5 s", 5f), ("10 s", 10f), ("15 s", 15f));

        internal static void Draw(IControlSurface surface)
        {
            if (!CasterConfig.AdvancedMode.Value)
            {
                DrawSimple(surface);
                return;
            }
            SettingSliders.Stepped(surface, "Timecap", CasterConfig.AutoRefTimecap, WholeSecond, WholeSecond, "F0", " s");
            SettingSliders.Stepped(surface, "Head Start", CasterConfig.AutoRefHeadStart, WholeSecond, WholeSecond, "F0", " s");
            SettingSliders.Stepped(surface, "Grace Period", CasterConfig.AutoRefGrace, SecondsPerMinute, HalfMinute, "F1", " min");
            SettingSliders.Whole(surface, "First To", CasterConfig.AutoRefFirstTo);
            SettingSliders.Stepped(surface, "Tie Window", CasterConfig.AutoRefTieWindow, WholeSecond, HalfSecond, "F1", " s");
            CasterConfig.AutoRefShowBounds.Value = surface.Toggle("Show Bounds", CasterConfig.AutoRefShowBounds.Value);
            surface.Hint(CasterConfig.AutoRefShowBounds);
            AutoRefVoiceControls.Draw(surface);
        }

        private static void DrawSimple(IControlSurface surface)
        {
            PresetControls.DrawSetting(surface, "Rounds To Win", roundsToWin, CasterConfig.AutoRefFirstTo);
            PresetControls.DrawSetting(surface, "Longest Turn", turnLengths, CasterConfig.AutoRefTimecap);
            PresetControls.DrawSetting(surface, "Head Start", headStarts, CasterConfig.AutoRefHeadStart);
            if (surface.Fold("More Rules")) surface.Indented(() => DrawFineRules(surface));
            AutoRefVoiceControls.Draw(surface);
        }

        private static void DrawFineRules(IControlSurface surface)
        {
            SettingSliders.Stepped(surface, "Grace Period", CasterConfig.AutoRefGrace, SecondsPerMinute, HalfMinute, "F1", " min");
            SettingSliders.Stepped(surface, "Tie Window", CasterConfig.AutoRefTieWindow, WholeSecond, HalfSecond, "F1", " s");
            CasterConfig.AutoRefShowBounds.Value = surface.Toggle("Show Bounds", CasterConfig.AutoRefShowBounds.Value);
            surface.Hint(CasterConfig.AutoRefShowBounds);
        }
    }
}
