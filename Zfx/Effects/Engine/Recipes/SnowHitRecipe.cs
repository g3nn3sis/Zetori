// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class SnowHitRecipe : IRecipe
    {
        private const float Width = 1.5f;
        private const float BurstLife = 1.35f;
        private const float PatchWidth = 0.55f;
        private const float PatchLife = 7f;

        private static readonly Color Snow = new Color(0.96f, 0.98f, 1f);

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            float reach = Mathf.Sqrt(cue.Scale);
            scene.Layer(LayerId.SnowPatch)?.Emit(cue.Place, cue.Normal * EffectLayer.Aim, PatchWidth * cue.Scale, PatchLife, Snow);
            scene.Layer(LayerId.SnowBurst)?.Emit(cue.Place, cue.Normal * EffectLayer.Aim, Width * cue.Growth * cue.Scale, BurstLife, Snow);
            for (int i = EffectDice.Count(16f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.SnowClumps)?.Emit(cue.Place + cue.Normal * 0.02f, EffectDice.Around(cue.Normal, 0.95f) * EffectDice.Between(1.1f, 3.2f) * reach, new Vector2(EffectDice.Between(0.6f, 1.2f), EffectDice.Between(0.6f, 1.2f)) * EffectDice.Between(0.016f, 0.042f) * cue.Growth * cue.Scale, EffectDice.Between(0.6f, 1f), Snow);
        }
    }
}
