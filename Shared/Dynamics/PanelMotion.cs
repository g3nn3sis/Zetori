// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Shared.Dynamics
{
    internal sealed class PanelMotion
    {
        private const float StretchPerSpeed = 0.00011f;
        private const float MaximumStretch = 0.18f;
        private const float Stiffness = 340f;
        private const float Damping = 12f;
        private const float VelocityResponse = 16f;
        private const float CrossSquash = 0.55f;
        private const float MinimumScale = 0.72f;
        private const float MaximumScale = 1.3f;
        private const float StepSeconds = 1f / 240f;
        private const float RestOffset = 0.0008f;
        private const float RestSpeed = 0.01f;
        private const float RestVelocity = 4f;

        public static readonly Vector2 OpenKick = new Vector2(-0.45f, 1.1f);
        public static readonly Vector2 CloseKick = new Vector2(0.55f, -1.3f);
        public static readonly Vector2 GrabKick = new Vector2(0.25f, -0.5f);

        private Vector2 deformation;
        private Vector2 deformationSpeed;
        private Vector2 velocity;

        public bool Resting => deformation == Vector2.zero && deformationSpeed == Vector2.zero && velocity == Vector2.zero;

        public Vector2 Scale => new Vector2(
            Mathf.Clamp(1f + deformation.x - CrossSquash * deformation.y, MinimumScale, MaximumScale),
            Mathf.Clamp(1f + deformation.y - CrossSquash * deformation.x, MinimumScale, MaximumScale));

        public void Kick(Vector2 impulse) => deformationSpeed += impulse;

        public void Reset() => deformation = deformationSpeed = velocity = Vector2.zero;

        public void Tick(float dt, Vector2 moved, bool dragging, float stretch = 1f)
        {
            if (dt <= 0f) return;
            Vector2 measured = dragging ? moved / dt : Vector2.zero;
            velocity = Vector2.Lerp(velocity, measured, 1f - Mathf.Exp(-VelocityResponse * dt));
            if (!dragging && velocity.magnitude < RestVelocity) velocity = Vector2.zero;
            Vector2 target = new Vector2(Stretch(velocity.x, stretch), Stretch(velocity.y, stretch));
            int steps = Mathf.Clamp(Mathf.CeilToInt(dt / StepSeconds), 1, 32);
            float step = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                Vector2 acceleration = Stiffness * (target - deformation) - Damping * deformationSpeed;
                deformationSpeed += acceleration * step;
                deformation += deformationSpeed * step;
            }
            Settle(target);
        }

        private static float Stretch(float speed, float amount) => Mathf.Min(Mathf.Abs(speed) * StretchPerSpeed * amount, MaximumStretch);

        private void Settle(Vector2 target)
        {
            if (target != Vector2.zero) return;
            if (deformation.magnitude >= RestOffset || deformationSpeed.magnitude >= RestSpeed) return;
            deformation = Vector2.zero;
            deformationSpeed = Vector2.zero;
        }
    }
}
