// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.CameraPaths;
using Zetori.Replay.CameraPaths.Editing;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.Replay.CameraPaths.Editing
{
    public sealed class TimelineEditingTests
    {
        private static PathTrack Track(params float[] times)
        {
            var track = new PathTrack("test");
            foreach (float time in times) track.Add(time, new CameraShot(new Float3(time, 0f, 0f), FloatQuaternion.Identity, 60f));
            return track;
        }

        private static float[] Times(PathTrack track) => track.Keyframes.Select(keyframe => keyframe.Time).ToArray();

        private static int[] Ids(PathTrack track, params int[] indices) => indices.Select(index => track.Keyframes[index].Id).ToArray();

        [Fact]
        public void MovingASelectionKeepsItsSpacingAndStopsAtZero()
        {
            PathTrack track = Track(1f, 2f, 5f);
            Assert.Equal(-1f, KeyframeEdits.Move(track, Ids(track, 0, 1), -4f));
            Assert.Equal(new[] { 0f, 1f, 5f }, Times(track));
        }

        [Fact]
        public void RetimingScalesAroundThePivot()
        {
            PathTrack track = Track(2f, 4f, 6f);
            KeyframeEdits.Retime(track, Ids(track, 0, 1, 2), 2f, 0.5f);
            Assert.Equal(new[] { 2f, 3f, 4f }, Times(track));
        }

        [Fact]
        public void PastingKeepsSpacingAndReplacesWhatItLandsOn()
        {
            PathTrack track = Track(0f, 1f, 10f, 20f);
            IReadOnlyList<PathKeyframe> copied = KeyframeEdits.Copy(track, Ids(track, 0, 1));
            IReadOnlyList<int> pasted = KeyframeEdits.Paste(track, copied, 10f);
            Assert.Equal(new[] { 0f, 1f, 10f, 11f, 20f }, Times(track));
            Assert.Equal(2, pasted.Count);
            Assert.Equal(0f, track.Find(pasted[0])!.Shot.Position.X);
            Assert.Equal(track.Keyframes.Count, track.Keyframes.Select(keyframe => keyframe.Id).Distinct().Count());
        }

        [Fact]
        public void DuplicatingPlacesTheCopiesAfterTheSelection()
        {
            PathTrack track = Track(0f, 2f);
            KeyframeEdits.Duplicate(track, Ids(track, 0, 1));
            Assert.Equal(new[] { 0f, 2f, 4f, 6f }, Times(track));
        }

        [Fact]
        public void DeletingAndStepping()
        {
            PathTrack track = Track(1f, 2f, 3f);
            KeyframeEdits.Delete(track, Ids(track, 1));
            Assert.Equal(new[] { 1f, 3f }, Times(track));
            Assert.Equal(3f, KeyframeEdits.Next(track, 1f));
            Assert.Equal(1f, KeyframeEdits.Previous(track, 3f));
            Assert.Null(KeyframeEdits.Next(track, 3f));
        }

        [Fact]
        public void UndoAndRedoWalkThroughEdits()
        {
            var history = new PathHistory();
            PathTrack track = Track(1f);
            history.Record(track);
            track.Add(2f, default);
            PathTrack undone = history.Undo(track)!;
            Assert.Single(undone.Keyframes);
            Assert.Equal(2, history.Redo(undone)!.Keyframes.Count);
            Assert.True(history.CanUndo);
            history.Record(undone);
            Assert.False(history.CanRedo);
        }

        [Fact]
        public void HistoryIsBounded()
        {
            var history = new PathHistory();
            PathTrack track = Track(1f);
            for (int i = 0; i < PathHistory.Capacity + 20; i++) history.Record(track);
            int steps = 0;
            while (history.Undo(track) != null) steps++;
            Assert.Equal(PathHistory.Capacity, steps);
        }

        [Fact]
        public void ZoomingKeepsTheTimeUnderThePointerStill()
        {
            var view = new TimelineView();
            view.Fit(100f);
            float pixel = view.ToPixel(40f, 1000f);
            view.Zoom(4f, 40f);
            Assert.Equal(25f, view.Span, 3);
            Assert.Equal(pixel, view.ToPixel(40f, 1000f), 2);
            view.Pan(1000f);
            Assert.Equal(100f, view.End, 3);
            view.Zoom(0.01f, 90f);
            Assert.Equal(0f, view.Start);
        }

        [Fact]
        public void TimelineTicksStayReadableAtEveryZoom()
        {
            var view = new TimelineView();
            view.Fit(3600f);
            Assert.True(view.TickStep(1000f, 60f) >= 216f);
            view.Zoom(3600f, 0f);
            Assert.True(view.TickStep(1000f, 60f) <= 0.1f);
        }

        [Fact]
        public void SnappingPrefersANearbyAnchorOverTheFrameGrid()
        {
            var anchors = new[] { 1.013f, 5f };
            Assert.Equal(1.013f, TimelineSnapping.Snap(1f, 60f, anchors, 0.05f));
            Assert.Equal(2f, TimelineSnapping.Snap(2.004f, 60f, anchors, 0.05f), 4);
        }

        [Fact]
        public void SelectionSupportsRangesTogglesAndBoxes()
        {
            PathTrack track = Track(1f, 2f, 3f, 4f);
            var selection = new KeyframeSelection();
            selection.Select(track.Keyframes[1].Id);
            selection.RangeTo(track.Keyframes[3].Id, track.Keyframes);
            Assert.Equal(3, selection.Count);
            selection.Toggle(track.Keyframes[2].Id);
            Assert.Equal(2, selection.Count);
            selection.Between(2.5f, 0.5f, track.Keyframes, additive: false);
            Assert.Equal(2, selection.Count);
            track.Remove(track.Keyframes[0].Id);
            selection.Prune(track.Keyframes);
            Assert.Equal(1, selection.Count);
        }
    }
}
