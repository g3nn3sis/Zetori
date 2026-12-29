// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Glows
{
    internal sealed class EffectGlows
    {
        private const int MostSteady = 32;
        private const int MostFlashes = 16;

        private readonly EffectGlow[] steady = new EffectGlow[MostSteady];
        private readonly EffectGlow[] flashes = new EffectGlow[MostFlashes];
        private readonly float[] ages = new float[MostFlashes];
        private readonly float[] lives = new float[MostFlashes];
        private int steadyCount;
        private int nextFlash;

        internal int Count => steadyCount + MostFlashes;

        internal EffectGlow this[int index] => index < steadyCount ? steady[index] : flashes[index - steadyCount].Faded(GlowFade.At(ages[index - steadyCount], lives[index - steadyCount]));

        internal void Step(float deltaTime)
        {
            steadyCount = 0;
            for (int i = 0; i < MostFlashes; i++) ages[i] += deltaTime;
        }

        internal void Shine(in EffectGlow glow)
        {
            if (steadyCount < MostSteady) steady[steadyCount++] = glow;
        }

        internal void Flash(in EffectGlow glow, float life)
        {
            flashes[nextFlash] = glow;
            ages[nextFlash] = 0f;
            lives[nextFlash] = life;
            nextFlash = (nextFlash + 1) % MostFlashes;
        }

        internal bool ShinesNear(Vector3 place, float reach)
        {
            for (int i = 0; i < steadyCount; i++)
                if ((steady[i].Place - place).sqrMagnitude < reach * reach) return true;
            return false;
        }
    }
}
