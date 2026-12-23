// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZFX_COVER_INCLUDED
#define ZFX_COVER_INCLUDED

#include "ZfxCommon.hlsl"

static const float ZfxCoverBias = 0.16;
static const float ZfxShadowBias = 0.05;
static const float ZfxBlockerSearch = 0.45;
static const float ZfxPenumbra = 0.028;

float3 ZfxCoverSpot(float3 world)
{
    float4 clip = mul(_ZfxSunMap, float4(world, 1.0));
    float2 uv = clip.xy * 0.5 + 0.5;
#if UNITY_UV_STARTS_AT_TOP
    uv.y = 1.0 - uv.y;
#endif
    return float3(uv, saturate(clip.z));
}

float ZfxCoverAbove(float2 uv, float depth)
{
    float stored = SAMPLE_TEXTURE2D_LOD(_ZfxSunCover, sampler_PointClamp, uv, 0).r;
#if UNITY_REVERSED_Z
    return (stored - depth) * _ZfxWorldShadow.w;
#else
    return (depth - stored) * _ZfxWorldShadow.w;
#endif
}

float ZfxCoverEdge(float2 uv)
{
    float2 edge = abs(uv * 2.0 - 1.0);
    return saturate((1.0 - max(edge.x, edge.y)) * 10.0);
}

float ZfxSunReach(float3 world)
{
    if (_ZfxShaft.w < 0.5) return 1.0;
    float3 spot = ZfxCoverSpot(world);
    if (any(spot.xy < 0.0) || any(spot.xy > 1.0)) return 1.0;
    float lit = step(ZfxCoverAbove(spot.xy, spot.z), ZfxCoverBias);
    return lerp(1.0, lit, ZfxCoverEdge(spot.xy));
}

float2 ZfxSpiral(int index, int count, float turn)
{
    float angle = index * 2.39996323 + turn;
    return float2(cos(angle), sin(angle)) * sqrt((index + 0.5) / count);
}

float ZfxWorldSun(float3 world, float3 normal, float turn)
{
    if (_ZfxShaft.w < 0.5) return 1.0;
    float3 spot = ZfxCoverSpot(world + normal * 0.05 + _ZfxSunDirection.xyz * 0.03);
    if (any(spot.xy < 0.0) || any(spot.xy > 1.0)) return 1.0;
    int taps = (int)_ZfxWorldShadow.y;
    float scale = _ZfxWorldShadow.z;
    float height = 0.0;
    float blockers = 0.0;
    for (int i = 0; i < 6; i++)
    {
        float above = ZfxCoverAbove(spot.xy + ZfxSpiral(i, 6, turn) * ZfxBlockerSearch * scale, spot.z);
        if (above <= ZfxShadowBias) continue;
        height += above;
        blockers += 1.0;
    }
    if (blockers < 0.5) return 1.0;
    float soft = clamp(height / blockers * ZfxPenumbra, 0.06, ZfxBlockerSearch) * scale;
    float lit = 0.0;
    for (int tap = 0; tap < taps; tap++) lit += step(ZfxCoverAbove(spot.xy + ZfxSpiral(tap, taps, turn) * soft, spot.z), ZfxShadowBias);
    return lerp(1.0, lit / taps, ZfxCoverEdge(spot.xy));
}

float ZfxCloudShade(float3 world)
{
    float3 sun = _ZfxSunDirection.xyz;
    float2 place = world.xz - sun.xz * (world.y / max(sun.y, 0.25)) + _ZfxCloudShade.yz;
    float cover = ZfxValueNoise(place * 0.011) * 0.68 + ZfxValueNoise(place * 0.031 + 31.0) * 0.24 + ZfxValueNoise(place * 0.09 + 87.0) * 0.08;
    return 1.0 - _ZfxCloudShade.x * smoothstep(0.42, 0.68, cover);
}

#endif
