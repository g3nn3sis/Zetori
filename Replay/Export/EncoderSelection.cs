// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal static class EncoderSelection
    {
        private const int HardwareH264Limit = 4096;

        internal static EncoderChoice Choose(RenderJob job, IReadOnlyCollection<FFmpegEncoder> available)
        {
            if (job.IsImageSequence) return new EncoderChoice(null, true, false, "Image sequences are written directly, without an encoder.");
            string codec = job.Format == RenderFormat.H264 ? "H.264" : "H.265";
            FFmpegEncoder[] installed = FFmpegEncoder.All.Where(encoder => encoder.Format == job.Format && available.Contains(encoder)).ToArray();
            FFmpegEncoder[] usable = installed.Where(encoder => Fits(encoder, job)).ToArray();

            FFmpegEncoder? wanted = job.Encoder == EncoderPreference.Auto
                ? usable.FirstOrDefault(encoder => encoder.IsHardware)
                : usable.FirstOrDefault(encoder => encoder.Vendor == job.Encoder);
            if (wanted != null) return new EncoderChoice(wanted, true, false, $"{wanted.DisplayName} will be used.");

            string why = Why(job, codec, installed);
            FFmpegEncoder? software = usable.FirstOrDefault(encoder => !encoder.IsHardware);
            if (software != null) return new EncoderChoice(software, true, true, $"{why}, so {software.DisplayName} will be used.");
            string remedy = usable.Length > 0
                ? $"Choose Auto to use {usable[0].DisplayName}."
                : $"Add an FFmpeg build with a {codec} encoder to Zetori/Encoder, choose another codec or export a PNG sequence.";
            return new EncoderChoice(null, false, false, $"{why}. {remedy}");
        }

        private static bool Fits(FFmpegEncoder encoder, RenderJob job) =>
            !encoder.IsHardware || encoder.Format != RenderFormat.H264 || Math.Max(job.Width, job.Height) <= HardwareH264Limit;

        private static string Why(RenderJob job, string codec, IReadOnlyList<FFmpegEncoder> installed)
        {
            bool tooLarge = installed.Any(encoder => !Fits(encoder, job) && (job.Encoder == EncoderPreference.Auto || encoder.Vendor == job.Encoder));
            if (tooLarge) return $"Hardware {codec} cannot encode more than {HardwareH264Limit} pixels on a side";
            return job.Encoder switch
            {
                EncoderPreference.Nvidia => $"NVIDIA {codec} encoding is not available",
                EncoderPreference.Amd => $"AMD {codec} encoding is not available",
                EncoderPreference.Intel => $"Intel {codec} encoding is not available",
                EncoderPreference.Software => $"Software {codec} encoding is not available",
                _ => $"No hardware {codec} encoder is available"
            };
        }
    }
}
