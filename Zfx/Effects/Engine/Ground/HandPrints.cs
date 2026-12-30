// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;

namespace Zetori.Zfx.Effects.Engine.Ground
{
    internal static class HandPrints
    {
        private const float Width = 0.34f;
        private const float Behind = 0.15f;
        private const float Reach = 0.55f;
        private const float FurthestViewer = 35f;
        private const float SteepAxis = 0.9f;

        internal static void Press(EffectScene scene, Transform hand, bool rightHand, Vector3 toward, float scale)
        {
            EffectTuning tuning = scene.TuningOf(EffectGroup.HandTaps);
            if (!tuning.Shown || !tuning.Realistic || tuning.Amount <= 0f || Vector3.Distance(scene.Viewer, hand.position) > FurthestViewer) return;
            if (!TryFindGround(hand.position, toward, scale, out RaycastHit ground) && !TryFindGround(hand.position, Vector3.down, scale, out ground)) return;
            if (scene.Layer(LayerId.SnowPrints) is not { } prints) return;
            Vector3 normal = ground.normal;
            var mark = new Color(1f, 1f, 1f, PrintMark.Pack(Heading(hand.up, normal), rightHand));
            prints.Emit(scene.ToLocal(ground.point), scene.ToLocalDirection(normal) * EffectLayer.Aim, Width * scale * tuning.Size / scene.WorldScale, SnowGround.PrintSeconds(prints.Fullness), mark);
        }

        private static bool TryFindGround(Vector3 hand, Vector3 toward, float scale, out RaycastHit ground)
        {
            GTPlayer? player = GTPlayer.Instance;
            int layers = player != null ? player.locomotionEnabledLayers.value : Physics.DefaultRaycastLayers;
            return Physics.Raycast(hand - toward * (Behind * scale), toward, out ground, Reach * scale, layers, QueryTriggerInteraction.Ignore);
        }

        private static float Heading(Vector3 fingers, Vector3 normal)
        {
            Vector3 side = Vector3.Cross(normal, Mathf.Abs(normal.y) > SteepAxis ? Vector3.right : Vector3.up).normalized;
            return Mathf.Atan2(Vector3.Dot(fingers, Vector3.Cross(normal, side)), Vector3.Dot(fingers, side));
        }
    }
}
