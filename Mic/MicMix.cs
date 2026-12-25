// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Audio;

namespace Zetori.Mic
{
    internal sealed class MicMix
    {
        private const double ExpiryGraceSeconds = 2d;

        private readonly object gate = new object();
        private readonly Track?[] tracks = new Track?[Enum.GetValues(typeof(MicLane)).Length];
        private volatile bool mutesInput;
        private float inputPeak;

        internal bool MutesInput
        {
            get => mutesInput;
            set => mutesInput = value;
        }

        internal float TakeInputPeak() => Interlocked.Exchange(ref inputPeak, 0f);

        internal void Play(MicLane lane, float[] samples, int sampleRate, float volume, double now)
        {
            Track? track = samples.Length > 0 && sampleRate > 0 ? new Track(samples, sampleRate, volume, now) : null;
            lock (gate) tracks[(int)lane] = track;
        }

        internal void Stop(MicLane lane)
        {
            lock (gate) tracks[(int)lane] = null;
        }

        internal void SetVolume(MicLane lane, float volume)
        {
            lock (gate)
            {
                if (tracks[(int)lane] is Track track) track.Volume = volume;
            }
        }

        internal void SetLooping(MicLane lane, bool looping, double now)
        {
            lock (gate) tracks[(int)lane]?.Loop(looping, now);
        }

        internal bool IsPlaying(MicLane lane, double now)
        {
            lock (gate)
            {
                if (tracks[(int)lane] is not Track track) return false;
                if (track.Looping || now - track.StartedAt <= track.Duration + ExpiryGraceSeconds) return true;
                tracks[(int)lane] = null;
                return false;
            }
        }

        internal float Progress(MicLane lane, double now)
        {
            lock (gate) return tracks[(int)lane]?.Progress(now) ?? 0f;
        }

        internal void Mix(float[] frame, int channels, int frameSampleRate, bool liveInput = true)
        {
            if (liveInput && !mutesInput) Heard(SampleLevels.Peak(frame, 0, frame.Length));
            if (mutesInput && liveInput) Array.Clear(frame, 0, frame.Length);
            if (channels <= 0 || frameSampleRate <= 0) return;
            lock (gate)
            {
                for (int lane = 0; lane < tracks.Length; lane++)
                {
                    if (tracks[lane] is not Track track) continue;
                    for (int offset = 0; offset + channels <= frame.Length && !track.Finished; offset += channels)
                    {
                        float sample = track.Next(frameSampleRate);
                        for (int i = offset; i < offset + channels; i++) frame[i] = Clamp(frame[i] + sample, -1f, 1f);
                    }
                    if (track.Finished) tracks[lane] = null;
                }
            }
        }

        internal void Mix(short[] frame, int channels, int frameSampleRate, bool liveInput = true)
        {
            if (liveInput && !mutesInput) Heard(SampleLevels.Peak(frame, 0, frame.Length));
            if (mutesInput && liveInput) Array.Clear(frame, 0, frame.Length);
            if (channels <= 0 || frameSampleRate <= 0) return;
            lock (gate)
            {
                for (int lane = 0; lane < tracks.Length; lane++)
                {
                    if (tracks[lane] is not Track track) continue;
                    for (int offset = 0; offset + channels <= frame.Length && !track.Finished; offset += channels)
                    {
                        float sample = track.Next(frameSampleRate) * short.MaxValue;
                        for (int i = offset; i < offset + channels; i++) frame[i] = (short)Clamp(frame[i] + sample, short.MinValue, short.MaxValue);
                    }
                    if (track.Finished) tracks[lane] = null;
                }
            }
        }

        private void Heard(float peak)
        {
            if (peak > inputPeak) inputPeak = peak;
        }

        private static float Clamp(float value, float minimum, float maximum) => Math.Max(minimum, Math.Min(maximum, value));

        private sealed class Track
        {
            private readonly float[] samples;
            private readonly int sampleRate;
            private double cursor;

            internal Track(float[] samples, int sampleRate, float volume, double startedAt)
            {
                this.samples = samples;
                this.sampleRate = sampleRate;
                Volume = volume;
                StartedAt = startedAt;
            }

            internal float Volume { get; set; }

            internal double StartedAt { get; private set; }

            internal bool Looping { get; private set; }

            internal double Duration => (double)samples.Length / sampleRate;

            internal bool Finished => cursor >= samples.Length;

            internal void Loop(bool looping, double now)
            {
                if (Looping && !looping) StartedAt = now - (now - StartedAt) % Duration;
                Looping = looping;
            }

            internal float Progress(double now)
            {
                double played = (now - StartedAt) / Duration;
                return (float)(Looping ? played % 1d : Math.Min(1d, played));
            }

            internal float Next(int outputRate)
            {
                int index = (int)cursor;
                float from = samples[index];
                float to = samples[Math.Min(index + 1, samples.Length - 1)];
                float sample = (from + (to - from) * (float)(cursor - index)) * Volume;
                cursor += (double)sampleRate / outputRate;
                if (Looping && Finished) cursor %= samples.Length;
                return sample;
            }
        }
    }
}
