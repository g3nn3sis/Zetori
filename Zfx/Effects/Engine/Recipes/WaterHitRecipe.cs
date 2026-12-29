// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class WaterHitRecipe : IRecipe
    {
        private static readonly Color Water = new Color(0.72f, 0.86f, 0.92f);
        private static readonly Color Mist = new Color(0.9f, 0.96f, 1f, 0.24f);

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            float reach = Mathf.Sqrt(cue.Scale);
            for (int i = EffectDice.Count(60f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.BurstDrops)?.Emit(cue.Place + EffectDice.Inside() * 0.05f * cue.Scale, EffectDice.Around(cue.Normal, 1.1f) * EffectDice.Between(0.8f, 4f) * reach, Mathf.Lerp(0.008f, 0.034f, EffectDice.Share() * EffectDice.Share()) * cue.Scale, EffectDice.Between(0.5f, 1f), Water);
            for (int i = EffectDice.Count(5f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.BurstMist)?.Emit(cue.Place, EffectDice.Around(cue.Normal, 1f) * EffectDice.Between(0.4f, 1.6f) * reach, 0.26f * cue.Scale, EffectDice.Between(0.5f, 0.9f), Mist);
        }
    }
}
