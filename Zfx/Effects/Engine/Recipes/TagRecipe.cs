// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class TagRecipe : IRecipe
    {
        private const float FlashLife = 0.6f;
        private const float ShockLife = 0.45f;

        private static readonly Color Smoke = new Color(0.85f, 0.84f, 0.82f, 0.16f);

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            scene.Layer(LayerId.TagShock)?.Emit(cue.Place, Vector3.zero, 2.1f * cue.Scale, ShockLife, Color.white);
            scene.Layer(LayerId.TagFlash)?.Emit(cue.Place, Vector3.zero, 1.7f * cue.Scale, FlashLife, cue.Color);
            for (int i = EffectDice.Count(34f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.TagSparks)?.Emit(cue.Place, EffectDice.Direction() * EffectDice.Between(2.2f, 6f), EffectDice.Between(0.012f, 0.024f) * cue.Scale, EffectDice.Between(0.35f, 0.95f), cue.Color);
            scene.Layer(LayerId.TagSmoke)?.Emit(cue.Place, new Vector3(0f, 0.15f, 0f), 0.75f * cue.Scale, 1.3f, Smoke);
            if (scene.Flashes) scene.Layer(LayerId.TagGlow)?.Emit(cue.Place, Vector3.zero, 5f * cue.Scale, 0.4f, cue.Color);
        }
    }
}
