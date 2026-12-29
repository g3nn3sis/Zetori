// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class SplashRecipe : IRecipe
    {
        private const float CrownLife = 1.12f;
        private const float SeaShare = 0.45f;

        private static readonly Color Clear = new Color(0.78f, 0.9f, 0.95f);

        private readonly bool big;

        internal SplashRecipe(bool big) => this.big = big;

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            float size = cue.Scale * (big ? 2.2f : 0.95f) * cue.Growth;
            float reach = Mathf.Sqrt(size);
            Color water = Color.Lerp(Clear, cue.Color, SeaShare);
            scene.Layer(LayerId.WaterCrown)?.Emit(cue.Place, Vector3.up * EffectLayer.Aim, size, CrownLife * Mathf.Max(0.6f, reach), water);
            for (int i = EffectDice.Count((big ? 26f : 7f) * cue.Amount); i > 0; i--)
            {
                Vector3 outward = EffectDice.Ring();
                Vector3 velocity = new Vector3(0f, EffectDice.Between(2f, 3.6f), 0f) + outward * EffectDice.Between(0.7f, 1.7f);
                scene.Layer(LayerId.WaterDrops)?.Emit(cue.Place + outward * size * 0.14f, velocity * reach, EffectDice.Between(0.008f, 0.02f) * Mathf.Max(0.6f, size), EffectDice.Between(0.6f, 0.9f) * Mathf.Max(0.6f, reach), water);
            }
        }
    }
}
