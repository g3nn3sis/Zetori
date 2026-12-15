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
        private readonly LocalVoice voice;
        private readonly LocalVoiceFeed feed;
        private readonly VoiceBuffer buffer;
        private bool detached;

        internal int SampleRate { get; }

        private LocalVoiceTap(LocalVoice voice, LocalVoiceFeed feed)
        {
            this.voice = voice;
            this.feed = feed;
            SampleRate = Mathf.Max(1, voice.Info.SamplingRate);
            buffer = new VoiceBuffer(SampleRate);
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

        internal void Capture(float[] samples, int length) => buffer.Capture(samples, length);

        internal int Drain(ref float[] into) => buffer.Drain(ref into);
    }
}
