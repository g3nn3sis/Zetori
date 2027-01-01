// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;

namespace Zetori.Zfx.Shaders.Rendering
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
        internal float SunBoost;
        internal float SkyBoost;
        internal Color FogColor;
        internal float FogBase;
        internal float Rain;
        internal float Soaked;
        internal float FocusDistance;
        internal Texture? SunCover;
        internal Matrix4x4 SunCoverMatrix;
        internal Vector4[]? Players;
        internal int PlayerCount;
        internal float PaintedMap;
        internal Vector4[]? PlayerMoves;
        internal float Night;
        internal Texture? SkyCover;
        internal Matrix4x4 SkyCoverMatrix;
        internal Texture? FarSunCover;
        internal Matrix4x4 FarSunMatrix;
        internal Texture? FarSkyCover;
        internal Matrix4x4 FarSkyMatrix;
        internal Vector4[]? Lamps;
        internal Vector4[]? LampColors;
        internal int LampCount;
        internal Texture? Kinds;
        internal Texture? KindMasks;
        internal Vector4[]? KindShapes;
        internal int KindCount;
        internal Texture? MaterialLayers;
        internal Texture? MapBlocks;
        internal Texture? MapProbes;
        internal Vector4 MapStart;
        internal Vector2 CloudOffset;
        internal float CloudShare;
    }
}
