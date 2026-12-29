// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class IcePlayerRecipe : IRecipe
    {
        private static readonly Color Ice = new Color(0.86f, 0.95f, 1f);
        private static readonly Color Frost = new Color(0.86f, 0.94f, 1f, 0.22f);

        private EffectFlow shards;
        private EffectFlow frost;

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            for (int i = shards.Take(10f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.IceShards)?.Emit(PlayerBody.Surface(cue), EffectDice.Inside() * 0.35f, EffectDice.Between(0.025f, 0.06f) * cue.Scale, EffectDice.Between(0.6f, 1f), Ice);
            for (int i = frost.Take(5f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.TaggedSmoke)?.Emit(PlayerBody.Surface(cue), new Vector3(0f, -0.35f, 0f), 0.18f * cue.Scale, EffectDice.Between(0.9f, 1.5f), Frost);
        }
    }
}
