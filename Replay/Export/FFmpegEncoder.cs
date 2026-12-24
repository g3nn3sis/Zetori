// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Replay.Export
{
    internal sealed class FFmpegEncoder
    {
        internal static readonly FFmpegEncoder H264Nvenc = new FFmpegEncoder("h264_nvenc", RenderFormat.H264, EncoderPreference.Nvidia, "NVIDIA NVENC H.264");
        internal static readonly FFmpegEncoder H265Nvenc = new FFmpegEncoder("hevc_nvenc", RenderFormat.H265, EncoderPreference.Nvidia, "NVIDIA NVENC H.265");
        internal static readonly FFmpegEncoder H264Amf = new FFmpegEncoder("h264_amf", RenderFormat.H264, EncoderPreference.Amd, "AMD AMF H.264");
        internal static readonly FFmpegEncoder H265Amf = new FFmpegEncoder("hevc_amf", RenderFormat.H265, EncoderPreference.Amd, "AMD AMF H.265");
        internal static readonly FFmpegEncoder H264Qsv = new FFmpegEncoder("h264_qsv", RenderFormat.H264, EncoderPreference.Intel, "Intel Quick Sync H.264");
        internal static readonly FFmpegEncoder H265Qsv = new FFmpegEncoder("hevc_qsv", RenderFormat.H265, EncoderPreference.Intel, "Intel Quick Sync H.265");
        internal static readonly FFmpegEncoder X264 = new FFmpegEncoder("libx264", RenderFormat.H264, EncoderPreference.Software, "x264 (software)");
        internal static readonly FFmpegEncoder X265 = new FFmpegEncoder("libx265", RenderFormat.H265, EncoderPreference.Software, "x265 (software)");

        private FFmpegEncoder(string name, RenderFormat format, EncoderPreference vendor, string displayName)
        {
            Name = name;
            Format = format;
            Vendor = vendor;
            DisplayName = displayName;
        }

        internal static IReadOnlyList<FFmpegEncoder> All { get; } = new[] { H264Nvenc, H265Nvenc, H264Amf, H265Amf, H264Qsv, H265Qsv, X264, X265 };

        internal string Name { get; }
        internal RenderFormat Format { get; }
        internal EncoderPreference Vendor { get; }
        internal string DisplayName { get; }
        internal bool IsHardware => Vendor != EncoderPreference.Software;

        internal static FFmpegEncoder? Find(string name) => All.FirstOrDefault(encoder => encoder.Name == name);

        public override string ToString() => Name;
    }
}
