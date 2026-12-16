// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.SoundPacks;

namespace Zetori.Tests.SoundPacks
{
    public sealed class ArcadeSoundsTests
    {
        [Fact]
        public void EffectsAreDistinctShortClipsWithSilentEdgesAndHeadroom()
        {
            var clips = new List<float[]>();
            foreach (PackCue cue in Enum.GetValues(typeof(PackCue)))
            {
                float[] samples = ArcadeSounds.Create(cue);
                if (cue is PackCue.Lava or PackCue.Rain)
                {
                    Assert.Empty(samples);
                    continue;
                }
                Assert.InRange(samples.Length, 2, ArcadeSounds.SampleRate);
                Assert.Equal(0f, samples[0]);
                Assert.Equal(0f, samples[samples.Length - 1]);
                Assert.InRange(samples.Max(sample => Math.Abs(sample)), 0.1f, 0.65f);
                Assert.DoesNotContain(clips, other => samples.SequenceEqual(other));
                clips.Add(samples);
            }
        }
    }
}
