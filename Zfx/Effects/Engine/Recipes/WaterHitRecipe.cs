// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class WaterHitRecipe : IRecipe
    {
        private const float Width = 1.75f;
        private const float BurstLife = 0.72f;
        private const float PatchWidth = 0.95f;
        private const float PatchLife = 8f;

        private static readonly Color Water = new Color(0.76f, 0.89f, 0.95f);

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            float reach = Mathf.Sqrt(cue.Scale);
            scene.Layer(LayerId.WetPatch)?.Emit(cue.Place, cue.Normal * EffectLayer.Aim, PatchWidth * cue.Scale, PatchLife, Water);
            scene.Layer(LayerId.WaterBurst)?.Emit(cue.Place + cue.Normal * 0.05f * cue.Scale, cue.Normal * EffectLayer.Aim, Width * cue.Growth * cue.Scale, BurstLife, Water);
            for (int i = EffectDice.Count(22f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.BurstDrops)?.Emit(cue.Place + EffectDice.Inside() * 0.05f * cue.Scale, EffectDice.Around(cue.Normal, 1.1f) * EffectDice.Between(1.4f, 4f) * reach, EffectDice.Between(0.009f, 0.024f) * cue.Growth * cue.Scale, EffectDice.Between(0.5f, 1f), Water);
        }
    }
}
