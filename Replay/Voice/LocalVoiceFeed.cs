// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Runtime.CompilerServices;
using Photon.Voice;
using UnityEngine;

namespace Zetori.Replay.Voice
{
    internal sealed class LocalVoiceFeed : IProcessor<float>, IProcessor<short>
    {
        private const float ShortRange = short.MaxValue;

        private static readonly ConditionalWeakTable<LocalVoice, LocalVoiceFeed> feeds = new ConditionalWeakTable<LocalVoice, LocalVoiceFeed>();

        private readonly object gate = new object();
        private readonly List<LocalVoiceTap> taps = new List<LocalVoiceTap>();
        private readonly LocalVoice voice;
        private readonly int channels;
        private float[] mono = Array.Empty<float>();

        private LocalVoiceFeed(LocalVoice voice)
        {
            this.voice = voice;
            channels = Mathf.Max(1, voice.Info.Channels);
        }

        internal static LocalVoiceFeed? For(LocalVoice voice)
        {
            if (feeds.TryGetValue(voice, out LocalVoiceFeed? existing)) return existing;
            var feed = new LocalVoiceFeed(voice);
            switch (voice)
            {
                case LocalVoiceFramed<float> floats:
                    floats.AddPostProcessor(feed);
                    break;
                case LocalVoiceFramed<short> shorts:
                    shorts.AddPostProcessor(feed);
                    break;
                default:
                    return null;
            }
            feeds.Add(voice, feed);
            return feed;
        }

        internal void Subscribe(LocalVoiceTap tap)
        {
            lock (gate)
                if (!taps.Contains(tap)) taps.Add(tap);
        }

        internal void Unsubscribe(LocalVoiceTap tap)
        {
            lock (gate) taps.Remove(tap);
        }

        public float[] Process(float[] buf)
        {
            Feed(buf.Length, i => buf[i]);
            return buf;
        }

        public short[] Process(short[] buf)
        {
            Feed(buf.Length, i => buf[i] / ShortRange);
            return buf;
        }

        public void Dispose()
        {
            lock (gate) taps.Clear();
        }

        private void Feed(int length, Func<int, float> sample)
        {
            if (!voice.TransmitEnabled || !voice.IsCurrentlyTransmitting) return;
            lock (gate)
            {
                if (taps.Count == 0) return;
                int frames = length / channels;
                if (mono.Length < frames) mono = new float[frames];
                for (int frame = 0; frame < frames; frame++)
                {
                    float sum = 0f;
                    for (int c = 0; c < channels; c++) sum += sample(frame * channels + c);
                    mono[frame] = sum / channels;
                }
                foreach (LocalVoiceTap tap in taps) tap.Capture(mono, frames);
            }
        }
    }
}
