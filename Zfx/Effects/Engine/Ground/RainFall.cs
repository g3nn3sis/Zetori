// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Ground
{
    internal sealed class RainFall
    {
        private const float Reach = 13f;
        private const float Above = 22f;
        private const float Depth = 60f;
        private const float LeastLevel = 0.5f;
        private const float Life = 0.32f;

        private static readonly Color Water = new Color(0.8f, 0.9f, 0.96f, 0.85f);

        private EffectFlow drops;

        internal void Step(EffectScene scene, float rain, float deltaTime)
        {
            EffectTuning tuning = scene.TuningOf(EffectGroup.Weather);
            if (rain <= 0f || !tuning.Shown || !tuning.Realistic) return;
            for (int i = drops.Take(RainRate.PerSecond(rain, tuning.Amount, scene.Detail) * deltaTime); i > 0; i--) Land(scene, tuning.Size);
        }

        private static void Land(EffectScene scene, float size)
        {
            Vector3 from = scene.Viewer + EffectDice.Ring() * (Reach * Mathf.Sqrt(EffectDice.Between(0f, 1f))) + Vector3.up * Above;
            GTPlayer? player = GTPlayer.Instance;
            int layers = player != null ? player.locomotionEnabledLayers.value : Physics.DefaultRaycastLayers;
            if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, Depth, layers, QueryTriggerInteraction.Ignore) || hit.normal.y < LeastLevel) return;
            scene.Layer(LayerId.RainCrowns)?.Emit(scene.ToLocal(hit.point), Vector3.up * EffectLayer.Aim, EffectDice.Between(0.07f, 0.15f) * size / scene.WorldScale, Life, Water);
        }
    }
}
