// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Player;
using Zetori.Player.Performance;
using Zetori.UI.Icons;
using Zetori.UI.InGame;

namespace Zetori.UI.Sections
{
    internal static class PerformanceSection
    {
        private static readonly string[] Rows = new string[FrameHistory.Capacity];
        private const float FullFrameRate = 120f;
        private const float LongFrameMs = 50f;

        private static int revision = -1;
        private static string summary = string.Empty;
        private static string advice = string.Empty;

        internal static string Summary()
        {
            FrameHistory history = FrameMonitor.History;
            if (revision == history.Revision) return summary;
            revision = history.Revision;
            if (history.Count == 0) return summary = "Measuring frame times...";

            float fps = 1000f / history.MeanMs(0);
            summary = $"{fps:F0} FPS  /  {DisplayFormat.Decimal(history.MeanMs(0))} ms";
            advice = fps < FrameRateThresholds.Warning
                ? "Try lowering render resolution and compare FPS in the same scene."
                : history.Spikes > 0
                    ? "Try pausing background captures and compare spike counts."
                    : "Frame pacing looks steady.";
            for (int age = 0; age < history.Count; age++)
            {
                string time = age == 0 ? "Latest" : $"~{age}s ago";
                Rows[age] = $"{time}   {DisplayFormat.Decimal(history.MeanMs(age))} ms";
            }
            return summary;
        }

        internal static void Draw(IControlSurface surface)
        {
            Summary();
            if (surface is InGameSurface headset) DrawGauges(headset);
        }

        private static void DrawGauges(InGameSurface surface)
        {
            FrameHistory history = FrameMonitor.History;
            if (history.Count == 0)
            {
                surface.Label(summary);
                return;
            }
            float fps = 1000f / history.MeanMs(0);
            using (surface.Row())
            {
                surface.Stat($"{fps:F0}", "FPS", (int)IconGlyph.Gauge, fps / FullFrameRate);
                surface.Hint("Average game FPS over the latest second.");
                surface.Stat($"{history.LowFps:F0}", "1% low", (int)IconGlyph.Smooth, history.LowFps / FullFrameRate);
                surface.Hint("FPS from the average of the slowest 1% of frames.");
            }
            using (surface.Row())
            {
                surface.Stat($"{DisplayFormat.Decimal(history.PeakMs)} ms", "Longest frame", (int)IconGlyph.Stopwatch, history.PeakMs / LongFrameMs);
                surface.Stat($"{history.Spikes}", "Spikes", (int)IconGlyph.Alert, history.Spikes / (float)Math.Max(1, history.Count));
                surface.Hint("Frames taking at least twice the median frame time.");
            }
            surface.Label(advice);
            if (surface.Fold("Frame Time History")) DrawHistory(surface);
            surface.Button("Restart Measurement", history.Reset);
            surface.Hint("Clear recent frame samples to compare changes.");
        }

        private static void DrawHistory(IControlSurface surface)
        {
            FrameHistory history = FrameMonitor.History;
            float longest = 0f;
            for (int age = 0; age < history.Count; age++) longest = Math.Max(longest, history.MeanMs(age));
            for (int age = 0; age < history.Count; age++)
            {
                surface.Label(Rows[age]);
                surface.ProgressBar(history.MeanMs(age) / longest);
                surface.Hint("Shorter bars mean faster frames. The slowest second fills the bar.");
            }
        }
    }
}
