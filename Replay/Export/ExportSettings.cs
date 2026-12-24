// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.Replay.Export
{
    internal sealed class ExportSettings
    {
        private const string Section = "Export";
        private const RenderOptions DefaultOptions =
            RenderOptions.Nametags | RenderOptions.Scoreboard | RenderOptions.BroadcastGraphics
            | RenderOptions.Letterbox | RenderOptions.Framing | RenderOptions.Zfx;

        internal ExportSettings(ConfigFile config)
        {
            Width = config.Bind(Section, "Width", 1920, new ConfigDescription("Width of rendered videos in pixels.", new AcceptableValueRange<int>(RenderValidator.MinimumSize, RenderValidator.MaximumLongSide)));
            Height = config.Bind(Section, "Height", 1080, new ConfigDescription("Height of rendered videos in pixels.", new AcceptableValueRange<int>(RenderValidator.MinimumSize, RenderValidator.MaximumLongSide)));
            Fps = config.Bind(Section, "Frame Rate", 60, "Frames per second of rendered videos: 24, 30, 60 or 120.");
            Format = config.Bind(Section, "Format", RenderFormat.H264, "Video codec, or an image sequence.");
            Quality = config.Bind(Section, "Quality", RenderQuality.High, "Picture quality when no bitrate is set.");
            UseBitrate = config.Bind(Section, "Use Bitrate", false, "Encode at a set bitrate instead of a set quality.");
            Kbps = config.Bind(Section, "Bitrate", 20000, new ConfigDescription("Video bitrate in kilobits per second.", new AcceptableValueRange<int>(1000, 200000)));
            Encoder = config.Bind(Section, "Encoder", EncoderPreference.Auto, "Which encoder to use. Auto prefers your graphics card and falls back to software.");
            Voices = config.Bind(Section, "Include Voices", true, "Put the recorded voices in the video.");
            Effects = config.Bind(Section, "Include Sound Effects", true, "Put the recorded hand taps in the video.");
            UseMixer = config.Bind(Section, "Use Mixer", true, "Apply this replay's Audio Mixer levels.");
            Options = config.Bind(Section, "Picture Options", DefaultOptions, "What is drawn into rendered videos.");
            OverrideZfx = config.Bind(Section, "Override ZFX Quality", false, "Render ZFX at a different quality from the game window.");
            ZfxQuality = config.Bind(Section, "ZFX Quality", Zfx.Shaders.Looks.ZfxQuality.Ultra, "ZFX quality used when the override is on.");
            Supersampling = config.Bind(Section, "Supersampling", 1f, new ConfigDescription("Render larger and scale down for smoother edges. 1 is off.", new AcceptableValueRange<float>(RenderJob.MinimumSupersampling, RenderJob.MaximumSupersampling)));
            MotionBlur = config.Bind(Section, "Motion Blur Samples", 1, new ConfigDescription("Pictures blended into each frame for motion blur. 1 is off.", new AcceptableValueRange<int>(RenderJob.MinimumMotionBlurSamples, RenderJob.MaximumMotionBlurSamples)));
        }

        internal ConfigEntry<int> Width { get; }
        internal ConfigEntry<int> Height { get; }
        internal ConfigEntry<int> Fps { get; }
        internal ConfigEntry<RenderFormat> Format { get; }
        internal ConfigEntry<RenderQuality> Quality { get; }
        internal ConfigEntry<bool> UseBitrate { get; }
        internal ConfigEntry<int> Kbps { get; }
        internal ConfigEntry<EncoderPreference> Encoder { get; }
        internal ConfigEntry<bool> Voices { get; }
        internal ConfigEntry<bool> Effects { get; }
        internal ConfigEntry<bool> UseMixer { get; }
        internal ConfigEntry<RenderOptions> Options { get; }
        internal ConfigEntry<bool> OverrideZfx { get; }
        internal ConfigEntry<Zfx.Shaders.Looks.ZfxQuality> ZfxQuality { get; }
        internal ConfigEntry<float> Supersampling { get; }
        internal ConfigEntry<int> MotionBlur { get; }
    }
}
