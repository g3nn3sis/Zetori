// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.CameraPaths;
using Zetori.Replay.CameraPaths.Editing;
using Zetori.Replay.Storage;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.Replay.CameraPaths
{
    public sealed class PathSetTests : IDisposable
    {
        private readonly string root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;

        private string Target => Path.Combine(root, "match.gcpaths");

        [Fact]
        public void KeepsEveryPathAndKeyframeSetting()
        {
            var set = new PathSet();
            PathKeyframe first = set.Active.Add(1f, Shot(1f));
            first.Interpolation = PathInterpolation.Bezier;
            first.Easing = PathEasing.InOut;
            first.OutHandle = new Float3(1f, 2f, 3f);
            first.LookAtActor = 7;
            first.LookAtOffset = new Float3(0f, 0.5f, 0f);
            set.Active.ConstantSpeed = true;
            set.Active.Speed = 2f;
            set.Add();
            Assert.True(set.Rename("Finale"));
            Assert.True(PathSetCodec.Write(Target, set));

            Assert.Equal(SidecarState.Loaded, PathSetCodec.Read(Target, out PathSet loaded));
            Assert.Equal(new[] { "Path 1", "Finale" }, loaded.Paths.Select(path => path.Name));
            Assert.Equal(1, loaded.ActiveIndex);
            PathKeyframe read = Assert.Single(loaded.Paths[0].Keyframes);
            Assert.Equal(PathInterpolation.Bezier, read.Interpolation);
            Assert.Equal(PathEasing.InOut, read.Easing);
            Assert.Equal(new Float3(1f, 2f, 3f), read.OutHandle);
            Assert.Equal(7, read.LookAtActor);
            Assert.Equal(new Float3(0f, 0.5f, 0f), read.LookAtOffset);
            Assert.True(loaded.Paths[0].ConstantSpeed);
            Assert.Equal(2f, loaded.Paths[0].Speed);
        }

        [Fact]
        public void ADamagedFileGivesAnEmptySet()
        {
            File.WriteAllText(Target, "not a path");
            Assert.Equal(SidecarState.Damaged, PathSetCodec.Read(Target, out PathSet set));
            Assert.True(set.IsEmpty);
        }

        [Fact]
        public void NamesStayUniqueAndTheLastPathIsReplaced()
        {
            var set = new PathSet();
            set.Duplicate();
            Assert.Equal("Path 2", set.Active.Name);
            Assert.False(set.Rename("path 1"));
            set.Remove();
            set.Remove();
            Assert.Single(set.Paths);
            Assert.True(set.IsEmpty);
        }

        [Fact]
        public void AClipStartsAndEndsWhereThePathWas()
        {
            var set = new PathSet();
            for (int i = 0; i <= 4; i++) set.Active.Add(i * 2f, Shot(i));
            var evaluator = new PathEvaluator(set.Active);
            evaluator.TryEvaluate(3f, null, out CameraShot start);
            evaluator.TryEvaluate(7f, null, out CameraShot end);

            PathTrack clip = set.Slice(3f, 7f).Active;

            Assert.Equal(new[] { 0f, 1f, 3f, 4f }, clip.Keyframes.Select(keyframe => keyframe.Time));
            Assert.Equal(start.Position, clip.Keyframes[0].Shot.Position);
            Assert.Equal(end.Position, clip.Keyframes[3].Shot.Position);
        }

        [Fact]
        public void AClipOfAFasterPathKeepsItsPlaybackTiming()
        {
            var set = new PathSet();
            for (int i = 0; i <= 4; i++) set.Active.Add(i * 2f, Shot(i));
            set.Active.Speed = 2f;

            PathTrack clip = set.Slice(0f, 3f).Active;

            Assert.Equal(1f, clip.Speed);
            Assert.Equal(new[] { 0f, 1f, 2f, 3f }, clip.Keyframes.Select(keyframe => keyframe.Time));
        }

        [Theory]
        [InlineData(0f, 12f, 1f)]
        [InlineData(5f, 11f, 1f)]
        [InlineData(3f, 9f, 2f)]
        public void AClipOfALoopingPathMovesLikeTheOriginal(float from, float to, float speed)
        {
            var set = new PathSet();
            for (int i = 0; i <= 5; i++) set.Active.Add(i * 2f, Shot(i));
            foreach (PathKeyframe keyframe in set.Active.Keyframes) keyframe.Interpolation = PathInterpolation.Linear;
            set.Active.Loop = true;
            set.Active.LoopStart = 1f;
            set.Active.LoopEnd = 5f;
            set.Active.Speed = speed;

            var original = new PathEvaluator(set.Active);
            var clip = new PathEvaluator(set.Slice(from, to).Active);

            for (float time = from + 0.13f; time < to; time += 0.25f)
            {
                original.TryEvaluate(time, null, out CameraShot expected);
                clip.TryEvaluate(time - from, null, out CameraShot actual);
                Assert.Equal(expected.Position.X, actual.Position.X, 2);
            }
        }

        [Fact]
        public void UndoKeepsARenamedPath()
        {
            var editor = new PathEditor(new PathSet());
            editor.Add(1f, Shot(1f));
            Assert.True(editor.RenamePath("Finale"));

            Assert.True(editor.Undo());
            Assert.Equal("Finale", editor.Track.Name);
            Assert.True(editor.Redo());
            Assert.Equal("Finale", editor.Track.Name);
        }

        [Fact]
        public void LoopPointsLandOnTheTimelineWhereTheyPlay()
        {
            var set = new PathSet();
            set.Active.Add(2f, Shot(0f));
            set.Active.Add(10f, Shot(1f));
            set.Active.Speed = 2f;
            Assert.Equal(4f, new PathEvaluator(set.Active).PlaybackTimeAt(6f));
        }

        [Fact]
        public void UndoAndRedoBringEditsBack()
        {
            var editor = new PathEditor(new PathSet());
            editor.Add(1f, Shot(1f));
            editor.Add(2f, Shot(2f));
            editor.Delete();
            Assert.Single(editor.Track.Keyframes);

            Assert.True(editor.Undo());
            Assert.Equal(2, editor.Track.Keyframes.Count);
            Assert.True(editor.Redo());
            Assert.Single(editor.Track.Keyframes);
        }

        [Fact]
        public void ADragIsOneUndoStep()
        {
            var editor = new PathEditor(new PathSet());
            editor.Add(1f, Shot(1f));
            editor.Drag(0.5f);
            editor.Drag(0.5f);
            editor.EndGesture();
            Assert.Equal(2f, editor.Track.Keyframes[0].Time);

            editor.Undo();
            Assert.Equal(1f, editor.Track.Keyframes[0].Time);
        }

        [Fact]
        public void SwitchingPathsForgetsTheSelectionAndHistory()
        {
            var editor = new PathEditor(new PathSet());
            editor.Add(1f, Shot(1f));
            editor.NewPath();
            Assert.Equal(0, editor.Selection.Count);
            Assert.False(editor.CanUndo);
        }

        public void Dispose() => Directory.Delete(root, true);

        private static CameraShot Shot(float x) => new CameraShot(new Float3(x, 0f, 0f), FloatQuaternion.Identity, 60f);
    }
}
