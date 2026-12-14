// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Player.Training;

namespace Zetori.Tests.Player.Training
{
    public sealed class PaceTrackTests
    {
        [Fact]
        public void LongRunRetainsEndpointsAndInterpolatesAfterSaving()
        {
            var track = new PaceTrack();
            int end = PaceTrack.Capacity * 4;
            for (int i = 0; i <= end; i++) track.Add(i, i, -i, 0f, i == end);
            Assert.InRange(track.Count, 2, PaceTrack.Capacity);
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            track.Write(writer);
            stream.Position = 0;
            using var reader = new BinaryReader(stream);
            var loaded = new PaceTrack();
            loaded.Read(reader, end);
            Assert.Equal(0f, loaded.At(-1f).X);
            Assert.Equal(-13.5f, loaded.At(13.5f).Y);
            Assert.Equal((float)end, loaded.At(end + 1).X);
        }

        [Fact]
        public void FinishSurvivesSamplingAndResetDropsOldSamples()
        {
            var track = new PaceTrack();
            track.Add(0f, 0f, 0f, 0f);
            track.Add(0.01f, 1f, 0f, 0f);
            track.Add(0.02f, 2f, 0f, 0f, true);
            Assert.Equal(2, track.Count);
            Assert.Equal(2f, track.At(0.02f).X);
            track.Reset();
            Assert.Equal(0, track.Count);
        }

        [Fact]
        public void RejectsUnboundedInput()
        {
            using var stream = new MemoryStream(BitConverter.GetBytes(PaceTrack.Capacity + 1));
            using var reader = new BinaryReader(stream);
            Assert.Throws<InvalidDataException>(() => new PaceTrack().Read(reader, 2f));
        }
    }
}
