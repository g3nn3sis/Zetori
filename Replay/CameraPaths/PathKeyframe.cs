// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Geometry;

namespace Zetori.Replay.CameraPaths
{
    internal sealed class PathKeyframe
    {
        internal const int NoTarget = -1;

        internal PathKeyframe(int id, float time, CameraShot shot)
        {
            Id = id;
            Time = time;
            Shot = shot;
        }

        internal int Id { get; }
        internal float Time { get; set; }
        internal CameraShot Shot { get; set; }
        internal PathInterpolation Interpolation { get; set; }
        internal PathEasing Easing { get; set; }
        internal Float3 InHandle { get; set; }
        internal Float3 OutHandle { get; set; }
        internal float Smoothing { get; set; } = 1f;
        internal int LookAtActor { get; set; } = NoTarget;
        internal Float3 LookAtOffset { get; set; }

        internal bool Breaks => Interpolation == PathInterpolation.Hold || Interpolation == PathInterpolation.Cut;

        internal PathKeyframe Copy(int id) => new PathKeyframe(id, Time, Shot)
        {
            Interpolation = Interpolation,
            Easing = Easing,
            InHandle = InHandle,
            OutHandle = OutHandle,
            Smoothing = Smoothing,
            LookAtActor = LookAtActor,
            LookAtOffset = LookAtOffset
        };
    }
}
