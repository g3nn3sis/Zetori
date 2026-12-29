// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Effects.Engine.Recipes;

namespace Zetori.Zfx.Effects.Engine
{
    internal sealed class SnowballFollower : Follower
    {
        private const float Reach = 28f;
        private const float LeastSpeed = 1.5f;

        private readonly SlingshotProjectile projectile;
        private readonly SnowTrailRecipe recipe = new SnowTrailRecipe();
        private Vector3 last;
        private bool moved;

        internal SnowballFollower(SlingshotProjectile projectile) : base(projectile, StandIn.SnowHit, EffectGroup.Throwables) => this.projectile = projectile;

        internal override void OnWake() => moved = false;

        internal override void Step(EffectScene scene, float deltaTime)
        {
            Transform place = projectile.transform;
            Vector3 at = place.position;
            Vector3 step = at - last;
            last = at;
            if (!moved || deltaTime <= 0f)
            {
                moved = true;
                return;
            }
            if (!projectile.IsLaunched || step.magnitude < LeastSpeed * deltaTime) return;
            if (TryCue(scene, Group, at, step.normalized, Reach, place.lossyScale.x, Color.white, out EffectCue cue)) recipe.Run(scene, cue, deltaTime);
        }
    }
}
