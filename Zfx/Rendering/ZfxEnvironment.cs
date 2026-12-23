// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Rendering
{
    internal struct ZfxEnvironment
    {
        internal Texture? SkyMap;
        internal float SkyRotation;
        internal float SkyBrightness;
        internal float SkyDistance;
        internal Vector3 SunDirection;
        internal Vector3 LightDirection;
        internal Color SunColor;
        internal float SunVisibility;
        internal Color FogColor;
        internal float FogBase;
        internal float Rain;
        internal float FocusDistance;
        internal Texture? SunCover;
        internal Matrix4x4 SunCoverMatrix;
        internal Vector4[]? Players;
        internal int PlayerCount;
        internal Vector2 CloudOffset;
        internal float CloudShare;
    }
}
