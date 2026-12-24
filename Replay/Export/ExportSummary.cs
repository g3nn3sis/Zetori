// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;

namespace Zetori.Replay.Export
{
    internal static class ExportSummary
    {
        internal static IReadOnlyList<string> Lines(RenderJob job, string camera, RenderEstimate estimate)
        {
            var lines = new List<string>
            {
                $"Camera: {camera}",
                $"Resolution: {job.Width} \u00d7 {job.Height}",
                $"Frame Rate: {job.Fps} FPS",
                $"Duration: {Time(estimate.Duration)}",
                $"Audio: {Audio(job.Audio)}",
                $"ZFX: {Zfx(job)}",
                $"Output: {Output(job.Format)}",
                $"File Size: about {UI.DisplayFormat.FileSize(estimate.Bytes)}"
            };
            if (job.MotionBlurSamples > RenderJob.MinimumMotionBlurSamples) lines.Add($"Motion Blur: {job.MotionBlurSamples} samples");
            if (job.Supersampling > RenderJob.MinimumSupersampling)
                lines.Add($"Supersampling: {job.Supersampling.ToString("0.##", CultureInfo.InvariantCulture)}\u00d7");
            return lines;
        }

        internal static string Time(double seconds)
        {
            var span = TimeSpan.FromMilliseconds(Math.Round(Math.Max(0.0, seconds) * 1000.0));
            return span.ToString(span.TotalHours >= 1.0 ? @"h\:mm\:ss\.fff" : @"mm\:ss\.fff", CultureInfo.InvariantCulture);
        }

        private static string Audio(AudioOptions audio)
        {
            if (!audio.Enabled) return "None";
            if (audio.IncludeVoices && audio.IncludeEffects) return audio.UseMixer ? "Custom Mix" : "Original Levels";
            string only = audio.IncludeVoices ? "Voices Only" : "Sound Effects Only";
            return audio.UseMixer ? $"{only}, Custom Mix" : only;
        }

        private static string Zfx(RenderJob job) =>
            !job.Includes(RenderOptions.Zfx) ? "Off" : job.ZfxQualityOverride?.ToString() ?? "As In Game";

        private static string Output(RenderFormat format) => format switch
        {
            RenderFormat.H264 => "MP4 (H.264)",
            RenderFormat.H265 => "MP4 (H.265)",
            RenderFormat.PngSequence => "PNG sequence",
            _ => "Transparent PNG sequence"
        };
    }
}
