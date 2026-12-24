// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Replay.Voice;

namespace Zetori.Replay.Mixer
{
    internal sealed class MixerStrip
    {
        internal const int EffectsActor = -1;
        private const float MeterFallPerSecond = 1.5f;

        private readonly List<MixerGain> gains = new List<MixerGain>();
        private readonly VoiceTrack? track;
        private float? recordedPeak;

        internal MixerStrip(int actor, string name, VoiceTrack? track)
        {
            Actor = actor;
            Name = name;
            this.track = track;
        }

        internal int Actor { get; }

        internal string Name { get; }

        internal float RecordedPeak => recordedPeak ??= Measure(track);

        internal float Level { get; private set; }

        internal void Add(AudioSource source) => gains.Add(source.gameObject.AddComponent<MixerGain>());

        internal void Apply(float gain, float deltaTime)
        {
            float peak = 0f;
            foreach (MixerGain filter in gains)
            {
                filter.Target = gain;
                peak = Math.Max(peak, filter.TakePeak());
            }
            Level = Math.Max(peak, Level - MeterFallPerSecond * deltaTime);
        }

        private static float Measure(VoiceTrack? track)
        {
            float highest = 0f;
            if (track == null) return highest;
            foreach (VoiceSegment segment in track.Segments) highest = Math.Max(highest, segment.Peak());
            return highest;
        }
    }
}
