// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;

namespace Zetori.Zfx.Shaders.Rendering
{
    internal sealed class OpaquePicture : ContextItem
    {
        internal TextureHandle Color;

        public override void Reset() => Color = TextureHandle.nullHandle;
    }
}
