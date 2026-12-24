// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Player.Voice;

namespace Zetori.Tests.Player.Voice
{
    public sealed class VoiceGainTests
    {
        [Fact]
        public void SuppressionSilencesEveryChannelAcrossVolumeChanges()
        {
            var voice = new VoiceGain { Suppressed = true };
            float[] samples = { 0.5f, -0.5f, 0.25f, -0.25f };
            voice.OnAudioFilterRead(samples, 2);
            Assert.Equal(new float[4], samples);

            voice.Gain = 1.5f;
            samples = new[] { 0.5f, -0.5f };
            voice.OnAudioFilterRead(samples, 2);
            Assert.Equal(new float[2], samples);

            voice.Suppressed = false;
            samples = new[] { 0.5f, -0.5f };
            voice.OnAudioFilterRead(samples, 2);
            Assert.Equal(new[] { 0.75f, -0.75f }, samples);
        }
    }
}
