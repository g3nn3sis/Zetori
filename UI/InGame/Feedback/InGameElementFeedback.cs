// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.InGame.Feedback
{
    internal sealed class InGameElementFeedback
    {
        private const float HoverRate = 18f;
        private const float ActiveRate = 13f;
        private const float PressStiffness = 640f;
        private const float PressDamping = 23f;
        private const float ActivationKick = -5.5f;

        private Spring press;
        private bool seen;
        private bool wasActive;

        public float Hover { get; private set; }

        public float Active { get; private set; }

        public float Press => press.Value;

        public float PressMix => Easing.Clamp01(press.Value);

        public float Engaged => Math.Max(Hover, PressMix);

        public void Reset()
        {
            Hover = 0f;
            Active = 0f;
            press = default;
            seen = false;
            wasActive = false;
        }

        public void Step(float deltaTime, float hoverTarget, bool pressed, bool active)
        {
            if (!seen)
            {
                seen = true;
                Active = active ? 1f : 0f;
                wasActive = active;
            }
            Hover = Easing.Approach(Hover, Easing.Clamp01(hoverTarget), HoverRate, deltaTime);
            Active = Easing.Approach(Active, active ? 1f : 0f, ActiveRate, deltaTime);
            if (active && !wasActive) press.Kick(ActivationKick);
            wasActive = active;
            press.Step(pressed ? 1f : 0f, deltaTime, PressStiffness, PressDamping);
        }
    }
}
