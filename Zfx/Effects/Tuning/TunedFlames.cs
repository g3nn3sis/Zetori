// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Effects.Engine;
using Zetori.Zfx.Effects.Engine.Drawing;

namespace Zetori.Zfx.Effects.Tuning
{
    internal sealed class TunedFlames : TunedEffect
    {
        private sealed class Tongue
        {
            private readonly Transform flame;
            private readonly EffectVisibility? visibility;
            private readonly EffectSurface? surface;
            private readonly TunedValue<Vector3> scale = new TunedValue<Vector3>((a, b) => a == b);

            internal Tongue(Transform flame)
            {
                this.flame = flame;
                if (!flame.TryGetComponent(out Renderer renderer)) return;
                visibility = new EffectVisibility(renderer);
                surface = new EffectSurface(renderer);
            }

            internal void Adjust(in EffectTuning tuning, bool replaced)
            {
                if (flame == null) return;
                visibility?.Show(tuning.Shown && !replaced);
                surface?.Adjust(tuning, EffectColors.Of(tuning), true);
                Vector3 size = scale.Original(flame.localScale) * tuning.Size;
                if (!scale.NeedsWrite(flame.localScale, size)) return;
                flame.localScale = size;
                scale.Keep(flame.localScale);
            }
        }

        private readonly Campfire fire;
        private readonly Tongue[] tongues;
        private readonly CampfireFollower follower;
        private readonly EffectScene scene;
        private readonly TunedValue<Vector3> flicker = new TunedValue<Vector3>((a, b) => a == b);

        internal TunedFlames(Campfire fire, EffectScene scene) : base(fire, EffectGroup.Fire, false)
        {
            this.fire = fire;
            this.scene = scene;
            follower = new CampfireFollower(fire);
            tongues = new[] { fire.baseFire, fire.middleFire, fire.topFire }.Where(flame => flame != null).Select(flame => new Tongue(flame)).ToArray();
        }

        protected override void Adjust(in EffectTuning tuning)
        {
            bool realistic = tuning.Realistic && EffectMaterials.Available;
            if (realistic) scene.Follow(follower);
            else scene.Release(follower);
            EffectTuning own = realistic ? EffectTuning.Plain : tuning;
            foreach (Tongue tongue in tongues) tongue.Adjust(own, realistic);
            var current = new Vector3(fire.baseMultiplier, fire.middleMultiplier, fire.topMultiplier);
            Vector3 pace = flicker.Original(current) * own.Speed;
            if (!flicker.NeedsWrite(current, pace)) return;
            fire.baseMultiplier = pace.x;
            fire.middleMultiplier = pace.y;
            fire.topMultiplier = pace.z;
            flicker.Keep(pace);
        }
    }
}
