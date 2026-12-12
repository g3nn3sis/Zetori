// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Voice;
using Photon.Voice.Unity;
using UnityEngine;

namespace Zetori.Replay.Voice
{
    internal sealed class LocalVoiceTap
    {
        private const float BufferSeconds = 2f;

        private readonly object gate = new object();
        private readonly LocalVoice voice;
        private readonly LocalVoiceFeed feed;
        private readonly float[] pending;
        private int count;
        private bool detached;

        internal int SampleRate { get; }

        private LocalVoiceTap(LocalVoice voice, LocalVoiceFeed feed)
        {
            this.voice = voice;
            this.feed = feed;
            SampleRate = Mathf.Max(1, voice.Info.SamplingRate);
            pending = new float[Mathf.CeilToInt(SampleRate * BufferSeconds)];
        }

        internal bool IsAttachedTo(LocalVoice? candidate) => !detached && ReferenceEquals(voice, candidate);

        internal static LocalVoice? CurrentVoice()
        {
            Recorder? recorder = GorillaTagger.Instance != null ? GorillaTagger.Instance.myRecorder : null;
            return recorder != null ? recorder.Voice : null;
        }

        internal static LocalVoiceTap? AttachTo(LocalVoice? voice)
        {
            if (voice == null || !(LocalVoiceFeed.For(voice) is LocalVoiceFeed feed)) return null;
            var tap = new LocalVoiceTap(voice, feed);
            feed.Subscribe(tap);
            return tap;
        }

        internal void Detach()
        {
            detached = true;
            feed.Unsubscribe(this);
        }

        internal void Capture(float[] samples, int length)
        {
            lock (gate)
            {
                int copied = Math.Min(length, pending.Length - count);
                Array.Copy(samples, 0, pending, count, copied);
                count += copied;
            }
        }

        internal int Drain(ref float[] into)
        {
            lock (gate)
            {
                if (into.Length < count) into = new float[pending.Length];
                Array.Copy(pending, into, count);
                int drained = count;
                count = 0;
                return drained;
            }
        }
    }
}
