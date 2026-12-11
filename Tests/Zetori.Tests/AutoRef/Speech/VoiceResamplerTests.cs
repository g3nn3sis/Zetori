// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.AutoRef.Speech;

namespace Zetori.Tests.AutoRef.Speech
{
    public sealed class VoiceResamplerTests
    {
        [Fact]
        public void StretchesTheFirstChannelToTheOutputRateAtTheGivenVolume()
        {
            var output = VoiceResampler.ToMono(new[] { 0f, 9f, 1f, 9f }, VoiceResampler.OutputRate / 2, 2, 0.5f);

            Assert.Equal(new[] { 0f, 0.25f, 0.5f, 0.5f }, output);
        }
    }
}
