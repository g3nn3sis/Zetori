// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Xunit;
using Zetori.Replay.CameraPaths;
using Zetori.Replay.Export;
using Zetori.Replay.Mixer;
using Zetori.Shared.Geometry;

namespace Zetori.Tests.Replay.Export
{
    public sealed class RenderCaptureTests
    {
        [Fact]
        public void LaterMixerChangesDoNotReachTheCapture()
        {
            var mixer = new MixerState();
            mixer.Master.Volume = 0.5f;
            RenderCapture capture = RenderCapture.Of(string.Empty, mixer, null, null);

            mixer.Master.Volume = 0.25f;
            capture.Mixer().Master.Volume = 0.75f;

            Assert.Equal(0.5f, capture.Mixer().Master.Volume);
        }

        [Fact]
        public void LaterPathChangesDoNotReachTheCapture()
        {
            var track = new PathTrack("Orbit") { Loop = true };
            track.Add(1f, Shot(1f));
            track.Add(2f, Shot(2f));
            RenderCapture capture = RenderCapture.Of(string.Empty, null, track, null);

            track.Add(3f, Shot(3f));
            track.Loop = false;

            PathTrack captured = capture.Path()!;
            Assert.Equal(("Orbit", true, 2), (captured.Name, captured.Loop, captured.Keyframes.Count));
            Assert.Equal(new Float3(2f, 0f, 0f), captured.Keyframes[1].Shot.Position);
        }

        [Fact]
        public void LaterWebChangesDoNotReachTheCapture()
        {
            var nodes = new List<Float3> { new Float3(1f, 2f, 3f) };
            RenderCapture capture = RenderCapture.Of(string.Empty, null, null, nodes);

            nodes.Clear();

            Assert.Equal(new[] { new Float3(1f, 2f, 3f) }, capture.WebNodes);
        }

        [Fact]
        public void NothingCapturedGivesADefaultMixerAndNoPath()
        {
            Assert.True(RenderCapture.Empty.Mixer().IsDefault);
            Assert.Null(RenderCapture.Empty.Path());
            Assert.Empty(RenderCapture.Empty.WebNodes);
            Assert.Empty(RenderCapture.Empty.Settings);
        }

        private static CameraShot Shot(float x) => new CameraShot(new Float3(x, 0f, 0f), FloatQuaternion.FromEuler(0f, 0f, 0f), 60f);
    }
}
