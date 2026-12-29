// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Effects.Engine.Fire;
using Zetori.Zfx.Effects.Engine.Recipes;

namespace Zetori.Zfx.Effects.Engine
{
    internal sealed class ParticleFollower : Follower
    {
        private const float NearReach = 30f;
        private const float FireReach = 55f;
        private const float FlameHeightShare = 6f;
        private const float LeastFlame = 0.16f;
        private const float MostFlame = 0.9f;

        private readonly ParticleSystem system;
        private readonly IRecipe? recipe;
        private readonly FireSeat? fire;
        private float lastTime = float.MaxValue;
        private bool played;

        internal ParticleFollower(ParticleSystem system, StandIn part, EffectGroup group) : base(system, part, group)
        {
            this.system = system;
            if (part == StandIn.Flames) fire = new FireSeat(false);
            else recipe = RecipeBook.For(part);
        }

        internal override void OnWake()
        {
            lastTime = float.MaxValue;
            played = false;
        }

        internal override void OnStop()
        {
            fire?.Dispose();
            (recipe as IDisposable)?.Dispose();
        }

        internal override void Step(EffectScene scene, float deltaTime)
        {
            if (fire != null) Burn(scene, fire, deltaTime);
            else if (StandIns.IsSteady(Part)) Keep(scene, deltaTime);
            else Watch(scene);
        }

        private void Keep(EffectScene scene, float deltaTime)
        {
            if (!system.isEmitting)
            {
                (recipe as IDisposable)?.Dispose();
                return;
            }
            Transform place = system.transform;
            if (TryCue(scene, Group, place.position, Vector3.up, NearReach, place.lossyScale.x, Color.white, out EffectCue cue)) recipe!.Run(scene, cue, deltaTime);
            else (recipe as IDisposable)?.Dispose();
        }

        private void Burn(EffectScene scene, FireSeat burning, float deltaTime)
        {
            Transform place = system.transform;
            float height = Mathf.Clamp(system.main.startSize.constantMax * FlameHeightShare, LeastFlame, MostFlame) * place.lossyScale.x;
            if (TryCue(scene, Group, place.position, Vector3.up, FireReach, height, Color.white, out EffectCue cue)) burning.Burn(scene, cue, system.isEmitting, deltaTime);
            else burning.Hide();
        }

        private void Watch(EffectScene scene)
        {
            float time = system.time;
            bool restarted = time < lastTime;
            lastTime = time;
            if (system.particleCount == 0)
            {
                played = false;
                return;
            }
            if (played && !restarted) return;
            played = true;
            Transform place = system.transform;
            if (TryCue(scene, Group, place.position, place.up, NearReach, place.lossyScale.x, ColorOf(), out EffectCue cue)) recipe!.Run(scene, cue.Seen(Vector3.Distance(scene.Viewer, place.position)), 0f);
        }

        private Color ColorOf()
        {
            ParticleSystem.ColorBySpeedModule bySpeed = system.colorBySpeed;
            Color color = system.main.startColor.Evaluate(0.5f, 0.5f);
            if (bySpeed.enabled) color *= bySpeed.color.Evaluate(0.5f, 0.5f);
            color.a = 1f;
            return color;
        }
    }
}
