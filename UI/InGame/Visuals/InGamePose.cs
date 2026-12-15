// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.UI.InGame.Visuals
{
    internal readonly struct InGamePose
    {
        public static readonly InGamePose Identity = new InGamePose(Vector2.zero, 1f, Vector2.zero, 0f);

        public readonly Vector2 Pivot;
        public readonly float Scale;
        public readonly Vector2 Offset;
        public readonly float Sink;

        public InGamePose(Vector2 pivot, float scale, Vector2 offset, float sink)
        {
            Pivot = pivot;
            Scale = scale;
            Offset = offset;
            Sink = sink;
        }

        public bool IsIdentity => Scale == 1f && Offset == Vector2.zero && Sink == 0f;

        public Vector2 Apply(Vector2 point) =>
            Scale == 1f && Offset == Vector2.zero ? point : Pivot + (point - Pivot) * Scale + Offset;

        public float Depth(float depth) => depth + Sink;
    }
}
