// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.GameCamera.Feed
{
    internal readonly struct CameraShotView
    {
        internal readonly Pose Pose;
        internal readonly float FieldOfView;
        internal readonly int Layers;

        private CameraShotView(Pose pose, float fieldOfView, int layers)
        {
            Pose = pose;
            FieldOfView = fieldOfView;
            Layers = layers;
        }

        internal static CameraShotView Of(CameraWrapper output) => new CameraShotView(
            new Pose(output.Transform.position, output.Transform.rotation), output.Camera.fieldOfView, output.Camera.cullingMask);
    }
}
