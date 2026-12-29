// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class StonePlayerRecipe : IRecipe
    {
        private static readonly Color Stone = new Color(0.72f, 0.69f, 0.66f);
        private static readonly Color Dust = new Color(0.62f, 0.59f, 0.55f, 0.2f);

        private EffectFlow chips;
        private EffectFlow dust;

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            for (int i = chips.Take(9f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.StoneChips)?.Emit(PlayerBody.Surface(cue), EffectDice.Inside() * 0.4f, EffectDice.Between(0.016f, 0.042f) * cue.Scale, EffectDice.Between(0.6f, 1f), Stone);
            for (int i = dust.Take(4f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.TaggedSmoke)?.Emit(PlayerBody.Surface(cue), new Vector3(0f, -0.15f, 0f), 0.13f * cue.Scale, EffectDice.Between(0.7f, 1.2f), Dust);
        }
    }
}
