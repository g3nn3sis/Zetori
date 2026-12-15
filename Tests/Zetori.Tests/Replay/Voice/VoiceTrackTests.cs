// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Voice;

namespace Zetori.Tests.Replay.Voice
{
    public sealed class VoiceTrackTests
    {
        private static readonly float[] Signal = { 0.5f, -0.5f, 1f, -1f };

        [Fact]
        public void ChangingSampleRatesPreservesDurationAndPlaybackBoundaries()
        {
            var track = new VoiceTrack();
            track.Append(0.5f, Signal, 4, 8);
            track.Append(0.75f, Signal, 4, 16);
            track.Close();
            Assert.Equal(2, track.Segments.Count);
            Assert.Equal(8, track.At(0.49f)!.SampleRate);
            Assert.Equal(16, track.At(0.5f)!.SampleRate);
            Assert.Null(track.At(0.75f));
        }

        [Fact]
        public void RateChangeWithOverlappingTimestampsKeepsSegmentsInOrder()
        {
            var track = new VoiceTrack();
            track.Append(0.5f, Signal, 4, 8);
            track.Append(0.6f, Signal, 4, 16);
            Assert.Equal(track.Segments[0].End, track.Segments[1].Start);
        }

        [Fact]
        public void ClosingTrimsSilenceBeforeSerializingAndPreservesTheGap()
        {
            var track = new VoiceTrack();
            track.Append(0.5f, Signal, 4, 8);
            track.Append(1f, new float[4], 4, 8);
            track.Append(2f, Signal, 4, 8);
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            track.Write(writer);
            stream.Position = 0;
            using var reader = new BinaryReader(stream);
            var loaded = new VoiceTrack();
            loaded.Read(reader);
            Assert.Equal(2, loaded.Segments.Count);
            Assert.Null(loaded.At(0.5f));
            Assert.Equal(4, loaded.At(1.5f)!.Length);
            Assert.Equal(track.Segments[0].ToFloats(), loaded.Segments[0].ToFloats());
        }

        [Fact]
        public void SliceAtExactEndKeepsFinalSampleAtLargeTimestamps()
        {
            var segment = new VoiceSegment(1800f, 48000);
            segment.Append(Signal, 4);
            segment.Append(Signal, 4);
            Assert.Equal(8, segment.Slice(segment.Start, segment.End)!.Length);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(int.MaxValue)]
        public void RejectsInvalidSegmentCounts(int count)
        {
            using var stream = new MemoryStream(BitConverter.GetBytes(count));
            using var reader = new BinaryReader(stream);
            Assert.Throws<InvalidDataException>(() => new VoiceTrack().Read(reader));
        }

        [Fact]
        public void InvalidRateCannotCreateAnUnplayableSegment()
        {
            var track = new VoiceTrack();
            track.Append(0.5f, Signal, 4, 0);
            Assert.Empty(track.Segments);
        }
    }
}
