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
            scene.Layer(LayerId.TagShock)?.Emit(cue.Place, Vector3.zero, 2.9f * cue.Growth * cue.Scale, ShockLife, Color.white);
            scene.Layer(LayerId.TagFlash)?.Emit(cue.Place, Vector3.zero, 2.3f * cue.Growth * cue.Scale, FlashLife, cue.Color);
            for (int i = EffectDice.Count(60f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.TagSparks)?.Emit(cue.Place, EffectDice.Direction() * EffectDice.Between(2.4f, 7.5f) * Mathf.Sqrt(cue.Growth), EffectDice.Between(0.013f, 0.027f) * cue.Growth * cue.Scale, EffectDice.Between(0.35f, 0.95f), cue.Color);
            scene.Layer(LayerId.TagSmoke)?.Emit(cue.Place, new Vector3(0f, 0.15f, 0f), cue.Growth * cue.Scale, 1.5f, Smoke);
            scene.Flash(cue.Place, 9f * cue.Growth * cue.Scale, EffectLight.Of(EffectGroup.Tags, new Vector3(cue.Color.r, cue.Color.g, cue.Color.b) * 9f), 0.3f * cue.Scale, 0.7f);
            if (scene.Flashes) scene.Layer(LayerId.TagGlow)?.Emit(cue.Place, Vector3.zero, 5f * cue.Scale, 0.4f, cue.Color);
        }
    }
}
