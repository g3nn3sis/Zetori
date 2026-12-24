// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.GameCamera.Framing
{
    internal readonly struct FrameLens
    {
        internal FrameLens(float fieldOfView, float aspect, float shiftX, float shiftY)
        {
            FieldOfView = fieldOfView;
            Aspect = aspect;
            ShiftX = shiftX;
            ShiftY = shiftY;
        }

        internal float FieldOfView { get; }
        internal float Aspect { get; }
        internal float ShiftX { get; }
        internal float ShiftY { get; }
    }
}
