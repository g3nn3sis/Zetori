// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Cover
{
    internal sealed class CoverRefresh
    {
        private const float MoveDistance = 6f;
        private const float TurnDegrees = 1f;
        private const float MaximumAge = 5f;
        private const float TurnPause = 0.25f;

        private static readonly double TurnCosine = Math.Cos(TurnDegrees * Math.PI / 180.0);

        private bool drawn;
        private float lastX;
        private float lastY;
        private float lastZ;
        private float lastTowardX;
        private float lastTowardY;
        private float lastTowardZ;
        private float lastTime;

        internal bool Due(float x, float y, float z, float towardX, float towardY, float towardZ, float time)
        {
            float age = time - lastTime;
            bool turned = age >= TurnPause && Turned(towardX, towardY, towardZ);
            if (drawn && !Moved(x, y, z) && !turned && age < MaximumAge) return false;
            drawn = true;
            lastX = x;
            lastY = y;
            lastZ = z;
            lastTowardX = towardX;
            lastTowardY = towardY;
            lastTowardZ = towardZ;
            lastTime = time;
            return true;
        }

        internal void Forget() => drawn = false;

        private bool Moved(float x, float y, float z)
        {
            float dx = x - lastX;
            float dy = y - lastY;
            float dz = z - lastZ;
            return dx * dx + dy * dy + dz * dz >= MoveDistance * MoveDistance;
        }

        private bool Turned(float towardX, float towardY, float towardZ) =>
            towardX * lastTowardX + towardY * lastTowardY + towardZ * lastTowardZ < TurnCosine;
    }
}
