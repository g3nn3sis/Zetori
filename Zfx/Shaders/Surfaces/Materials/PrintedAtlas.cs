// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Rendering;

namespace Zetori.Zfx.Shaders.Surfaces.Materials
{
    internal sealed class PrintedAtlas
    {
        internal PrintedAtlas(Texture2DArray texture)
        {
            Id = texture.GetInstanceID();
            Name = texture.name;
            Shape = ShapeOf(texture);
            Matcher = new SliceMatcher(texture.depth);
        }

        internal int Id { get; }

        internal string Name { get; }

        internal AtlasShape Shape { get; }

        internal SliceMatcher Matcher { get; }

        internal static AtlasShape ShapeOf(Texture2DArray texture) => new AtlasShape(texture.width, texture.depth);

        internal void Receive(AsyncGPUReadbackRequest request)
        {
            if (request.hasError) Matcher.Fail();
            else Matcher.Receive(request.GetData<byte>().ToArray());
        }
    }
}
