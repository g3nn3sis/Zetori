// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Effects.Engine.Glows;

namespace Zetori.Zfx.Effects.Tracking
{
    internal static class FireworkEffects
    {
        private const float Range = 60f;
        private const float Strength = 150f;
        private const float Size = 4f;
        private const float Life = 1.4f;

        internal static void Burst(Firework firework, int index)
        {
            if (firework == null || index < 0 || index >= firework.explosions.Length || firework.explosions[index] == null) return;
            Color color = Color.Lerp(firework.colorOrigin, firework.colorTarget, 0.3f).linear;
            EffectController.Flash(EffectGroup.Map, new EffectGlow(firework.explosions[index].transform.position, Range, new Vector3(color.r, color.g, color.b) * Strength, Size), Life);
        }

        internal static void Changed(ParticleSystem? system)
        {
            if (system == null) return;
            EffectController.Changed(system);
            if (system.subEmitters.subEmittersCount > 0) EffectController.Changed(system.subEmitters.GetSubEmitterSystem(0));
        }
    }
}
