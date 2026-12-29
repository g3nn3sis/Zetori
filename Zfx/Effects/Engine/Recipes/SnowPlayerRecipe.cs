// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class SnowPlayerRecipe : IRecipe
    {
        private static readonly Color Snow = new Color(0.95f, 0.98f, 1f);
        private static readonly Color Mist = new Color(0.92f, 0.97f, 1f, 0.4f);

        private EffectFlow flakes;
        private EffectFlow mist;

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            for (int i = mist.Take(3f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.TaggedSmoke)?.Emit(cue.Place + EffectDice.Ring() * 0.1f * cue.Scale, new Vector3(0f, -0.15f, 0f) + EffectDice.Ring() * 0.15f, 0.44f * cue.Scale, EffectDice.Between(1.1f, 1.7f), Mist);
            for (int i = flakes.Take(34f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.TaggedFlakes)?.Emit(PlayerBody.Surface(cue), EffectDice.Inside() * 0.5f, EffectDice.Between(0.006f, 0.014f) * cue.Scale, EffectDice.Between(0.8f, 1.6f), Snow);
        }
    }
}
