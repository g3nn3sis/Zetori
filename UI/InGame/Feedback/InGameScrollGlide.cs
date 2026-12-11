// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared.Dynamics;

namespace Zetori.UI.InGame.Feedback
{
    internal sealed class InGameScrollGlide
    {
        private const float GlideRate = 17f;
        private const float SnapDistance = 0.00025f;

        internal float Value { get; private set; }

        internal float Target { get; private set; }

        internal void Aim(float target) => Target = target;

        internal void Snap(float value)
        {
            Value = value;
            Target = value;
        }

        internal void Step(float deltaTime, float maximum)
        {
            float limit = Math.Max(0f, maximum);
            Target = Math.Max(0f, Math.Min(limit, Target));
            Value = Easing.Approach(Value, Target, GlideRate, deltaTime);
            if (Math.Abs(Target - Value) < SnapDistance) Value = Target;
            Value = Math.Max(0f, Math.Min(limit, Value));
        }
    }
}
