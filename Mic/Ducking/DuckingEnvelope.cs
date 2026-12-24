// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Shared;
using Zetori.Shared.Dynamics;

namespace Zetori.Mic.Ducking
{
    internal sealed class DuckingEnvelope
    {
        private float attenuation;
        private float held;

        internal bool Speaking { get; private set; }

        internal float Gain => attenuation <= 0f ? 1f : Decibels.ToGain(-attenuation);

        internal void Reset()
        {
            Speaking = false;
            attenuation = 0f;
            held = 0f;
        }

        internal float Step(float level, DuckingProfile profile, float deltaTime)
        {
            float elapsed = Math.Max(0f, deltaTime);
            Detect(Decibels.FromGain(level), profile, elapsed);
            float target = Speaking ? profile.Reduction : 0f;
            float seconds = target > attenuation ? profile.Attack : profile.Release;
            float step = seconds <= 0f ? float.MaxValue : Math.Max(profile.Reduction, attenuation) / seconds * elapsed;
            attenuation = Easing.MoveTowards(attenuation, target, step);
            return Gain;
        }

        private void Detect(float decibels, DuckingProfile profile, float elapsed)
        {
            float needed = Speaking ? profile.Threshold - profile.Hysteresis : profile.Threshold;
            if (decibels >= needed)
            {
                Speaking = true;
                held = 0f;
                return;
            }
            if (!Speaking) return;
            held += elapsed;
            Speaking = held < profile.Hold;
        }
    }
}
