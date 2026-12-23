// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Tuning
{
    internal static class EffectCurves
    {
        internal static ParticleSystem.MinMaxCurve Scale(ParticleSystem.MinMaxCurve curve, float factor)
        {
            ParticleSystem.MinMaxCurve scaled = curve;
            scaled.constantMin = curve.constantMin * factor;
            scaled.constantMax = curve.constantMax * factor;
            scaled.curveMultiplier = curve.curveMultiplier * factor;
            return scaled;
        }

        internal static ParticleSystem.MinMaxCurve ScaleCount(ParticleSystem.MinMaxCurve count, float factor)
        {
            ParticleSystem.MinMaxCurve scaled = Scale(count, factor);
            if (factor <= 0f) return scaled;
            if (count.constantMin >= 1f) scaled.constantMin = Mathf.Max(1f, scaled.constantMin);
            if (count.constantMax >= 1f) scaled.constantMax = Mathf.Max(1f, scaled.constantMax);
            return scaled;
        }

        internal static bool Same(ParticleSystem.MinMaxCurve a, ParticleSystem.MinMaxCurve b)
        {
            if (a.mode != b.mode) return false;
            return a.mode switch
            {
                ParticleSystemCurveMode.Constant => a.constantMax == b.constantMax,
                ParticleSystemCurveMode.TwoConstants => a.constantMin == b.constantMin && a.constantMax == b.constantMax,
                ParticleSystemCurveMode.TwoCurves => a.curveMultiplier == b.curveMultiplier && Equals(a.curveMin, b.curveMin) && Equals(a.curveMax, b.curveMax),
                _ => a.curveMultiplier == b.curveMultiplier && Equals(a.curveMax, b.curveMax)
            };
        }
    }
}
