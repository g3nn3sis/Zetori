// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Replay.Playback;
using Zetori.Shared.Geometry;

namespace Zetori.GameCamera.Modes
{
    internal static class PathCamera
    {
        internal static void Run(CameraWrapper camera, ReplayPlayer replay)
        {
            if (!replay.TryEvaluatePath(replay.PosedAt, out CameraShot shot)) return;
            camera.SetPose(shot.Position.ToVector3(), shot.Rotation.ToQuaternion());
            camera.Camera.fieldOfView = shot.FieldOfView;
        }
    }
}
