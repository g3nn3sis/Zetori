// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Tracking
{
    internal static class FireworkEffects
    {
        internal static void Changed(ParticleSystem? system)
        {
            if (system == null) return;
            EffectController.Changed(system);
            if (system.subEmitters.subEmittersCount > 0) EffectController.Changed(system.subEmitters.GetSubEmitterSystem(0));
        }
    }
}
