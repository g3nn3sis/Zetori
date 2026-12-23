// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Tuning
{
    internal sealed class TunedTrail : TunedEffect
    {
        private readonly TrailTuner tuner;
        private readonly EffectVisibility visibility;
        private readonly EffectSurface surface;

        internal TunedTrail(TrailRenderer trail, EffectGroup group, bool asleep) : base(trail, group, asleep)
        {
            tuner = new TrailTuner(trail);
            visibility = new EffectVisibility(trail);
            surface = new EffectSurface(trail);
        }

        protected override void Adjust(in EffectTuning tuning)
        {
            tuner.Adjust(tuning);
            visibility.Show(tuning.Shown);
            surface.Adjust(tuning, Color.white, false);
        }
    }
}
