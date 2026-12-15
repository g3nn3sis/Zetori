// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Onboarding
{
    internal sealed class TipCadence
    {
        private readonly float delay;
        private readonly float duration;
        private readonly float repeat;
        private readonly float fade;
        private float? eligibleSince;

        public TipCadence(float delay = 4f, float duration = 12f, float repeat = 90f, float fade = 0.6f)
        {
            if (!(delay >= 0f)) throw new ArgumentOutOfRangeException(nameof(delay));
            if (!(duration > 0f)) throw new ArgumentOutOfRangeException(nameof(duration));
            if (!(repeat >= duration)) throw new ArgumentOutOfRangeException(nameof(repeat));
            if (!(fade > 0f)) throw new ArgumentOutOfRangeException(nameof(fade));
            this.delay = delay;
            this.duration = duration;
            this.repeat = repeat;
            this.fade = fade;
        }

        public float Opacity(float now, bool eligible)
        {
            if (!eligible)
            {
                eligibleSince = null;
                return 0f;
            }
            eligibleSince ??= now;
            float elapsed = now - eligibleSince.Value - delay;
            if (elapsed < 0f) return 0f;
            float phase = elapsed % repeat;
            if (phase >= duration) return 0f;
            return Math.Min(1f, Math.Min(phase, duration - phase) / fade);
        }
    }
}
