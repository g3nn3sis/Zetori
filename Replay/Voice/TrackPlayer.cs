// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Audio;

namespace Zetori.Replay.Voice
{
    internal sealed class TrackPlayer : IDisposable
    {
        private const float ResyncTolerance = 0.12f;

        private readonly AudioSource source;
        private readonly string clipName;
        private VoiceSegment? playingSegment;
        private readonly SampleClip clip = new SampleClip();

        internal TrackPlayer(AudioSource source, string clipName)
        {
            this.source = source;
            this.clipName = clipName;
        }

        internal Transform Transform => source.transform;

        internal AudioSource Source => source;

        internal void Update(VoiceTrack track, float time, bool audible, float pitch)
        {
            if (source.pitch != pitch) source.pitch = pitch;
            VoiceSegment? segment = audible ? track.At(time) : null;
            if (segment == null)
            {
                if (source.isPlaying) source.Stop();
                return;
            }
            float offset = time - segment.Start;
            if (segment != playingSegment) Load(segment);
            if (!source.isPlaying)
            {
                source.Play();
                source.time = offset;
            }
            else if (Mathf.Abs(source.time - offset) > ResyncTolerance) source.time = offset;
        }

        private void Load(VoiceSegment segment)
        {
            playingSegment = null;
            clip.Load(source, clipName, segment.ToFloats(), segment.SampleRate, stream: false);
            playingSegment = segment;
        }

        public void Dispose()
        {
            clip.Release();
            playingSegment = null;
        }
    }
}
