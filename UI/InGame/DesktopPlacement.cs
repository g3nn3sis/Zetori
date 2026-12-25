// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.GameCamera;
using Zetori.Shared.Geometry;

namespace Zetori.UI.InGame
{
    internal sealed class DesktopPlacement
    {
        private const float NearClipRoom = 3f;
        private const float LeastDistance = 0.15f;
        private const float FaceShareOfView = 0.45f;
        private const float OpeningDepth = 1.3f;
        private const float NearestReach = 0.6f;
        private const float FarthestReach = 4f;

        private ScreenAnchor anchor = ScreenAnchor.Ahead(OpeningDepth);
        private Quaternion facing = Quaternion.identity;

        internal static float Scale(Camera camera) => FaceShareOfView * Distance(camera) * HalfViewTangent(camera) / InGameMetrics.FaceHalfHeight;

        internal static Vector2 ReachRange(Camera camera) => new Vector2(NearestReach, FarthestReach) * Distance(camera);

        internal void Reset()
        {
            anchor = ScreenAnchor.Ahead(OpeningDepth);
            facing = Quaternion.identity;
        }

        internal void Place(Transform root, CameraWrapper view)
        {
            Transform eye = view.Transform;
            Vector3 offset = anchor.ViewOffset(Distance(view.Camera), HalfViewTangent(view.Camera)).ToVector3();
            root.SetPositionAndRotation(eye.position + eye.rotation * offset, eye.rotation * facing);
        }

        internal void Keep(Transform root, CameraWrapper view)
        {
            Transform eye = view.Transform;
            Quaternion inverse = Quaternion.Inverse(eye.rotation);
            Float3 offset = (inverse * (root.position - eye.position)).ToFloat3();
            anchor = ScreenAnchor.FromViewOffset(offset, Distance(view.Camera), HalfViewTangent(view.Camera));
            facing = inverse * root.rotation;
        }

        private static float Distance(Camera camera) => Mathf.Max(LeastDistance, camera.nearClipPlane * NearClipRoom);

        private static float HalfViewTangent(Camera camera) => Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
    }
}
