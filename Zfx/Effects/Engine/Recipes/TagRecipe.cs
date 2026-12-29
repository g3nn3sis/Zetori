// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class TagRecipe : IRecipe
    {
        private static readonly Color Smoke = new Color(0.8f, 0.8f, 0.82f, 0.22f);

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            for (int i = EffectDice.Count(54f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.TagSparks)?.Emit(cue.Place + EffectDice.Inside() * 0.04f, EffectDice.Direction() * EffectDice.Between(0.8f, 5.5f), EffectDice.Between(0.014f, 0.03f) * cue.Scale, EffectDice.Between(0.25f, 0.8f), cue.Color);
            for (int i = EffectDice.Count(3f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.TagSmoke)?.Emit(cue.Place, EffectDice.Direction() * 0.6f, 0.24f * cue.Scale, EffectDice.Between(0.6f, 1f), Smoke);
            if (scene.Flashes) scene.Layer(LayerId.TagGlow)?.Emit(cue.Place, Vector3.zero, 4.5f * cue.Scale, 0.28f, cue.Color);
        }
    }
}
