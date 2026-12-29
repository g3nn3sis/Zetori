// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class LavaHitRecipe : IRecipe
    {
        private static readonly Color Lava = new Color(1f, 0.5f, 0.14f);
        private static readonly Color Light = new Color(1f, 0.5f, 0.2f);

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            float reach = Mathf.Sqrt(cue.Scale);
            for (int i = EffectDice.Count(16f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.ThrownLava)?.Emit(cue.Place, EffectDice.Around(cue.Normal, 0.9f) * EffectDice.Between(1f, 3.2f) * reach, EffectDice.Between(0.015f, 0.06f) * cue.Scale, EffectDice.Between(0.8f, 1.5f), Lava);
            for (int i = EffectDice.Count(26f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.ThrownEmbers)?.Emit(cue.Place, EffectDice.Around(cue.Normal, 1f) * EffectDice.Between(0.8f, 3.4f) * reach, 0.02f * cue.Scale, EffectDice.Between(0.5f, 1.4f), Lava);
            if (scene.Flashes) scene.Layer(LayerId.ThrownGlow)?.Emit(cue.Place + cue.Normal * 0.1f, Vector3.zero, 3.4f * cue.Scale, 0.8f, Light);
        }
    }
}
