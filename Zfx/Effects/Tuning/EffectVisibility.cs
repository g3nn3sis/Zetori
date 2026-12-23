// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Effects.Tuning
{
    internal sealed class EffectVisibility
    {
        private readonly Renderer renderer;
        private bool hidden;

        internal EffectVisibility(Renderer renderer) => this.renderer = renderer;

        internal void Show(bool shown)
        {
            if (renderer == null || shown && !hidden || !shown && renderer.forceRenderingOff) return;
            renderer.forceRenderingOff = !shown;
            hidden = !shown;
        }
    }
}
