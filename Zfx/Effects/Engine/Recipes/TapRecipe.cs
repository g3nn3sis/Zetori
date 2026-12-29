// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class TapRecipe : IRecipe
    {
        private const float DustShare = 0.5f;
        private const float LeastScale = 0.35f;

        private static readonly Color Dust = new Color(0.72f, 0.66f, 0.58f);

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            float size = Mathf.Max(LeastScale, cue.Scale);
            Color dust = Color.Lerp(cue.Color, Dust, DustShare);
            dust.a = 0.3f;
            for (int i = EffectDice.Count(5f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.TapDust)?.Emit(cue.Place + EffectDice.Inside() * 0.03f, EffectDice.Around(cue.Normal, 1.4f) * EffectDice.Between(0.3f, 0.95f) * size, EffectDice.Between(0.08f, 0.15f) * size, EffectDice.Between(0.5f, 1f), dust);
            for (int i = EffectDice.Count(7f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.TapGrit)?.Emit(cue.Place, EffectDice.Around(cue.Normal, 0.9f) * EffectDice.Between(0.5f, 1.5f) * size, EffectDice.Between(0.003f, 0.009f) * size, EffectDice.Between(0.3f, 0.6f), cue.Color);
        }
    }
}
