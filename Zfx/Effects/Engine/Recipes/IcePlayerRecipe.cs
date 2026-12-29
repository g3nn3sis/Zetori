// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class IcePlayerRecipe : IRecipe
    {
        private static readonly Color Ice = new Color(0.86f, 0.95f, 1f);
        private static readonly Color Frost = new Color(0.86f, 0.94f, 1f, 0.46f);

        private EffectFlow shards;
        private EffectFlow frost;

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            for (int i = frost.Take(3.5f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.TaggedSmoke)?.Emit(cue.Place + (EffectDice.Ring() * 0.1f + new Vector3(0f, -0.08f, 0f)) * cue.Scale, new Vector3(0f, -0.3f, 0f) + EffectDice.Ring() * 0.12f, 0.45f * cue.Scale, EffectDice.Between(1.2f, 1.8f), Frost);
            for (int i = shards.Take(8f * cue.Amount * deltaTime); i > 0; i--)
                scene.Layer(LayerId.IceShards)?.Emit(PlayerBody.Surface(cue), EffectDice.Inside() * 0.3f, EffectDice.Between(0.035f, 0.085f) * cue.Scale, EffectDice.Between(0.6f, 1f), Ice);
        }
    }
}
