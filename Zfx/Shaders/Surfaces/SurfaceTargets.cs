// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine.Rendering.RenderGraphModule;

namespace Zetori.Zfx.Shaders.Surfaces
{
    internal struct SurfaceTargets
    {
        internal TextureHandle Albedo;
        internal TextureHandle Normal;
        internal TextureHandle Emission;
        internal TextureHandle Relief;
        internal TextureHandle Depth;
    }
}
