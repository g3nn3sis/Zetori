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
        public void WindowsJoinBackIntoTheSameTrack()
        {
            const int rate = 1000;
            const float start = 1800f;
            var track = new VoiceTrack();
            var chunk = new float[500];
            for (int i = 0; i < chunk.Length; i++) chunk[i] = 0.5f;
            for (int i = 1; i <= 8; i++) track.Append(start + i * 0.5f, chunk, chunk.Length, rate);
            track.Append(start + 10f, chunk, chunk.Length, rate);

            var joined = new VoiceTrack();
            joined.Continue(track.Window(0f, start + 1.3f));
            joined.Continue(track.Window(start + 1.3f, start + 3.1f));
            joined.Continue(track.Window(start + 3.1f, float.PositiveInfinity));

            Assert.Equal(2, joined.Segments.Count);
            for (int i = 0; i < 2; i++)
            {
                Assert.Equal(track.Segments[i].Start, joined.Segments[i].Start);
                Assert.InRange(joined.Segments[i].Length, track.Segments[i].Length - 2, track.Segments[i].Length);
            }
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
