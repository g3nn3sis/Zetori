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

        private float? setAside;

        public float Value { get; private set; }

        public float Target { get; private set; }

        public void Aim(float target) => Target = target;

        public void Snap(float value)
        {
            Value = value;
            Target = value;
        }

        public void Reset()
        {
            setAside = null;
            Snap(0f);
        }

        public void SetAside(bool away)
        {
            if (away == setAside.HasValue) return;
            float shown = setAside ?? 0f;
            setAside = away ? Target : null;
            Snap(shown);
        }

        public void Step(float deltaTime, float maximum)
        {
            float limit = Math.Max(0f, maximum);
            Target = Math.Max(0f, Math.Min(limit, Target));
            Value = Easing.Approach(Value, Target, GlideRate, deltaTime);
            if (Math.Abs(Target - Value) < SnapDistance) Value = Target;
            Value = Math.Max(0f, Math.Min(limit, Value));
        }
    }
}
