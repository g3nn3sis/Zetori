// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Replay.Cosmetics
{
    internal readonly struct CosmeticNode
    {
        internal readonly Transform? Transform;
        internal readonly Renderer? Renderer;
        internal readonly ParticleSystem? Particles;
        internal readonly Light? Light;

        internal CosmeticNode(Transform node)
        {
            Transform = node;
            Renderer = node.TryGetComponent(out Renderer renderer) ? renderer : null;
            Particles = node.TryGetComponent(out ParticleSystem particles) ? particles : null;
            Light = node.TryGetComponent(out Light light) ? light : null;
        }

        internal Color MainColor => Renderer != null ? RendererColors.Main(Renderer) : Color.white;

        internal Color Emission => Renderer != null ? RendererColors.Emission(Renderer) : Color.black;

        internal CosmeticNodeFlags Flags
        {
            get
            {
                CosmeticNodeFlags flags = CosmeticNodeFlags.None;
                if (Transform != null && Transform.gameObject.activeSelf) flags |= CosmeticNodeFlags.Active;
                if (Renderer != null && Renderer.enabled) flags |= CosmeticNodeFlags.Visible;
                if (Particles != null && Particles.isEmitting) flags |= CosmeticNodeFlags.Emitting;
                if (Light != null && Light.enabled) flags |= CosmeticNodeFlags.Lit;
                if (Renderer is TrailRenderer trail && trail != null && trail.emitting) flags |= CosmeticNodeFlags.Trailing;
                return flags;
            }
        }

        internal CosmeticNodeState Sample()
        {
            Transform node = Transform ?? throw new InvalidOperationException("Cannot sample an unmatched cosmetic node.");
            node.GetLocalPositionAndRotation(out Vector3 position, out Quaternion rotation);
            return new CosmeticNodeState(position, rotation, node.localScale, Flags, MainColor, Emission);
        }
    }
}
