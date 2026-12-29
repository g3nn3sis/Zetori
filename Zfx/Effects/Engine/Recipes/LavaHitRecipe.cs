// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Recipes
{
    internal sealed class LavaHitRecipe : IRecipe
    {
        private const float Width = 1.6f;
        private const float BurstLife = 0.8f;
        private const float PatchWidth = 0.75f;
        private const float PatchLife = 6f;

        private static readonly Color Lava = new Color(1f, 0.5f, 0.14f);
        private static readonly Vector3 LampColor = new Vector3(5f, 1.7f, 0.35f);
        private static readonly Color Light = new Color(1f, 0.5f, 0.2f);

        public void Run(EffectScene scene, in EffectCue cue, float deltaTime)
        {
            float reach = Mathf.Sqrt(cue.Scale);
            scene.Layer(LayerId.ThrownPatch)?.Emit(cue.Place, cue.Normal * EffectLayer.Aim, PatchWidth * cue.Scale, PatchLife, Lava);
            scene.Layer(LayerId.ThrownLava)?.Emit(cue.Place + cue.Normal * 0.05f * cue.Scale, cue.Normal * EffectLayer.Aim, Width * cue.Growth * cue.Scale, BurstLife, Lava);
            for (int i = EffectDice.Count(26f * cue.Amount); i > 0; i--)
                scene.Layer(LayerId.ThrownEmbers)?.Emit(cue.Place, EffectDice.Around(cue.Normal, 1f) * EffectDice.Between(0.8f, 3f) * reach, 0.018f * cue.Growth * cue.Scale, EffectDice.Between(0.6f, 1.6f), Lava);
            scene.Flash(cue.Place + cue.Normal * 0.25f * cue.Scale, 6f * cue.Growth * cue.Scale, EffectLight.Of(EffectGroup.Throwables, LampColor), 0.25f * cue.Scale, 2.2f);
            if (scene.Flashes) scene.Layer(LayerId.ThrownGlow)?.Emit(cue.Place + cue.Normal * 0.1f, Vector3.zero, 3.4f * cue.Scale, 1f, Light);
        }
    }
}
