// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Linq;
using Xunit;
using Zetori.AutoRef.Speech;

namespace Zetori.Tests.AutoRef.Speech
{
    public sealed class VoicePaddingTests
    {
        [Fact]
        public void SurroundsTheSpeechWithSilence()
        {
            var padded = VoicePadding.Pad(new[] { 1f, -1f }, 10, 2);

            Assert.Equal(20, padded.Length);
            Assert.Equal(1f, padded[10]);
            Assert.Equal(-1f, padded[11]);
            Assert.Equal(2, padded.Count(sample => sample != 0f));
        }
    }
}
