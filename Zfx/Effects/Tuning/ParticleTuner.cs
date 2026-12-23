// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Curve = UnityEngine.ParticleSystem.MinMaxCurve;
using Gradients = UnityEngine.ParticleSystem.MinMaxGradient;

namespace Zetori.Zfx.Effects.Tuning
{
    internal sealed class ParticleTuner
    {
        private readonly ParticleSystem system;
        private readonly TunedValue<Curve> sizeX = NewCurve();
        private readonly TunedValue<Curve> sizeY = NewCurve();
        private readonly TunedValue<Curve> sizeZ = NewCurve();
        private readonly TunedValue<Curve> rateOverTime = NewCurve();
        private readonly TunedValue<Curve> rateOverDistance = NewCurve();
        private readonly TunedValue<float> speed = new TunedValue<float>((a, b) => a == b);
        private readonly TunedValue<int> most = new TunedValue<int>((a, b) => a == b);
        private readonly List<TunedValue<Curve>> bursts = new List<TunedValue<Curve>>();
        private readonly TunedValue<Gradients> startColor = NewColors();
        private readonly TunedValue<Gradients> lifetimeColor = NewColors();
        private readonly TunedValue<Gradients> speedColor = NewColors();
        private readonly TunedValue<Gradients> trailLifetimeColor = NewColors();
        private readonly TunedValue<Gradients> trailColor = NewColors();

        internal ParticleTuner(ParticleSystem system) => this.system = system;

        internal void Adjust(in EffectTuning tuning)
        {
            AdjustMain(tuning);
            AdjustEmission(tuning.Amount);
            AdjustColors(tuning);
        }

        private void AdjustMain(in EffectTuning tuning)
        {
            ParticleSystem.MainModule main = system.main;
            if (Scales(sizeX, main.startSizeX, tuning.Size, out Curve width))
            {
                main.startSizeX = width;
                sizeX.Keep(main.startSizeX);
            }
            if (main.startSize3D) AdjustOtherSides(main, tuning.Size);
            float pace = speed.Original(main.simulationSpeed) * tuning.Speed;
            if (speed.NeedsWrite(main.simulationSpeed, pace))
            {
                main.simulationSpeed = pace;
                speed.Keep(main.simulationSpeed);
            }
            int room = Mathf.CeilToInt(most.Original(main.maxParticles) * Mathf.Max(1f, tuning.Amount));
            if (!most.NeedsWrite(main.maxParticles, room)) return;
            main.maxParticles = room;
            most.Keep(main.maxParticles);
        }

        private void AdjustOtherSides(ParticleSystem.MainModule main, float size)
        {
            if (Scales(sizeY, main.startSizeY, size, out Curve height))
            {
                main.startSizeY = height;
                sizeY.Keep(main.startSizeY);
            }
            if (!Scales(sizeZ, main.startSizeZ, size, out Curve depth)) return;
            main.startSizeZ = depth;
            sizeZ.Keep(main.startSizeZ);
        }

        private void AdjustEmission(float amount)
        {
            ParticleSystem.EmissionModule emission = system.emission;
            if (Scales(rateOverTime, emission.rateOverTime, amount, out Curve overTime))
            {
                emission.rateOverTime = overTime;
                rateOverTime.Keep(emission.rateOverTime);
            }
            if (Scales(rateOverDistance, emission.rateOverDistance, amount, out Curve overDistance))
            {
                emission.rateOverDistance = overDistance;
                rateOverDistance.Keep(emission.rateOverDistance);
            }
            for (int i = 0; i < emission.burstCount; i++) AdjustBurst(emission, i, amount);
        }

        private void AdjustBurst(ParticleSystem.EmissionModule emission, int index, float amount)
        {
            while (bursts.Count <= index) bursts.Add(NewCurve());
            TunedValue<Curve> count = bursts[index];
            ParticleSystem.Burst burst = emission.GetBurst(index);
            Curve wanted = EffectCurves.ScaleCount(count.Original(burst.count), amount);
            if (!count.NeedsWrite(burst.count, wanted)) return;
            burst.count = wanted;
            emission.SetBurst(index, burst);
            count.Keep(emission.GetBurst(index).count);
        }

        private void AdjustColors(in EffectTuning tuning)
        {
            Color? tint = tuning.Recolors ? EffectColors.Of(tuning) : null;
            Color? grey = tuning.Recolors ? Color.white : null;
            ParticleSystem.MainModule main = system.main;
            if (Colors(startColor, main.startColor, tint, out Gradients start))
            {
                main.startColor = start;
                startColor.Keep(main.startColor);
            }
            ParticleSystem.ColorOverLifetimeModule lifetime = system.colorOverLifetime;
            if (lifetime.enabled && Colors(lifetimeColor, lifetime.color, grey, out Gradients overLifetime))
            {
                lifetime.color = overLifetime;
                lifetimeColor.Keep(lifetime.color);
            }
            ParticleSystem.ColorBySpeedModule bySpeed = system.colorBySpeed;
            if (bySpeed.enabled && Colors(speedColor, bySpeed.color, grey, out Gradients overSpeed))
            {
                bySpeed.color = overSpeed;
                speedColor.Keep(bySpeed.color);
            }
            ParticleSystem.TrailModule trails = system.trails;
            if (trails.enabled) AdjustTrails(trails, tint, grey);
        }

        private void AdjustTrails(ParticleSystem.TrailModule trails, Color? tint, Color? grey)
        {
            if (Colors(trailLifetimeColor, trails.colorOverLifetime, trails.inheritParticleColor ? grey : tint, out Gradients overLifetime))
            {
                trails.colorOverLifetime = overLifetime;
                trailLifetimeColor.Keep(trails.colorOverLifetime);
            }
            if (!Colors(trailColor, trails.colorOverTrail, grey, out Gradients along)) return;
            trails.colorOverTrail = along;
            trailColor.Keep(trails.colorOverTrail);
        }

        private static bool Scales(TunedValue<Curve> value, Curve current, float factor, out Curve wanted)
        {
            wanted = EffectCurves.Scale(value.Original(current), factor);
            return value.NeedsWrite(current, wanted);
        }

        private static bool Colors(TunedValue<Gradients> value, Gradients current, Color? tint, out Gradients wanted)
        {
            wanted = value.Original(current);
            if (tint is Color color) wanted = EffectColors.Tint(wanted, color);
            return value.NeedsWrite(current, wanted);
        }

        private static TunedValue<Curve> NewCurve() => new TunedValue<Curve>(EffectCurves.Same);

        private static TunedValue<Gradients> NewColors() => new TunedValue<Gradients>(EffectColors.Same, EffectColors.Copy);
    }
}
