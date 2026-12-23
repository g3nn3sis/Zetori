// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.Workspace
{
    internal static class HeightSpring
    {
        private const int MostSteps = 32;
        private const float StepSeconds = 1f / 240;
        private const float Stiffness = 420;
        private const float Damping = 27;
        private const float SnapDistance = 0.5f;
        private const float SettledSpeed = 1;

        internal static float Step(float height, ref float velocity, float target, float dt, float minimum)
        {
            if (dt <= 0) return height;
            int steps = Math.Min(MostSteps, Math.Max(1, (int)Math.Ceiling(dt / StepSeconds)));
            float step = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                velocity += (Stiffness * (target - height) - Damping * velocity) * step;
                height += velocity * step;
            }
            if (height < minimum)
            {
                height = minimum;
                velocity = Math.Max(0, velocity);
            }
            if (Math.Abs(height - target) >= SnapDistance || Math.Abs(velocity) >= SettledSpeed) return height;
            velocity = 0;
            return target;
        }
    }
}
