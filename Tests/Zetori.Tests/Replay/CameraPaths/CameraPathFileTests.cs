// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.CameraPaths;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.Replay.CameraPaths
{
    public sealed class CameraPathFileTests : IDisposable
    {
        private readonly string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

        [Fact]
        public void ReadsThePathsOlderVersionsSaved()
        {
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(CameraPathFile.Magic);
                writer.Write(CameraPathFile.FormatVersion);
                writer.Write(1);
                foreach (float value in new[] { 2.5f, 1f, 2f, 3f, 0f, 0f, 0f, 1f, 70f }) writer.Write(value);
            }

            var track = new PathTrack("Path 1");
            CameraPathFile.Import(path, track);

            PathKeyframe read = Assert.Single(track.Keyframes);
            Assert.Equal(2.5f, read.Time);
            Assert.Equal(new Float3(1f, 2f, 3f), read.Shot.Position);
            Assert.Equal(70f, read.Shot.FieldOfView);
            Assert.Equal(PathInterpolation.Smooth, read.Interpolation);
        }

        [Fact]
        public void RejectsACountTheFileCannotHold()
        {
            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(CameraPathFile.Magic);
                writer.Write(CameraPathFile.FormatVersion);
                writer.Write(1000000);
            }

            Assert.Throws<InvalidDataException>(() => CameraPathFile.Import(path, new PathTrack("Path 1")));
        }

        public void Dispose() => File.Delete(path);
    }
}
