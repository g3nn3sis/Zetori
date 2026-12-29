// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion.Swimming;
using GorillaTag;
using GorillaTag.Cosmetics;
using GorillaTag.Reactions;
using GorillaTagScripts.Builder;
using TagEffects;
using UnityEngine;
using Zetori.Replay;
using Zetori.Zfx.Effects.Engine;

namespace Zetori.Zfx.Effects.Tracking
{
    internal static class EffectSorter
    {
        private static readonly (Type Owner, EffectGroup? Group)[] Owners =
        {
            (typeof(TagEffectsLibrary), EffectGroup.Tags),
            (typeof(WaterSplashEffect), EffectGroup.Water),
            (typeof(UnderwaterParticleEffects), EffectGroup.Water),
            (typeof(SlingshotProjectile), EffectGroup.Throwables),
            (typeof(SlingshotProjectileTrail), EffectGroup.Throwables),
            (typeof(TransferrableObject), null),
            (typeof(HeadModel), null),
            (typeof(AddCollidersToParticleSystemTriggers), EffectGroup.Weather),
            (typeof(FireInstance), EffectGroup.Fire)
        };

        private static readonly Type[] RememberStartingValues =
        {
            typeof(VolcanoEffects), typeof(ParticleModifierCosmetic), typeof(VoiceLoudnessReactor), typeof(FeatherDusterHoldable), typeof(HeartRingCosmetic),
            typeof(DrillFX), typeof(ShakeReaction), typeof(BuilderScaleParticles), typeof(SlingshotProjectileTrail)
        };

        internal static EffectGroup? Sort(Component effect)
        {
            var home = new EffectHome(effect);
            if (home.Find(typeof(VRRig)) is VRRig wearer) return IsTagParticle(wearer, effect) || EffectNames.Sort(home.Path) == EffectGroup.TaggedPlayers ? EffectGroup.TaggedPlayers : null;
            if (IsWornInReplay(home)) return null;
            foreach ((Type owner, EffectGroup? group) in Owners)
                if (home.Has(owner)) return group;
            return EffectNames.Sort(home.Path);
        }

        internal static StandIn PartOf(ParticleSystem system, EffectGroup group)
        {
            if (!system.TryGetComponent(out ParticleSystemRenderer renderer) || renderer.sharedMaterial == null) return StandIn.None;
            float width = system.main.startSize.constantMax * system.transform.lossyScale.x;
            return StandIns.Choose(group, new EffectHome(system).Path, EffectPictures.IsPictured(renderer.sharedMaterial), renderer.renderMode == ParticleSystemRenderMode.Mesh, width);
        }

        internal static bool IsAsleep(Component effect)
        {
            if (effect.gameObject.activeInHierarchy) return false;
            var home = new EffectHome(effect);
            foreach (Type owner in RememberStartingValues)
                if (home.Has(owner)) return true;
            return false;
        }

        private static bool IsTagParticle(VRRig rig, Component effect) =>
            effect == rig.lavaParticleSystem || effect == rig.rockParticleSystem || effect == rig.iceParticleSystem || effect == rig.snowFlakeParticleSystem;

        private static bool IsWornInReplay(EffectHome home)
        {
            if (ReplaySession.Player is not { } replay) return false;
            for (int i = 0; i < replay.Puppets.Count; i++)
                if (replay.Puppets[i].Body is Transform body && body != null && home.IsUnder(body)) return true;
            return false;
        }
    }
}
