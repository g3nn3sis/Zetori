// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared.Dynamics
{
    internal struct Spring
    {
        private const float StepSeconds = 1f / 240f;
        private const int MaximumSteps = 32;
        private const float RestOffset = 0.0005f;
        private const float RestSpeed = 0.01f;

        internal float Value;
        internal float Velocity;

        internal readonly bool IsResting(float target) =>
            Math.Abs(Value - target) < RestOffset && Math.Abs(Velocity) < RestSpeed;

        internal void Step(float target, float deltaTime, float stiffness, float damping)
        {
            if (deltaTime <= 0f) return;
            int steps = Math.Max(1, Math.Min(MaximumSteps, (int)Math.Ceiling(deltaTime / StepSeconds)));
            float step = deltaTime / steps;
            for (int i = 0; i < steps; i++)
            {
                Velocity += (stiffness * (target - Value) - damping * Velocity) * step;
                Value += Velocity * step;
            }
            if (!IsResting(target)) return;
            Value = target;
            Velocity = 0f;
        }

        internal void Kick(float impulse) => Velocity += impulse;

        internal void Snap(float value)
        {
            Value = value;
            Velocity = 0f;
        }
    }
}
