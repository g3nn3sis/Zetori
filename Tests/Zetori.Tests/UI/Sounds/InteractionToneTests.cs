// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.UI.Sounds;

namespace Zetori.Tests.UI.Sounds
{
    public sealed class InteractionToneTests
    {
        [Fact]
        public void EachCueIsShortAndNormalizedWithSilentEndpoints()
        {
            Assert.Equal(44100, InteractionTone.SampleRate);
            foreach (InteractionCue cue in Enum.GetValues(typeof(InteractionCue)))
            {
                float[] samples = InteractionTone.Create(cue);
                Assert.InRange(samples.Length, 2, InteractionTone.SampleRate / 5);
                Assert.Equal(0f, samples[0]);
                Assert.Equal(0f, samples[samples.Length - 1]);
                Assert.All(samples, value => Assert.True(value >= -1f && value <= 1f));
                Assert.InRange(samples.Max(value => Math.Abs(value)), 0.649f, 0.651f);
            }
        }

        [Fact]
        public void EveryCueHasADistinctWaveform()
        {
            var clips = new List<float[]>();
            foreach (InteractionCue cue in Enum.GetValues(typeof(InteractionCue)))
            {
                float[] samples = InteractionTone.Create(cue);
                Assert.DoesNotContain(clips, other => other.Take(512).SequenceEqual(samples.Take(512)));
                clips.Add(samples);
            }
        }
    }
}
