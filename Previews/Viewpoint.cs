// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using GorillaLocomotion;
using UnityEngine;

namespace Zetori.Previews
{
    internal static class Viewpoint
    {
        private const int Directions = 24;
        private const float FarthestSight = 90f;
        private const float FacingBonus = 8f;
        private const float HighestRise = 5f;
        private const float HeadRoom = 0.8f;
        private const float LookPitch = -12f;
        private const float SkyPitch = -24f;

        private static readonly (float Height, float Weight)[] Sights = { (-6f, 0.7f), (4f, 1f), (14f, 1f), (28f, 0.8f) };

        internal static Pose From(Pose eyes)
        {
            Vector3 flat = Vector3.ProjectOnPlane(eyes.rotation * Vector3.forward, Vector3.up);
            float facing = flat.sqrMagnitude > 0.001f ? Quaternion.LookRotation(flat).eulerAngles.y : 0f;
            Vector3 place = eyes.position + Vector3.up * Mathf.Max(0f, SightAlong(eyes.position, Vector3.up, HighestRise + HeadRoom) - HeadRoom);
            float best = float.NegativeInfinity;
            float chosen = facing;
            for (int i = 0; i < Directions; i++)
            {
                float yaw = facing + i * 360f / Directions;
                float open = Openness(place, yaw) + FacingBonus * Mathf.Cos((yaw - facing) * Mathf.Deg2Rad);
                if (open <= best) continue;
                best = open;
                chosen = yaw;
            }
            return new Pose(place, Quaternion.Euler(0f, chosen, 0f));
        }

        internal static Quaternion Tilted(Pose view, bool towardSky) => view.rotation * Quaternion.Euler(towardSky ? SkyPitch : LookPitch, 0f, 0f);

        private static float Openness(Vector3 place, float yaw)
        {
            float total = 0f;
            foreach ((float height, float weight) in Sights) total += weight * SightAlong(place, Quaternion.Euler(-height, yaw, 0f) * Vector3.forward, FarthestSight);
            return total / Sights.Length;
        }

        private static float SightAlong(Vector3 from, Vector3 direction, float farthest) =>
            Physics.Raycast(from, direction, out RaycastHit hit, farthest, GTPlayer.LocomotionEnabledLayers, QueryTriggerInteraction.Ignore) ? hit.distance : farthest;
    }
}
