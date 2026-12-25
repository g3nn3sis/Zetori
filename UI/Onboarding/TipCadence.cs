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
        private readonly int showings;
        private float? eligibleSince;
        private int finished;

        public TipCadence(float delay = 4f, float duration = 12f, float repeat = 90f, float fade = 0.6f, int showings = 3)
        {
            if (!(delay >= 0f)) throw new ArgumentOutOfRangeException(nameof(delay));
            if (!(duration > 0f)) throw new ArgumentOutOfRangeException(nameof(duration));
            if (!(repeat >= duration)) throw new ArgumentOutOfRangeException(nameof(repeat));
            if (!(fade > 0f)) throw new ArgumentOutOfRangeException(nameof(fade));
            if (showings < 1) throw new ArgumentOutOfRangeException(nameof(showings));
            this.delay = delay;
            this.duration = duration;
            this.repeat = repeat;
            this.fade = fade;
            this.showings = showings;
        }

        public float Opacity(float now, bool eligible)
        {
            if (!eligible)
            {
                finished += Started(now);
                eligibleSince = null;
                return 0f;
            }
            eligibleSince ??= now;
            int started = Started(now);
            if (started == 0 || finished + started > showings) return 0f;
            float phase = Elapsed(now) % repeat;
            if (phase >= duration) return 0f;
            return Math.Min(1f, Math.Min(phase, duration - phase) / fade);
        }

        private float Elapsed(float now) => eligibleSince is float since ? now - since - delay : -1f;

        private int Started(float now)
        {
            float elapsed = Elapsed(now);
            return elapsed < 0f ? 0 : (int)(elapsed / repeat) + 1;
        }
    }
}
