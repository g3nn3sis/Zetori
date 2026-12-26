// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.InGame.Companions.Figures
{
    internal sealed class FigureSpin
    {
        private const float DegreesPerRadius = 57.29578f;
        private const float FullTurn = 360f;
        private const float SpeedResponse = 22f;
        private const float Friction = 2.6f;
        private const float ReturnDelay = 2.5f;
        private const float ReturnRate = 3f;
        private const float RestDegrees = 0.05f;
        private const float TwirlSeconds = 0.9f;

        private readonly bool returns;
        private float turned;
        private float speed;
        private float untouched;
        private float twirl = 1f;
        private bool held;
        private bool facing;

        public FigureSpin(bool returns = true) => this.returns = returns;

        public float Degrees => turned + (1f - Easing.OutCubic(twirl)) * FullTurn;

        public bool Resting => turned == 0f && speed == 0f && twirl >= 1f;

        public void Twirl() => twirl = 0f;

        public void Face() => facing = true;

        public void Reset()
        {
            turned = 0f;
            speed = 0f;
            untouched = 0f;
            twirl = 1f;
            held = false;
            facing = false;
        }

        public void Drag(float distance, float radius, float deltaTime)
        {
            if (radius <= 0f || deltaTime <= 0f) return;
            float moved = -distance / radius * DegreesPerRadius;
            turned += moved;
            speed = Easing.Approach(speed, moved / deltaTime, SpeedResponse, deltaTime);
            untouched = 0f;
            held = true;
            facing = false;
        }

        public void Step(float deltaTime)
        {
            twirl = Math.Min(1f, twirl + deltaTime / TwirlSeconds);
            if (held)
            {
                held = false;
                return;
            }
            turned += speed * deltaTime;
            speed = Easing.Approach(speed, 0f, Friction, deltaTime);
            untouched += deltaTime;
            facing |= returns && untouched >= ReturnDelay;
            if (!facing) return;
            speed = 0f;
            turned = Easing.Approach(Nearest(turned), 0f, ReturnRate, deltaTime);
            if (Math.Abs(turned) < RestDegrees) turned = 0f;
        }

        private static float Nearest(float degrees) => degrees - (float)Math.Round(degrees / FullTurn) * FullTurn;
    }
}
