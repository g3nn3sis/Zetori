// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Player.Rig;
using UnityEngine;

namespace Zetori.Hud.Styles.Glass
{
    internal sealed class GlassFace
    {
        private const float RingGap = 3f;
        private const float RingWidth = 2f;

        private readonly GlassDisc disc;
        private readonly GameObject ring;

        internal GlassFace(Transform parent, float size)
        {
            RectTransform root = HudBuild.Child(parent, "Face");
            float room = size + 2f * RingGap;
            HudBuild.Size(root.gameObject, room, room, room, room);
            disc = HudBuild.Overlay(root, "Disc", 0f, 0f).gameObject.AddComponent<GlassDisc>();
            disc.rectTransform.offsetMin = Vector2.one * RingGap;
            disc.rectTransform.offsetMax = Vector2.one * -RingGap;
            ring = HudBuild.Overlay(root, "Ring", 0f, 0f).gameObject;
            GlassPane.AddRing(ring, room / 2f, RingWidth, GlassColors.Tagged);
            ring.SetActive(false);
        }

        internal void Show(RigSkin? skin, bool tagged)
        {
            disc.Texture = skin?.Texture;
            Color tint = skin?.Tint ?? GlassColors.Tagged;
            if (disc.color != tint) disc.color = tint;
            if (ring.activeSelf != tagged) ring.SetActive(tagged);
        }
    }
}
