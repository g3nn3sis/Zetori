// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class SplashRecipe : IRecipe
    {
        private const float CrownLife = 0.78f;
        private const float SeaShare = 0.45f;

        private static readonly Color Clear = new Color(0.78f, 0.9f, 0.95f);
        private static readonly Color Mist = new Color(0.92f, 0.97f, 1f, 0.2f);

        private readonly bool big;

        internal SplashRecipe(bool big) => this.big = big;

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            float size = cue.Scale * (big ? 1.25f : 0.55f);
            float reach = Mathf.Sqrt(size);
            Color water = Color.Lerp(Clear, cue.Color, SeaShare);
            scene.Layer(LayerId.WaterCrown)?.Emit(cue.Place + new Vector3(0f, size * 0.278f, 0f), Vector3.zero, size, CrownLife * Mathf.Max(0.6f, reach), water);
            for (int i = EffectDice.Count((big ? 46f : 14f) * cue.Amount); i > 0; i--)
            {
                Vector3 outward = EffectDice.Ring();
                Vector3 velocity = new Vector3(0f, EffectDice.Between(1.4f, 3.9f), 0f) + outward * EffectDice.Between(0.4f, 1.5f);
                scene.Layer(LayerId.WaterDrops)?.Emit(cue.Place + outward * size * 0.14f, velocity * reach, Mathf.Lerp(0.008f, 0.03f, EffectDice.Share() * EffectDice.Share()) * Mathf.Max(0.6f, size), EffectDice.Between(0.5f, 0.95f) * Mathf.Max(0.6f, reach), water);
            }
            for (int i = EffectDice.Count((big ? 5f : 1f) * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.WaterMist)?.Emit(cue.Place + EffectDice.Ring() * size * 0.15f, (new Vector3(0f, 1.3f, 0f) + EffectDice.Inside() * 0.7f) * reach, size * 0.42f, EffectDice.Between(0.6f, 1f), Mist);
        }
    }
}
