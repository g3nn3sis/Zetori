// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Effects.Engine;
using Zetori.Zfx.Effects.Engine.Drawing;

namespace Zetori.Zfx.Effects.Tuning
{
    internal sealed class TunedParticles : TunedEffect
    {
        private readonly ParticleSystem system;
        private readonly ParticleSystemRenderer? renderer;
        private readonly ParticleTuner tuner;
        private readonly EffectVisibility? visibility;
        private readonly EffectSurface? surface;
        private readonly Func<EffectGroup, StandIn> choose;
        private readonly EffectScene scene;
        private StandIn part;
        private EffectGroup? chosenFor;
        private ParticleSkin? skin;
        private ParticleFollower? follower;

        internal TunedParticles(ParticleSystem system, EffectGroup group, bool asleep, Func<EffectGroup, StandIn> choose, EffectScene scene) : base(system, group, asleep)
        {
            this.system = system;
            this.choose = choose;
            this.scene = scene;
            tuner = new ParticleTuner(system);
            if (!system.TryGetComponent(out ParticleSystemRenderer drawn)) return;
            renderer = drawn;
            visibility = new EffectVisibility(drawn);
            surface = new EffectSurface(drawn);
        }

        internal override void OnAppeared()
        {
            if (follower != null) scene.Wake(follower);
        }

        protected override void Adjust(in EffectTuning tuning)
        {
            StandIn wanted = tuning.Realistic && EffectMaterials.Available ? Part() : StandIn.None;
            if (!StandIns.IsSkin(wanted) || !tuning.Shown || !Wear(tuning)) TakeOffSkin();
            if (skin != null)
            {
                tuner.Adjust(tuning.Enlarged(skin.Growth));
                surface?.Adjust(EffectTuning.Plain, Color.white, false);
            }
            else
            {
                bool replaced = wanted == StandIn.Hidden || StandIns.IsSteady(wanted) || StandIns.IsBurst(wanted);
                EffectTuning own = replaced ? EffectTuning.Plain : tuning;
                tuner.Adjust(own);
                surface?.Adjust(own, Color.white, false);
                Replace(replaced && wanted != StandIn.Hidden);
                visibility?.Show(tuning.Shown && !replaced);
                return;
            }
            Replace(false);
            visibility?.Show(true);
        }

        private StandIn Part()
        {
            if (chosenFor == Group) return part;
            Replace(false);
            TakeOffSkin();
            follower = null;
            chosenFor = Group;
            return part = choose(Group);
        }

        private bool Wear(in EffectTuning tuning)
        {
            if (renderer == null) return false;
            skin ??= new ParticleSkin(renderer, part, system.main.startSize.constantMax * system.transform.lossyScale.x);
            return skin.Wear(tuning.Brightness);
        }

        private void TakeOffSkin()
        {
            skin?.TakeOff();
            skin = null;
        }

        private void Replace(bool replaced)
        {
            if (replaced) scene.Follow(follower ??= new ParticleFollower(system, part, Group));
            else if (follower != null) scene.Release(follower);
        }
    }
}
