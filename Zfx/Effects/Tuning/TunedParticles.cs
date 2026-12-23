// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Tuning
{
    internal sealed class TunedParticles : TunedEffect
    {
        private readonly ParticleTuner tuner;
        private readonly EffectVisibility? visibility;
        private readonly EffectSurface? surface;

        internal TunedParticles(ParticleSystem system, EffectGroup group, bool asleep) : base(system, group, asleep)
        {
            tuner = new ParticleTuner(system);
            if (!system.TryGetComponent(out ParticleSystemRenderer renderer)) return;
            visibility = new EffectVisibility(renderer);
            surface = new EffectSurface(renderer);
        }

        protected override void Adjust(in EffectTuning tuning)
        {
            tuner.Adjust(tuning);
            visibility?.Show(tuning.Shown);
            surface?.Adjust(tuning, Color.white, false);
        }
    }
}
