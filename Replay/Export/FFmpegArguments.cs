// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;

namespace Zetori.Replay.Export
{
    internal static class FFmpegArguments
    {
        internal const string Version = "-hide_banner -version";
        internal const string Encoders = "-hide_banner -encoders";

        private const string PlanarFormat = "yuv420p";
        private const string QuickSyncFormat = "nv12";
        private const int H265QualityOffset = 2;

        private static readonly int[] QualityValues = { 28, 23, 19, 15 };

        internal static string TestEncode(FFmpegEncoder encoder) => CommandLineQuoting.Join(new[]
        {
            "-hide_banner", "-loglevel", "error", "-f", "lavfi", "-i", "color=c=black:s=256x256:r=30", "-frames:v", "3",
            "-c:v", encoder.Name, "-pix_fmt", PixelFormat(encoder), "-f", "null", "-"
        });

        internal static string Encode(RenderJob job, FFmpegEncoder encoder, string outputPath)
        {
            if (job.IsImageSequence || encoder.Format != job.Format)
                throw new ArgumentException($"{encoder.Name} cannot write {job.Format}.", nameof(encoder));
            var arguments = new List<string>
            {
                "-hide_banner", "-nostats", "-loglevel", "error", "-progress", "pipe:1", job.OverwriteConfirmed ? "-y" : "-n",
                "-f", "rawvideo", "-pix_fmt", "rgba", "-video_size", $"{Number(job.Width)}x{Number(job.Height)}",
                "-framerate", Number(job.Fps), "-i", "pipe:0"
            };
            arguments.AddRange(new[] { "-map", "0:v:0" });
            string pixels = PixelFormat(encoder);
            arguments.AddRange(new[]
            {
                "-vf", $"vflip,scale=out_color_matrix=bt709:out_range=tv,format={pixels}", "-c:v", encoder.Name
            });
            AddRate(arguments, job.Rate, encoder);
            AddTag(arguments, encoder.Format);
            arguments.AddRange(new[]
            {
                "-pix_fmt", pixels, "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv"
            });
            return Finish(arguments, outputPath);
        }

        internal static string Mux(RenderJob job, string videoPath, string audioPath, string outputPath)
        {
            var arguments = new List<string>
            {
                "-hide_banner", "-nostats", "-loglevel", "error", "-y", "-f", "mp4", "-i", videoPath, "-f", "wav", "-i", audioPath,
                "-map", "0:v:0", "-map", "1:a:0", "-c:v", "copy"
            };
            AddTag(arguments, job.Format);
            arguments.AddRange(new[] { "-c:a", "aac", "-b:a", Kilobits(job.Audio.AacKbps) });
            return Finish(arguments, outputPath);
        }

        private static void AddTag(List<string> arguments, RenderFormat format)
        {
            if (format == RenderFormat.H265) arguments.AddRange(new[] { "-tag:v", "hvc1" });
        }

        private static string Finish(List<string> arguments, string outputPath)
        {
            arguments.AddRange(new[] { "-movflags", "+faststart", "-f", "mp4", outputPath });
            return CommandLineQuoting.Join(arguments);
        }

        private static string PixelFormat(FFmpegEncoder encoder) =>
            encoder.Vendor == EncoderPreference.Intel ? QuickSyncFormat : PlanarFormat;

        private static void AddRate(List<string> arguments, RateControl rate, FFmpegEncoder encoder)
        {
            string quality = Number(QualityValues[(int)rate.Level] + (encoder.Format == RenderFormat.H265 ? H265QualityOffset : 0));
            switch (encoder.Vendor)
            {
                case EncoderPreference.Nvidia:
                    arguments.AddRange(new[] { "-preset", "p5", "-rc", "vbr" });
                    if (!rate.UsesBitrate) arguments.AddRange(new[] { "-cq", quality, "-b:v", "0" });
                    break;
                case EncoderPreference.Amd:
                    arguments.AddRange(new[] { "-quality", "quality", "-rc", rate.UsesBitrate ? "vbr_peak" : "cqp" });
                    if (!rate.UsesBitrate) arguments.AddRange(new[] { "-qp_i", quality, "-qp_p", quality });
                    break;
                case EncoderPreference.Intel:
                    arguments.AddRange(new[] { "-preset", "medium" });
                    if (!rate.UsesBitrate) arguments.AddRange(new[] { "-global_quality", quality });
                    break;
                default:
                    arguments.AddRange(new[] { "-preset", "medium" });
                    if (!rate.UsesBitrate) arguments.AddRange(new[] { "-crf", quality });
                    break;
            }
            if (!rate.UsesBitrate) return;
            arguments.AddRange(new[]
            {
                "-b:v", Kilobits(rate.Kbps), "-maxrate", Kilobits(rate.Kbps * 3 / 2), "-bufsize", Kilobits(rate.Kbps * 2)
            });
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static string Kilobits(int value) => Number(value) + "k";
    }
}
