// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Export.Spatial;
using Zetori.Replay.Voice;

namespace Zetori.Replay.Export
{
    internal sealed class VoiceClip : IMixClip
    {
        private readonly VoiceSegment segment;
        private float[]? samples;

        internal VoiceClip(VoiceSegment segment, float gain, AudioEmitter? emitter = null)
        {
            this.segment = segment;
            Gain = gain;
            Emitter = emitter;
        }

        public double Start => segment.Start;
        public int SampleRate => segment.SampleRate;
        public int Channels => 1;
        public int Length => segment.Length;
        public float Gain { get; }
        public AudioEmitter? Emitter { get; }

        internal static IEnumerable<IMixClip> From(VoiceTrack track, float gain, AudioEmitter? emitter = null) =>
            track.Segments.Select(segment => new VoiceClip(segment, gain, emitter));

        public float[] Load() => samples ??= segment.ToFloats();

        public void Release() => samples = null;
    }
}
