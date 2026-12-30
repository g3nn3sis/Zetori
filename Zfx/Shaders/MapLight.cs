// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Zetori.Zfx.Shaders
{
    internal sealed class MapLight
    {
        private const float CheckInterval = 0.25f;
        private const float SettleTime = 0.6f;
        private const float Reach = 200f;
        private const string LitTheSameAtNight = "daynightcycle/Metropolis";

        private static readonly Vector3[] Directions = { Vector3.down, Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };

        private float nextCheck;
        private bool painted;

        internal float Changing { get; private set; } = 1f;

        internal void Follow(Vector3 viewer, bool night, float deltaTime)
        {
            if (Time.unscaledTime >= nextCheck)
            {
                nextCheck = Time.unscaledTime + CheckInterval;
                painted = Look(viewer, night) ?? painted;
            }
            Changing = Mathf.MoveTowards(Changing, painted ? 0f : 1f, deltaTime / SettleTime);
        }

        private static bool? Look(Vector3 viewer, bool night)
        {
            GTPlayer? player = GTPlayer.Instance;
            int layers = player != null ? player.locomotionEnabledLayers.value : Physics.DefaultRaycastLayers;
            var vote = new MapLightVote();
            foreach (Vector3 direction in Directions)
                if (Physics.Raycast(viewer, direction, out RaycastHit hit, Reach, layers, QueryTriggerInteraction.Ignore))
                    vote.Count(hit.distance, KeepsPaintedLight(hit.collider.gameObject.scene, night));
            return vote.KeepsPaintedLight;
        }

        private static bool? KeepsPaintedLight(Scene scene, bool night)
        {
            foreach (PerSceneRenderData data in BetterDayNightManager.allScenesRenderData)
                if (data != null && data.gameObject.scene == scene) return data.singleLightmap != null || (night && data.lightmapsResourcePath == LitTheSameAtNight);
            return null;
        }
    }
}
