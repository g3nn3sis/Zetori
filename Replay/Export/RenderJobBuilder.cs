// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Replay.Export
{
    internal sealed class RenderJobBuilder
    {
        internal RenderJobBuilder(string replayName, CameraSource camera)
        {
            ReplayName = replayName;
            Camera = camera;
        }

        internal string ReplayName { get; set; }
        internal CameraSource Camera { get; set; }
        internal int Width { get; set; } = 1920;
        internal int Height { get; set; } = 1080;
        internal int Fps { get; set; } = 60;
        internal RenderFormat Format { get; set; } = RenderFormat.H264;
        internal RateControl Rate { get; set; } = RateControl.Quality(RenderQuality.High);
        internal EncoderPreference Encoder { get; set; } = EncoderPreference.Auto;
        internal AudioOptions Audio { get; set; } = AudioOptions.Default;
        internal List<RenderRange> Ranges { get; } = new List<RenderRange>();
        internal string OutputDirectory { get; set; } = string.Empty;
        internal string FileName { get; set; } = string.Empty;
        internal bool OverwriteConfirmed { get; set; }
        internal RenderOptions Options { get; set; }
        internal ZfxQuality? ZfxQualityOverride { get; set; }
        internal float Supersampling { get; set; } = RenderJob.MinimumSupersampling;
        internal int MotionBlurSamples { get; set; } = RenderJob.MinimumMotionBlurSamples;
        internal RenderCapture Capture { get; set; } = RenderCapture.Empty;

        internal RenderJob Build() => new RenderJob(this);
    }
}
