// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.Highlights;
using Zetori.Replay.Studio;

namespace Zetori.Tests.Replay
{
    public sealed class ReplayEditTests
    {
        private static ReplayHighlight Moment(float time, int actor) => new(time, HighlightKind.CloseEscape, actor, 0);

        [Fact]
        public void ReelMergesOverlapsClampsEdgesAndStopsAtLastShot()
        {
            var edit = new ReplayEdit(20f, new[] { Moment(1f, -1), Moment(4f, 7), Moment(19f, 2) });
            Assert.Equal(2, edit.ShotCount);
            Assert.True(edit.BeginReel(out float time, out int actor));
            Assert.Equal(0f, time);
            Assert.Equal(7, actor);
            time = 4f;
            Assert.True(edit.Advance(ref time, out actor));
            Assert.Equal(4f, time);
            time = 6f;
            Assert.True(edit.Advance(ref time, out actor));
            Assert.Equal(16f, time);
            Assert.Equal(2, actor);
            time = 21f;
            Assert.False(edit.Advance(ref time, out actor));
            Assert.Equal(20f, time);
            Assert.False(edit.InReel);
        }

        [Fact]
        public void SelectingShotLoopsOnlyThatRangeAndPreservesOvershoot()
        {
            var edit = new ReplayEdit(30f, new[] { Moment(10f, 1) });
            edit.BeginReel(out _, out _);
            edit.SelectShot();
            Assert.False(edit.InReel);
            Assert.True(edit.Looping);
            Assert.Equal(7f, edit.Start);
            Assert.Equal(12f, edit.End);
            float time = 17.25f;
            Assert.True(edit.Advance(ref time, out _));
            Assert.Equal(7.25f, time);
            edit.Stop();
            time = 13f;
            Assert.True(edit.Advance(ref time, out _));
            Assert.Equal(13f, time);
        }

        [Fact]
        public void CrossingASelectionBoundaryResetsTheOppositeEnd()
        {
            var edit = new ReplayEdit(30f, Array.Empty<ReplayHighlight>());
            edit.MarkEnd(5f);
            edit.BeginLoop();
            edit.MarkStart(7f);
            Assert.Equal(30f, edit.End);
            Assert.False(edit.Looping);
            edit.MarkEnd(3f);
            Assert.Equal(0f, edit.Start);
            Assert.Equal(3f, edit.End);
            edit.Reset();
            Assert.Equal(30f, edit.End);
        }

        [Fact]
        public void UnusableMomentsAndTinyClipsCannotStartPlayback()
        {
            var edit = new ReplayEdit(0.01f, new[] { Moment(float.NaN, 1), Moment(-1f, 1), Moment(10f, 1) });
            Assert.False(edit.BeginReel(out _, out _));
            edit.BeginLoop();
            Assert.False(edit.Looping);
            Assert.False(edit.CanSave);
        }
    }
}
