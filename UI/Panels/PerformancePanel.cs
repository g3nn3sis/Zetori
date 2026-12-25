// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Player;
using Zetori.Player.Performance;
using Zetori.UI.Icons;
using Zetori.UI.InGame;

namespace Zetori.UI.Panels
{
    internal static class PerformancePanel
    {
        private static readonly string[] Rows = new string[FrameHistory.Capacity];
        private const float FullFrameRate = 120f;
        private const float LongFrameMs = 50f;

        private static int revision = -1;
        private static string summary = string.Empty;
        private static string lows = string.Empty;
        private static string spikes = string.Empty;
        private static string advice = string.Empty;

        internal static string Summary()
        {
            FrameHistory history = FrameMonitor.History;
            if (revision == history.Revision) return summary;
            revision = history.Revision;
            if (history.Count == 0) return summary = "Measuring frame times...";

            float fps = 1000f / history.MeanMs(0);
            summary = $"{fps:F0} FPS  /  {DisplayFormat.Decimal(history.MeanMs(0))} ms";
            lows = $"1% low: {history.LowFps:F0} FPS  /  Peak: {DisplayFormat.Decimal(history.PeakMs)} ms";
            spikes = $"Frame spikes: {history.Spikes} in ~{history.Count}s";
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

        internal static void Draw(IPanelSurface panel)
        {
            Summary();
            if (panel is InGameSurface surface)
            {
                DrawGauges(surface);
                return;
            }
            panel.Label(Summary());
            panel.Hint("Average game FPS and frame time over the latest second.");
            if (FrameMonitor.History.Count > 0)
            {
                panel.Label(advice);
                panel.Label(spikes);
                panel.Hint("Frames taking at least twice the median frame time. Pauses over one second restart sampling.");
                panel.Label(lows);
                panel.Hint("FPS from the average of the slowest 1% of frames, plus the longest frame time in the same window.");
            }
            if (panel.Fold("Frame Time History")) panel.Indented(() => DrawHistory(panel));
            panel.Button("Restart Measurement", FrameMonitor.History.Reset);
            panel.Hint("Clear recent frame samples to compare changes.");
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

        private static void DrawHistory(IPanelSurface panel)
        {
            FrameHistory history = FrameMonitor.History;
            float longest = 0f;
            for (int age = 0; age < history.Count; age++) longest = Math.Max(longest, history.MeanMs(age));
            for (int age = 0; age < history.Count; age++)
            {
                panel.Label(Rows[age]);
                panel.ProgressBar(history.MeanMs(age) / longest);
                panel.Hint("Shorter bars mean faster frames. The slowest second fills the bar.");
            }
        }
    }
}
