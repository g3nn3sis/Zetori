// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class StonePlayerRecipe : IRecipe
    {
        private static readonly Color Stone = new Color(0.72f, 0.69f, 0.66f);
        private static readonly Color Dust = new Color(0.62f, 0.59f, 0.55f, 0.36f);

        private EffectFlow chips;
        private EffectFlow dust;

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            for (int i = dust.Take(2.2f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.TaggedSmoke)?.Emit(cue.Place + (EffectDice.Ring() * 0.1f + new Vector3(0f, -0.1f, 0f)) * cue.Scale, new Vector3(0f, -0.15f, 0f), 0.38f * cue.Scale, EffectDice.Between(1.1f, 1.7f), Dust);
            for (int i = chips.Take(8f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.StoneChips)?.Emit(PlayerBody.Surface(cue), EffectDice.Inside() * 0.35f, EffectDice.Between(0.018f, 0.05f) * cue.Scale, EffectDice.Between(0.6f, 1f), Stone);
        }
    }
}
