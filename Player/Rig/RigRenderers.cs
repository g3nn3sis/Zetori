// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.NameTags;

namespace Zetori.Player.Rig
{
    internal static class RigRenderers
    {
        private const int WearerOnlyLayers = (int)UnityLayerMask.FirstPersonOnly | (int)UnityLayerMask.NoMirror;
        private static readonly List<Renderer> scanned = new List<Renderer>();

        internal static IReadOnlyList<GameObject>? HeadCosmetics(VRRig rig) =>
            rig.isOfflineVRRig && CosmeticsV2Spawner_Dirty.isPrepared ? rig.overrideCosmetics : null;

        internal static void Collect(Transform body, IReadOnlyList<GameObject>? headCosmetics, List<Renderer> result)
        {
            result.Clear();
            Append(body, 0, result);
            if (headCosmetics != null)
                foreach (GameObject cosmetic in headCosmetics)
                    if (cosmetic != null && !cosmetic.transform.IsChildOf(body)) Append(cosmetic.transform, WearerOnlyLayers, result);
            scanned.Clear();
        }

        private static void Append(Transform root, int excludedLayers, List<Renderer> result)
        {
            root.GetComponentsInChildren(false, scanned);
            foreach (Renderer renderer in scanned)
                if ((excludedLayers & (1 << renderer.gameObject.layer)) == 0 && !NameTag.IsTagPart(renderer.transform)) result.Add(renderer);
        }
    }
}
