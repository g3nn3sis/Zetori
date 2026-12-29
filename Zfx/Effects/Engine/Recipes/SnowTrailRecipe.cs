// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class SnowTrailRecipe : IRecipe
    {
        private static readonly Color Powder = new Color(0.94f, 0.97f, 1f, 0.28f);
        private static readonly Color Grit = new Color(0.95f, 0.97f, 1f, 0.9f);

        private EffectFlow powder;
        private EffectFlow grit;

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            for (int i = powder.Take(26f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.SnowMist)?.Emit(cue.Place + EffectDice.Inside() * 0.02f * cue.Scale, cue.Normal * 0.35f + EffectDice.Inside() * 0.1f, 0.075f * cue.Scale, EffectDice.Between(0.35f, 0.7f), Powder);
            for (int i = grit.Take(34f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.SnowGrit)?.Emit(cue.Place + EffectDice.Inside() * 0.05f * cue.Scale, cue.Normal * 0.8f + EffectDice.Inside() * 0.35f, 0.008f * cue.Scale, EffectDice.Between(0.4f, 0.9f), Grit);
        }
    }
}
