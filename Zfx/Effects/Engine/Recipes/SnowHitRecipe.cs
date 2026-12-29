// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class SnowHitRecipe : IRecipe
    {
        private static readonly Color Snow = new Color(0.95f, 0.97f, 1f);
        private static readonly Color Mist = new Color(0.96f, 0.98f, 1f, 0.72f);

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            float reach = Mathf.Sqrt(cue.Scale);
            for (int i = EffectDice.Count(10f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.SnowMist)?.Emit(cue.Place + EffectDice.Inside() * 0.03f * cue.Scale, EffectDice.Around(cue.Normal, 1.1f) * EffectDice.Between(0.3f, 2.4f) * reach, EffectDice.Between(0.2f, 0.42f) * cue.Scale, EffectDice.Between(0.6f, 1.3f), Mist);
            for (int i = EffectDice.Count(24f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.SnowClumps)?.Emit(cue.Place + EffectDice.Inside() * 0.03f * cue.Scale, EffectDice.Around(cue.Normal, 0.95f) * EffectDice.Between(0.8f, 3f) * reach, new Vector2(EffectDice.Between(0.5f, 1.2f), EffectDice.Between(0.5f, 1.2f)) * Mathf.Lerp(0.012f, 0.05f, EffectDice.Share() * EffectDice.Share()) * cue.Scale, EffectDice.Between(0.6f, 1.1f), Snow);
            for (int i = EffectDice.Count(46f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.SnowGrit)?.Emit(cue.Place, EffectDice.Around(cue.Normal, 1f) * EffectDice.Between(0.8f, 4.2f) * reach, EffectDice.Between(0.006f, 0.014f) * cue.Scale, EffectDice.Between(0.5f, 1.4f), Snow);
        }
    }
}
