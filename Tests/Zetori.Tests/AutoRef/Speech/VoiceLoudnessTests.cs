// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Speech;

namespace Zetori.Tests.AutoRef.Speech
{
    public sealed class VoiceLoudnessTests
    {
        [Fact]
        public void BoostRaisesThePeakToFullScaleAndQuietPartsFurther()
        {
            var samples = new[] { 0.5f, -0.05f, 0f };
            VoiceLoudness.Boost(samples);

            Assert.Equal(1f, samples[0], 3);
            Assert.True(samples[1] < -0.2f);
            Assert.Equal(0f, samples[2]);
        }

        [Fact]
        public void BoostLeavesSilenceSilent()
        {
            var samples = new[] { 0f, 0f };
            VoiceLoudness.Boost(samples);

            Assert.Equal(new[] { 0f, 0f }, samples);
        }
    }
}
