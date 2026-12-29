// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Fire
{
    internal sealed class FireSeat : IDisposable
    {
        private const float GlowLife = 0.3f;
        private const float GlowRate = 7f;
        private const float LargeEmberRate = 3.2f;
        private const float SmallEmberRate = 0.7f;
        private const float CrackleRate = 0.35f;
        private const float HazeLife = 1.6f;
        private const float QuickPace = 5f;
        private const float LargeWidth = 0.78f;
        private const float SmallWidth = 0.55f;
        private const float BreathShare = 0.14f;
        private const float LampReach = 10.5f;
        private const float LeastLampReach = 3.5f;
        private const float MostLampReach = 12f;
        private const float LampSize = 0.95f;
        private const float LampHeight = 0.95f;

        private static readonly Color Ember = new Color(1f, 0.66f, 0.26f);
        private static readonly Vector3 Lamp = new Vector3(5.4f, 2.6f, 0.85f);
        private static readonly Color Light = new Color(1f, 0.66f, 0.34f);

        private readonly bool large;
        private readonly FireLife life;
        private readonly float phase = EffectDice.Between(0f, 100f);
        private EffectScene? home;
        private FireBody? body;
        private EffectFlow glow;
        private EffectFlow embers;
        private EffectFlow crackles;
        private EffectFlow haze;
        private float clock;

        internal FireSeat(bool large)
        {
            this.large = large;
            life = new FireLife(large ? 1f : QuickPace);
        }

        internal void Burn(EffectScene scene, in EffectCue cue, bool lit, float deltaTime)
        {
            EffectTuning tuning = scene.TuningOf(EffectGroup.Fire);
            life.Step(lit, deltaTime * tuning.Speed);
            if (Body(scene) is not { } fire) return;
            if (life.IsCold)
            {
                fire.Rest();
                return;
            }
            clock += deltaTime * tuning.Speed;
            float breath = 1f + BreathShare * (Mathf.PerlinNoise(phase, clock * 0.9f) - 0.5f) * 2f;
            var breathing = new EffectCue(cue.Place, cue.Normal, cue.Scale * breath, cue.Amount, cue.Color);
            Color? tint = tuning.Color is (float red, float green, float blue) ? new Color(red, green, blue) : null;
            fire.Show(breathing, life, tuning.Brightness, tuning.Speed, tint, scene.ToLocal(scene.Viewer), scene.Detail);
            scene.ReportBody();
            Decorate(scene, cue, deltaTime);
        }

        internal void Hide() => body?.Rest();

        public void Dispose()
        {
            if (body != null) home?.Remove(body);
            body = null;
        }

        private FireBody? Body(EffectScene scene)
        {
            if (body != null) return body;
            if (FireMaterials.Shared is not { } materials) return null;
            home = scene;
            return body = scene.AddFire(materials, large ? LargeWidth : SmallWidth, large);
        }

        private void Decorate(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            float height = cue.Scale;
            float strength = Mathf.Max(life.Flame, life.Coals * 0.25f);
            float flicker = 0.78f + 0.44f * Mathf.PerlinNoise(phase, clock * 3.4f);
            scene.Shine(cue.Place + new Vector3(0f, height * LampHeight, 0f), Mathf.Clamp(height * LampReach, LeastLampReach, MostLampReach), EffectLight.OfFire(Lamp) * (strength * flicker * Mathf.Clamp(height, 0.2f, 1.3f)), height * LampSize);
            if (scene.CastsLight)
                for (int i = glow.Take(GlowRate * deltaTime); i > 0; i--)
                    scene.Layer(LayerId.FireGlow)?.Emit(cue.Place + new Vector3(0f, height * 0.4f, 0f), Vector3.zero, height * 8f, GlowLife, Light * (strength * EffectDice.Between(0.72f, 1f)));
            for (int i = embers.Take((large ? LargeEmberRate : SmallEmberRate) * strength * cue.Amount * deltaTime); i > 0; i--) Spit(scene, cue, 1f);
            if (!large) return;
            for (int i = crackles.Take(CrackleRate * strength * cue.Amount * deltaTime); i > 0; i--)
                for (int spark = EffectDice.Count(EffectDice.Between(5f, 12f)); spark > 0; spark--) Spit(scene, cue, 1.7f);
            for (int i = haze.Take(life.Flame * deltaTime / HazeLife * 2f); i > 0; i--)
                scene.Layer(LayerId.FireHaze)?.Emit(cue.Place + new Vector3(0f, height * 1.05f, 0f), new Vector3(0f, height * 0.25f, 0f), height * 1.1f, HazeLife, Color.white);
        }

        private static void Spit(EffectScene scene, in EffectCue cue, float force)
        {
            float reach = Mathf.Sqrt(cue.Scale);
            Vector3 at = cue.Place + EffectDice.Ring() * cue.Scale * 0.14f + new Vector3(0f, cue.Scale * EffectDice.Between(0.05f, 0.35f), 0f);
            Vector3 velocity = new Vector3(0f, EffectDice.Between(0.7f, 1.6f), 0f) + EffectDice.Inside() * 0.45f;
            scene.Layer(LayerId.FireEmbers)?.Emit(at, velocity * (reach * force), EffectDice.Between(0.009f, 0.018f) * reach, EffectDice.Between(0.9f, 2.6f), Ember);
        }
    }
}
