// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class LavaPlayerRecipe : IRecipe
    {
        private static readonly Color Lava = new Color(1f, 0.5f, 0.14f);
        private static readonly Color Smoke = new Color(0.24f, 0.2f, 0.19f, 0.2f);
        private static readonly Color Light = new Color(1f, 0.5f, 0.2f);

        private EffectFlow drops;
        private EffectFlow embers;
        private EffectFlow smoke;
        private EffectFlow glow;

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            for (int i = drops.Take(15f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.LavaDrops)?.Emit(PlayerBody.Surface(cue), EffectDice.Inside() * 0.35f, EffectDice.Between(0.02f, 0.05f) * cue.Scale, EffectDice.Between(0.6f, 1.1f), Lava);
            for (int i = embers.Take(15f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.LavaEmbers)?.Emit(PlayerBody.Surface(cue), new Vector3(0f, 0.35f, 0f) + EffectDice.Inside() * 0.3f, 0.018f * cue.Scale, EffectDice.Between(0.6f, 1.6f), Lava);
            for (int i = smoke.Take(5f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.TaggedSmoke)?.Emit(PlayerBody.Surface(cue), new Vector3(0f, 0.3f, 0f), 0.17f * cue.Scale, EffectDice.Between(0.9f, 1.6f), Smoke);
            if (!scene.CastsLight) return;
            for (int i = glow.Take(4f * deltaTime); i > 0; i--)
                scene.Layer(LayerId.TaggedGlow)?.Emit(cue.Place, Vector3.zero, 2.8f * cue.Scale, 0.5f, Light * EffectDice.Between(0.6f, 0.8f));
        }
    }
}
