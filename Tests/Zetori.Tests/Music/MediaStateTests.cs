// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Music;

namespace Zetori.Tests.Music
{
    public sealed class MediaStateTests
    {
        [Theory]
        [InlineData(-5, 60, 0)]
        [InlineData(45, 60, 0.75f)]
        [InlineData(90, 60, 1)]
        [InlineData(45, 0, 0)]
        [InlineData(double.NaN, 35, 0)]
        [InlineData(10, double.PositiveInfinity, 0)]
        public void ProgressHandlesStreamsAndStaleReports(double position, double duration, float expected)
        {
            var track = new MediaState { Duration = duration, Position = position };
            Assert.Equal(expected, track.Progress);
        }

        [Fact]
        public void TransportRespectsReportedCapabilities()
        {
            var track = new MediaState { Toggle = true };
            Assert.Null(track.PlayCommand);
            track.Active = true;
            Assert.Equal("Toggle", track.PlayCommand);
            track.Play = true;
            Assert.Equal("Play", track.PlayCommand);
            track.Playing = true;
            track.Toggle = false;
            Assert.Null(track.PlayCommand);
            track.Pause = true;
            Assert.Equal("Pause", track.PlayCommand);
        }

        [Theory]
        [InlineData("Music.exe", true)]
        [InlineData("MusicPlayer.exe", false)]
        [InlineData(@"C:\Apps\Music.EXE", true)]
        [InlineData("Some.App!Music", true)]
        [InlineData("NotMusic", false)]
        public void MixerTargetsExactProcessUntilOverridden(string app, bool matches)
        {
            var state = new MediaState { App = app };
            Assert.Equal(matches, state.Matches("music"));
            state.Mixer = "chosen";
            Assert.False(state.Matches("music"));
            Assert.True(state.Matches("chosen"));
        }

        [Fact]
        public void CaptionsStayOnOneLineAndDoNotSplitSurrogates()
        {
            Assert.Equal("‹b› X", MediaState.Caption("<b>\nX", 8));
            Assert.Equal("X…", MediaState.Caption("X🙂Z", 2));
        }
    }
}
