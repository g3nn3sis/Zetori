// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Effects;
using Zetori.Zfx.Effects.Engine;
using Zetori.Zfx.Effects.Engine.Drawing;
using Zetori.Zfx.Effects.Engine.Fire;
using Zetori.Zfx.Effects.Tuning;

namespace Zetori.Previews.Effects
{
    internal sealed class CloneFlames
    {
        private sealed class Tongue
        {
            private readonly Transform flame;
            private readonly Vector3 size;
            private readonly float range;
            private readonly float pace;
            private readonly float seed;
            private readonly EffectSurface? surface;
            private readonly Renderer? renderer;
            private float angle;

            internal Tongue(Transform flame, float range, float pace, float seed)
            {
                this.flame = flame;
                this.range = range;
                this.pace = pace;
                this.seed = seed;
                size = flame.localScale;
                if (!flame.TryGetComponent(out Renderer drawn)) return;
                renderer = drawn;
                surface = new EffectSurface(drawn);
            }

            internal Bounds? Reach => renderer != null ? renderer.bounds : (Bounds?)null;

            internal void Use(in EffectTuning tuning, bool replaced)
            {
                flame.localScale = size * tuning.Size;
                if (renderer != null) renderer.enabled = tuning.Shown && !replaced;
                surface?.Adjust(tuning, EffectColors.Of(tuning), true);
            }

            internal void Step(float deltaTime, float speed)
            {
                angle += deltaTime * Mathf.PerlinNoise(seed + Time.unscaledTime * 0.5f, 0f);
                flame.localEulerAngles = new Vector3(range * Mathf.Sin(angle * pace * speed), 0f, 0f);
            }
        }

        private readonly Tongue[] tongues;
        private readonly FireSeat burning = new FireSeat(true);
        private EffectTuning tuned = EffectTuning.Plain;
        private bool replaced;
        private float speed = 1f;

        internal CloneFlames(Campfire fire)
        {
            tongues = new[]
            {
                (Flame: fire.baseFire, Range: fire.bottomRange, Pace: fire.baseMultiplier),
                (Flame: fire.middleFire, Range: fire.middleRange, Pace: fire.middleMultiplier),
                (Flame: fire.topFire, Range: fire.topRange, Pace: fire.topMultiplier)
            }.Where(part => part.Flame != null).Select((part, index) => new Tongue(part.Flame, part.Range, part.Pace, index * 40f)).ToArray();
        }

        internal void Use(in EffectTuning tuning)
        {
            speed = tuning.Speed;
            tuned = tuning;
            replaced = tuning.Realistic && EffectMaterials.Available;
            foreach (Tongue tongue in tongues) tongue.Use(tuning, replaced);
        }

        internal void Step(EffectScene scene, float deltaTime)
        {
            if (replaced)
            {
                if (tuned.Shown) Burn(scene, deltaTime);
                else burning.Hide();
                return;
            }
            foreach (Tongue tongue in tongues) tongue.Step(deltaTime, speed);
        }

        private void Burn(EffectScene scene, float deltaTime)
        {
            var bounds = new Bounds();
            bool any = false;
            foreach (Tongue tongue in tongues)
            {
                if (tongue.Reach is not { } reach) continue;
                if (any) bounds.Encapsulate(reach);
                else bounds = reach;
                any = true;
            }
            if (!any) return;
            float height = Mathf.Max(bounds.size.x, bounds.size.y) / Mathf.Max(1e-4f, scene.WorldScale);
            Vector3 seat = scene.ToLocal(new Vector3(bounds.center.x, bounds.min.y, bounds.center.z));
            burning.Burn(scene, new EffectCue(seat, Vector3.up, height, tuned.Amount, Color.white), true, deltaTime);
        }
    }
}
