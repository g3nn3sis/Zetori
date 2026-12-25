// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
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
        private const float VolumePercent = 0.01f;
        private const float VolumeStep = 5f;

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
            DrawPreset(panel, "Rounds To Win", roundsToWin, CasterConfig.AutoRefFirstTo);
            DrawPreset(panel, "Longest Turn", turnLengths, CasterConfig.AutoRefTimecap);
            DrawPreset(panel, "Head Start", headStarts, CasterConfig.AutoRefHeadStart);
            SettingSliders.Stepped(panel, "Referee Volume", CasterConfig.AutoRefVolume, VolumePercent, VolumeStep, "F0", "%");
            AutoRefVoiceControls.DrawTest(panel);
        }

        private static void DrawPreset<T>(IPanelSurface panel, string label, PresetList<T> presets, ConfigEntry<T> entry)
        {
            T current = entry.Value;
            T chosen = PresetControls.Draw(panel, label, presets, current);
            panel.Hint(entry);
            if (!EqualityComparer<T>.Default.Equals(chosen, current)) entry.Value = chosen;
        }
    }
}
