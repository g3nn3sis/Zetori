// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Tuning
{
    internal sealed class TrailTuner
    {
        private readonly TrailRenderer trail;
        private readonly TunedValue<float> width = new TunedValue<float>((a, b) => a == b);
        private readonly TunedValue<float> seconds = new TunedValue<float>((a, b) => a == b);
        private readonly TunedValue<Gradient> colors = new TunedValue<Gradient>(EffectColors.Same, EffectColors.Copy);

        internal TrailTuner(TrailRenderer trail) => this.trail = trail;

        internal void Adjust(in EffectTuning tuning)
        {
            float wide = width.Original(trail.widthMultiplier) * tuning.Size;
            if (width.NeedsWrite(trail.widthMultiplier, wide))
            {
                trail.widthMultiplier = wide;
                width.Keep(trail.widthMultiplier);
            }
            float lasting = seconds.Original(trail.time) * tuning.Amount;
            if (seconds.NeedsWrite(trail.time, lasting))
            {
                trail.time = lasting;
                seconds.Keep(trail.time);
            }
            Gradient current = trail.colorGradient;
            Gradient wanted = colors.Original(current);
            if (tuning.Recolors) wanted = EffectColors.Tint(wanted, EffectColors.Of(tuning));
            if (!colors.NeedsWrite(current, wanted)) return;
            trail.colorGradient = wanted;
            colors.Keep(trail.colorGradient);
        }
    }
}
