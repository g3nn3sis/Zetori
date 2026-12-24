// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Voice;

namespace Zetori.Replay.Export
{
    internal sealed class VoiceClip : IMixClip
    {
        private readonly VoiceSegment segment;
        private float[]? samples;

        internal VoiceClip(VoiceSegment segment, float gain)
        {
            this.segment = segment;
            Gain = gain;
        }

        public double Start => segment.Start;
        public int SampleRate => segment.SampleRate;
        public int Channels => 1;
        public int Length => segment.Length;
        public float Gain { get; }

        internal static IEnumerable<IMixClip> From(VoiceTrack track, float gain) =>
            track.Segments.Select(segment => new VoiceClip(segment, gain));

        public float[] Load() => samples ??= segment.ToFloats();

        public void Release() => samples = null;
    }
}
