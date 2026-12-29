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
            VRRig? wearer = effect.GetComponentInParent<VRRig>(true);
            if (wearer != null) return IsTagParticle(wearer, effect) || EffectNames.Sort(Path(effect)) == EffectGroup.TaggedPlayers ? EffectGroup.TaggedPlayers : null;
            if (IsWornInReplay(effect.transform)) return null;
            foreach ((Type owner, EffectGroup? group) in Owners)
                if (effect.GetComponentInParent(owner, true) != null) return group;
            return EffectNames.Sort(Path(effect));
        }

        internal static StandIn PartOf(ParticleSystem system, EffectGroup group)
        {
            if (!system.TryGetComponent(out ParticleSystemRenderer renderer) || renderer.sharedMaterial == null) return StandIn.None;
            float width = system.main.startSize.constantMax * system.transform.lossyScale.x;
            return StandIns.Choose(group, Path(system), EffectPictures.IsPictured(renderer.sharedMaterial), renderer.renderMode == ParticleSystemRenderMode.Mesh, width);
        }

        internal static bool IsAsleep(Component effect)
        {
            if (effect.gameObject.activeInHierarchy) return false;
            foreach (Type owner in RememberStartingValues)
                if (effect.GetComponentInParent(owner, true) != null) return true;
            return false;
        }

        private static bool IsTagParticle(VRRig rig, Component effect) =>
            effect == rig.lavaParticleSystem || effect == rig.rockParticleSystem || effect == rig.iceParticleSystem || effect == rig.snowFlakeParticleSystem;

        private static bool IsWornInReplay(Transform effect)
        {
            if (ReplaySession.Player is not { } replay) return false;
            for (int i = 0; i < replay.Puppets.Count; i++)
                if (replay.Puppets[i].Body is Transform body && body != null && effect.IsChildOf(body)) return true;
            return false;
        }

        private static List<string> Path(Component effect)
        {
            var path = new List<string>();
            for (Transform? step = effect.transform; step != null; step = step.parent) path.Add(step.name);
            return path;
        }
    }
}
