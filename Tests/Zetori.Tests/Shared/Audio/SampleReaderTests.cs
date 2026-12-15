// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Shared.Audio;

namespace Zetori.Tests.Shared.Audio
{
    public sealed class SampleReaderTests
    {
        [Fact]
        public void ReadsSequentiallyAndClearsTheRemainder()
        {
            var reader = new SampleReader(new[] { 0.25f, -0.5f, 0.75f });
            var output = new float[2];
            reader.Read(output);
            Assert.Equal(new[] { 0.25f, -0.5f }, output);
            reader.Read(output);
            Assert.Equal(new[] { 0.75f, 0f }, output);
            reader.Read(output);
            Assert.Equal(new[] { 0f, 0f }, output);
        }

        [Fact]
        public void SeekingClampsToTheClipAndSupportsLooping()
        {
            var reader = new SampleReader(new[] { 0.5f, 1f });
            var output = new float[1];
            reader.Seek(1);
            reader.Read(output);
            Assert.Equal(1f, output[0]);
            reader.Seek(int.MaxValue);
            reader.Read(output);
            Assert.Equal(0f, output[0]);
            reader.Seek(-1);
            reader.Read(output);
            Assert.Equal(0.5f, output[0]);
        }
    }
}
