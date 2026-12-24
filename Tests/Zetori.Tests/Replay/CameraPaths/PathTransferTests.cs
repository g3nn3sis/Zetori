// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.CameraPaths;
using Zetori.Replay.CameraPaths.Editing;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.Replay.CameraPaths
{
    public sealed class PathTransferTests : IDisposable
    {
        private readonly string root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())).FullName;

        [Fact]
        public void ExportsNeverReplaceAnEarlierFile()
        {
            PathTrack track = Track("Finale", 1f, 2f);

            string first = PathTransfer.Export(track, root, "match");
            string second = PathTransfer.Export(track, root, "match");

            Assert.Equal("match - Finale.gcpaths", Path.GetFileName(first));
            Assert.Equal("match - Finale (2).gcpaths", Path.GetFileName(second));
            Assert.Equal(2, Assert.Single(PathTransfer.Read(first).Paths).Keyframes.Count);
        }

        [Fact]
        public void RejectsOtherFiles()
        {
            string other = Path.Combine(root, "notes.txt");
            File.WriteAllText(other, "notes");

            Assert.Throws<InvalidDataException>(() => PathTransfer.Read(other));
        }

        [Fact]
        public void ImportingReplacesTheEmptyStartingPath()
        {
            var set = new PathSet();

            int added = set.Import(new PathSet(new[] { Track("Finale", 1f) }, 0));

            Assert.Equal(1, added);
            Assert.Equal("Finale", Assert.Single(set.Paths).Name);
        }

        [Fact]
        public void ImportingRenamesAPathWhoseNameIsTaken()
        {
            var set = new PathSet(new[] { Track("Finale", 1f) }, 0);

            set.Import(new PathSet(new[] { Track("Finale", 2f), new PathTrack("Empty") }, 0));

            Assert.Equal(new[] { "Finale", "Finale 1" }, set.Paths.Select(path => path.Name));
            Assert.Equal(1, set.ActiveIndex);
        }

        [Fact]
        public void ChangingTheTimeToTheNextKeyframeShiftsTheLaterOnes()
        {
            PathTrack track = Track("Finale", 1f, 3f, 4f);

            Assert.True(KeyframeEdits.SetDuration(track, track.Keyframes[0].Id, 5f));

            Assert.Equal(new[] { 1f, 6f, 7f }, track.Keyframes.Select(keyframe => keyframe.Time));
            Assert.False(KeyframeEdits.SetDuration(track, track.Keyframes[2].Id, 1f));
        }

        [Fact]
        public void LinesStopAtCutsAndStayWithinThePointLimit()
        {
            PathTrack track = Track("Finale", 1f, 2f, 3f, 4f);
            track.Keyframes[1].Interpolation = PathInterpolation.Cut;

            List<List<Float3>> strips = PathGeometry.Strips(track, 8, 4000);

            Assert.Equal(2, strips.Count);
            Assert.Equal(new[] { 9, 9 }, strips.Select(strip => strip.Count));
            Assert.All(PathGeometry.Strips(track, 8, 6), strip => Assert.Equal(3, strip.Count));
        }

        public void Dispose() => Directory.Delete(root, recursive: true);

        private static PathTrack Track(string name, params float[] times)
        {
            var track = new PathTrack(name);
            foreach (float time in times) track.Add(time, new CameraShot(new Float3(time, 0f, 0f), FloatQuaternion.Identity, 60f));
            return track;
        }
    }
}
