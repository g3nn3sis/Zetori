// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.ObjectModel;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Replay.Export
{
    internal sealed class RenderJob
    {
        internal const float MinimumSupersampling = 1f;
        internal const float MaximumSupersampling = 2f;
        internal const int MinimumMotionBlurSamples = 1;
        internal const int MaximumMotionBlurSamples = 8;

        internal RenderJob(RenderJobBuilder builder)
        {
            ReplayName = builder.ReplayName;
            Camera = builder.Camera;
            Width = builder.Width;
            Height = builder.Height;
            Fps = builder.Fps;
            Format = builder.Format;
            Rate = builder.Rate;
            Encoder = builder.Encoder;
            Audio = builder.Audio;
            Ranges = new ReadOnlyCollection<RenderRange>(builder.Ranges.ToArray());
            OutputDirectory = builder.OutputDirectory;
            FileName = builder.FileName;
            OverwriteConfirmed = builder.OverwriteConfirmed;
            Options = builder.Options;
            ZfxQualityOverride = builder.ZfxQualityOverride;
            Supersampling = float.IsNaN(builder.Supersampling)
                ? MinimumSupersampling
                : Math.Max(MinimumSupersampling, Math.Min(MaximumSupersampling, builder.Supersampling));
            MotionBlurSamples = Math.Max(MinimumMotionBlurSamples, Math.Min(MaximumMotionBlurSamples, builder.MotionBlurSamples));
            Capture = builder.Capture;
        }

        internal string ReplayName { get; }
        internal CameraSource Camera { get; }
        internal int Width { get; }
        internal int Height { get; }
        internal int Fps { get; }
        internal RenderFormat Format { get; }
        internal RateControl Rate { get; }
        internal EncoderPreference Encoder { get; }
        internal AudioOptions Audio { get; }
        internal IReadOnlyList<RenderRange> Ranges { get; }
        internal string OutputDirectory { get; }
        internal string FileName { get; }
        internal bool OverwriteConfirmed { get; }
        internal RenderOptions Options { get; }
        internal ZfxQuality? ZfxQualityOverride { get; }
        internal float Supersampling { get; }
        internal int MotionBlurSamples { get; }
        internal RenderCapture Capture { get; }

        internal bool IsImageSequence => Format == RenderFormat.PngSequence || Format == RenderFormat.TransparentPngSequence;
        internal int RenderWidth => Supersampled(Width);
        internal int RenderHeight => Supersampled(Height);

        internal bool Includes(RenderOptions option) => (Options & option) == option;

        internal RenderJobBuilder ToBuilder()
        {
            var builder = new RenderJobBuilder(ReplayName, Camera)
            {
                Width = Width,
                Height = Height,
                Fps = Fps,
                Format = Format,
                Rate = Rate,
                Encoder = Encoder,
                Audio = Audio,
                OutputDirectory = OutputDirectory,
                FileName = FileName,
                OverwriteConfirmed = OverwriteConfirmed,
                Options = Options,
                ZfxQualityOverride = ZfxQualityOverride,
                Supersampling = Supersampling,
                MotionBlurSamples = MotionBlurSamples,
                Capture = Capture
            };
            builder.Ranges.AddRange(Ranges);
            return builder;
        }

        private int Supersampled(int size) => (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, Math.Round((double)size * Supersampling)));
    }
}
