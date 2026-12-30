// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class LavaPlayerRecipe : IRecipe
    {
        private const float HazeLife = 1.2f;
        private const float EmberRate = 28f;

        private static readonly Color Lava = new Color(1f, 0.5f, 0.14f);
        private static readonly Color Smoke = new Color(0.2f, 0.17f, 0.16f, 0.3f);
        private static readonly Color Light = new Color(1f, 0.5f, 0.2f);

        private EffectFlow drops;
        private EffectFlow embers;
        private EffectFlow smoke;
        private EffectFlow haze;
        private EffectFlow glow;

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            for (int i = haze.Take(1.8f * deltaTime); i > 0; i--)
                scene.Layer(LayerId.TaggedHaze)?.Emit(cue.Place + new Vector3(0f, 0.35f, 0f) * cue.Scale, new Vector3(0f, 0.3f, 0f), 1.05f * cue.Scale, HazeLife, Color.white);
            for (int i = smoke.Take(3f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.TaggedSmoke)?.Emit(cue.Place + new Vector3(0f, 0.45f, 0f) * cue.Scale, new Vector3(0f, 0.4f, 0f), 0.42f * cue.Scale, EffectDice.Between(1.3f, 1.9f), Smoke);
            for (int i = drops.Take(5f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.LavaDrops)?.Emit(PlayerBody.Surface(cue), EffectDice.Inside() * 0.2f, new Vector2(1f, 1.5f) * EffectDice.Between(0.02f, 0.042f) * cue.Scale, EffectDice.Between(0.7f, 1.1f), Lava);
            for (int i = embers.Take(EmberRate * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.LavaEmbers)?.Emit(PlayerBody.Surface(cue), new Vector3(0f, EffectDice.Between(0.45f, 1.1f), 0f) + EffectDice.Inside() * 0.35f, EffectDice.Between(0.012f, 0.027f) * cue.Scale, EffectDice.Between(0.8f, 2f), Lava);
            if (!scene.CastsLight) return;
            for (int i = glow.Take(7f * deltaTime); i > 0; i--)
                scene.Layer(LayerId.TaggedGlow)?.Emit(cue.Place, Vector3.zero, 3f * cue.Scale, 0.3f, Light * EffectDice.Between(0.6f, 0.75f));
        }
    }
}
