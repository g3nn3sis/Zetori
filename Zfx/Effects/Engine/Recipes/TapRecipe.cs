// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Zfx.Effects.Engine.Ground;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class TapRecipe : IRecipe
    {
        private const float DustShare = 0.45f;
        private const float LeastScale = 0.4f;
        private const float Width = 0.7f;
        private const float Life = 1.1f;
        private const float PrintWidth = 0.36f;

        private static readonly Color Dust = new Color(0.72f, 0.66f, 0.58f);

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            float size = Mathf.Max(LeastScale, cue.Scale);
            if (SnowGround.Is(cue.Color.r, cue.Color.g, cue.Color.b) && scene.Layer(LayerId.SnowPrints) is { } prints)
                prints.Emit(cue.Place, cue.Normal * EffectLayer.Aim, PrintWidth, SnowGround.PrintSeconds(prints.Fullness), Color.white);
            Color dust = Color.Lerp(cue.Color, Dust, DustShare);
            dust.a = 0.66f;
            scene.Layer(LayerId.TapDust)?.Emit(cue.Place, cue.Normal * EffectLayer.Aim, Width * cue.Growth * size, Life, dust);
            for (int i = EffectDice.Count(7f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.TapGrit)?.Emit(cue.Place, EffectDice.Around(cue.Normal, 0.9f) * EffectDice.Between(0.5f, 1.4f) * size, EffectDice.Between(0.003f, 0.008f) * size, EffectDice.Between(0.3f, 0.6f), cue.Color);
        }
    }
}
