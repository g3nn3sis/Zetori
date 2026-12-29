// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class FireRecipe : IRecipe
    {
        private const float FlameLife = 1.9f;
        private const float FlameRate = 1.6f;
        private const float GlowLife = 0.5f;
        private const float GlowRate = 4f;
        private const float SmokeLife = 3.4f;
        private const float HazeLife = 1.3f;

        private static readonly Color Flame = new Color(1f, 0.7f, 0.33f);
        private static readonly Color Ember = new Color(1f, 0.66f, 0.26f);
        private static readonly Color Smoke = new Color(0.34f, 0.32f, 0.31f, 0.2f);
        private static readonly Color Light = new Color(1f, 0.66f, 0.34f);

        private readonly bool large;
        private EffectFlow flames;
        private EffectFlow embers;
        private EffectFlow smoke;
        private EffectFlow haze;
        private EffectFlow glow;

        internal FireRecipe(bool large) => this.large = large;

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            float height = cue.Scale;
            float steady = Mathf.Clamp(cue.Amount, 0.6f, 1.6f);
            for (int i = flames.Take(FlameRate * (large ? 2f : 1f) * steady * deltaTime); i > 0; i--) Burn(scene, cue.Place, height);
            for (int i = embers.Take((large ? 7f : 1.6f) * cue.Amount * deltaTime); i > 0; i--) Spit(scene, cue.Place, height);
            for (int i = smoke.Take((large ? 3f : 0.9f) * cue.Amount * deltaTime); i > 0; i--) Fume(scene, cue.Place, height);
            if (large)
                for (int i = haze.Take(3f * cue.Amount * deltaTime); i > 0; i--)
                    scene.Layer(LayerId.FireHaze)?.Emit(cue.Place + new Vector3(0f, height * EffectDice.Between(0.8f, 1.1f), 0f), new Vector3(0f, height * 0.6f, 0f), height * 0.9f, HazeLife, Color.white);
            if (!scene.CastsLight) return;
            for (int i = glow.Take(GlowRate * deltaTime); i > 0; i--)
                scene.Layer(LayerId.FireGlow)?.Emit(cue.Place + EffectDice.Inside() * height * 0.06f + new Vector3(0f, height * 0.45f, 0f), Vector3.zero, height * 9f, GlowLife, Light * EffectDice.Between(0.75f, 1f));
        }

        private void Burn(EffectScene scene, Vector3 place, float height)
        {
            float aside = large ? EffectDice.Share() : 0f;
            float tall = height * Mathf.Lerp(1.3f, 0.7f, aside) * EffectDice.Between(0.88f, 1.12f);
            Vector3 at = place + EffectDice.Ring() * height * 0.22f * aside + new Vector3(0f, tall * 0.44f, 0f);
            scene.Layer(LayerId.Flames)?.Emit(at, Vector3.zero, new Vector2(tall * 0.55f, tall), FlameLife * EffectDice.Between(0.85f, 1.15f), Flame);
        }

        private static void Spit(EffectScene scene, Vector3 place, float height)
        {
            Vector3 at = place + EffectDice.Ring() * height * 0.16f + new Vector3(0f, height * EffectDice.Between(0.1f, 0.5f), 0f);
            Vector3 velocity = new Vector3(0f, EffectDice.Between(0.5f, 1.3f), 0f) + EffectDice.Inside() * 0.35f;
            scene.Layer(LayerId.FireEmbers)?.Emit(at, velocity * Mathf.Sqrt(height), 0.022f * Mathf.Sqrt(height), EffectDice.Between(0.9f, 2.4f), Ember);
        }

        private static void Fume(EffectScene scene, Vector3 place, float height)
        {
            Vector3 at = place + EffectDice.Inside() * height * 0.1f + new Vector3(0f, height * 0.95f, 0f);
            Vector3 velocity = new Vector3(0f, EffectDice.Between(0.35f, 0.55f), 0f) + EffectDice.Inside() * 0.06f;
            scene.Layer(LayerId.FireSmoke)?.Emit(at, velocity * Mathf.Sqrt(height), height * EffectDice.Between(0.5f, 0.7f), SmokeLife * EffectDice.Between(0.8f, 1.2f), Smoke);
        }
    }
}
