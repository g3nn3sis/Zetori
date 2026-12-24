// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Export.Spatial;
using Zetori.Replay.Voice;
using Zetori.Shared.Audio;
using Zetori.Shared.Geometry;

namespace Zetori.Replay.Export
{
    internal sealed class AudioMixdown
    {
        internal const int SampleRate = 48000;
        internal const int StereoChannels = 2;
        private const int ChunkFrames = 4800;
        private const int ControlFrames = 240;

        private readonly RenderClock clock;
        private readonly ListenerTrack? listener;
        private readonly IMixClip[] clips;
        private readonly List<(IMixClip Clip, float[] Samples, int Channels)> active = new List<(IMixClip, float[], int)>();
        private int segment;
        private int next;
        private long position;

        internal AudioMixdown(RenderClock clock, IEnumerable<IMixClip> clips, int? channels = null, ListenerTrack? listener = null)
        {
            this.clock = clock;
            this.clips = clips.Where(IsAudible).OrderBy(clip => clip.Start).ToArray();
            this.listener = listener is { IsEmpty: false } ? listener : null;
            Channels = channels ?? ChannelsFor(this.clips, this.listener != null);
            if (Channels < 1 || Channels > StereoChannels)
                throw new ArgumentOutOfRangeException(nameof(channels), channels, "The mix is mono or stereo.");
        }

        internal int Channels { get; }
        internal long TotalFrames => FramesBefore(clock.TotalFrames);

        internal static int ChannelsFor(IEnumerable<IMixClip> clips, bool placed = false) =>
            clips.Any(clip => clip.Channels > 1 || (placed && clip.Emitter != null)) ? StereoChannels : 1;

        internal int Read(float[] output)
        {
            int capacity = output.Length / Channels;
            if (capacity == 0) throw new ArgumentException("The buffer cannot hold a sample frame.", nameof(output));
            while (segment < clock.SegmentCount)
            {
                long total = FramesBefore(clock.FirstFrame(segment) + clock.FrameCount(segment)) - FramesBefore(clock.FirstFrame(segment));
                if (position >= total)
                {
                    NextSegment();
                    continue;
                }
                int frames = (int)Math.Min(capacity, total - position);
                Mix(output, frames, clock.Segment(segment).Start, FramesBefore(clock.FirstFrame(segment)) / (double)SampleRate);
                position += frames;
                return frames;
            }
            return 0;
        }

        internal void WriteWav(Stream stream, CancellationToken cancellation = default)
        {
            using var writer = new WavWriter(stream, SampleRate, Channels);
            var buffer = new float[ChunkFrames * Channels];
            for (int frames = Read(buffer); frames > 0; frames = Read(buffer))
            {
                cancellation.ThrowIfCancellationRequested();
                writer.Write(buffer, frames);
            }
        }

        private static bool IsAudible(IMixClip clip) =>
            clip.Gain > 0f && !float.IsInfinity(clip.Gain) && clip.Length > 0 && clip.SampleRate > 0 && clip.Channels > 0
            && !double.IsNaN(clip.Start) && !double.IsInfinity(clip.Start);

        private static double EndOf(IMixClip clip) => clip.Start + clip.Length / (double)clip.SampleRate;

        private long FramesBefore(int videoFrame) => videoFrame * (long)SampleRate / clock.Fps;

        private void NextSegment()
        {
            foreach ((IMixClip clip, _, _) in active) clip.Release();
            active.Clear();
            segment++;
            next = 0;
            position = 0;
        }

        private void Mix(float[] output, int frames, double rangeStart, double outputStart)
        {
            Array.Clear(output, 0, frames * Channels);
            Activate(rangeStart + position / (double)SampleRate, rangeStart + (position + frames) / (double)SampleRate);
            foreach ((IMixClip clip, float[] samples, int channels) in active) Add(output, frames, rangeStart, outputStart, clip, samples, channels);
            for (int i = 0; i < frames * Channels; i++) output[i] = SampleLevels.SoftClip(output[i]);
        }

        private void Activate(double from, double to)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (EndOf(active[i].Clip) > from) continue;
                active[i].Clip.Release();
                active.RemoveAt(i);
            }
            for (; next < clips.Length && clips[next].Start < to; next++)
                if (EndOf(clips[next]) > from) active.Add(Open(clips[next]));
        }

        private (IMixClip Clip, float[] Samples, int Channels) Open(IMixClip clip)
        {
            float[] samples = clip.Load();
            if (clip.Channels == 1 || (Channels > 1 && PlacementOf(clip) == null)) return (clip, samples, clip.Channels);
            var mono = new float[samples.Length / clip.Channels];
            VoiceMix.Downmix(samples, clip.Channels, mono, 0, mono.Length, 1f);
            return (clip, mono, 1);
        }

        private AudioEmitter? PlacementOf(IMixClip clip) => listener == null || Channels < StereoChannels ? null : clip.Emitter;

        private (float Left, float Right) Heard(AudioEmitter emitter, double rangeStart, double outputStart, long frame)
        {
            double since = frame / (double)SampleRate;
            (Float3 position, Float3 right) = listener!.At(outputStart + since);
            return Spatialiser.Place(position, right, emitter.Path.At(rangeStart + since), emitter.Falloff);
        }

        private void Add(float[] output, int frames, double rangeStart, double outputStart, IMixClip clip, float[] samples, int channels)
        {
            int length = samples.Length / channels;
            double origin = (rangeStart - clip.Start) * clip.SampleRate;
            double step = clip.SampleRate / (double)SampleRate;
            AudioEmitter? emitter = PlacementOf(clip);
            (float Left, float Right) from = (1f, 1f), to = from;
            long control = -1;
            for (int i = 0; i < frames; i++)
            {
                double source = origin + (position + i) * step;
                if (source < 0.0) continue;
                if (source >= length) break;
                int index = (int)source;
                int after = Math.Min(index + 1, length - 1);
                float blend = (float)(source - index);
                (float Left, float Right) ears = (1f, 1f);
                if (emitter != null)
                {
                    long at = position + i;
                    if (at / ControlFrames != control)
                    {
                        control = at / ControlFrames;
                        from = Heard(emitter, rangeStart, outputStart, control * ControlFrames);
                        to = Heard(emitter, rangeStart, outputStart, (control + 1) * ControlFrames);
                    }
                    float share = (at % ControlFrames) / (float)ControlFrames;
                    ears = (from.Left + (to.Left - from.Left) * share, from.Right + (to.Right - from.Right) * share);
                }
                for (int channel = 0; channel < Channels; channel++)
                {
                    int picked = Math.Min(channel, channels - 1);
                    float value = samples[index * channels + picked];
                    value += (samples[after * channels + picked] - value) * blend;
                    output[i * Channels + channel] += value * clip.Gain * (channel == 0 ? ears.Left : ears.Right);
                }
            }
        }
    }
}
