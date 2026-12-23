// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZFX_COVER_INCLUDED
#define ZFX_COVER_INCLUDED

#include "ZfxCommon.hlsl"

static const float ZfxCoverBias = 0.16;
static const float ZfxFarCoverBias = 0.7;
static const float ZfxShadowBias = 0.05;
static const float ZfxFarShadowBias = 0.4;
static const float ZfxBlockerSearch = 0.45;
static const float ZfxPenumbra = 0.028;
static const float ZfxFarSoftness = 0.45;

float3 ZfxCoverSpot(float4x4 map, float3 world)
{
    float4 clip = mul(map, float4(world, 1.0));
    float2 uv = clip.xy * 0.5 + 0.5;
#if UNITY_UV_STARTS_AT_TOP
    uv.y = 1.0 - uv.y;
#endif
    return float3(uv, saturate(clip.z));
}

float ZfxDepthAbove(float stored, float depth, float range)
{
#if UNITY_REVERSED_Z
    return (stored - depth) * range;
#else
    return (depth - stored) * range;
#endif
}

float ZfxNearAbove(float2 uv, float depth) { return ZfxDepthAbove(SAMPLE_TEXTURE2D_LOD(_ZfxSunCover, sampler_PointClamp, uv, 0).r, depth, _ZfxWorldShadow.w); }

float ZfxFarAbove(float2 uv, float depth) { return ZfxDepthAbove(SAMPLE_TEXTURE2D_LOD(_ZfxFarSunCover, sampler_PointClamp, uv, 0).r, depth, _ZfxFarCover.y); }

float ZfxCoverEdge(float2 uv)
{
    float2 edge = abs(uv * 2.0 - 1.0);
    return saturate((1.0 - max(edge.x, edge.y)) * 10.0);
}

float2 ZfxSpiral(int index, int count, float turn)
{
    float angle = index * 2.39996323 + turn;
    return float2(cos(angle), sin(angle)) * sqrt((index + 0.5) / count);
}

float ZfxFarSun(float3 world, int taps, float turn, float bias)
{
    if (_ZfxFarCover.z < 0.5) return 1.0;
    float3 spot = ZfxCoverSpot(_ZfxFarSunMap, world);
    float edge = ZfxCoverEdge(spot.xy);
    if (edge <= 0.0) return 1.0;
    float lit = 0.0;
    for (int i = 0; i < taps; i++) lit += step(ZfxFarAbove(spot.xy + ZfxSpiral(i, taps, turn) * (taps > 1 ? ZfxFarSoftness * _ZfxFarCover.x : 0.0), spot.z), bias);
    return lerp(1.0, lit / taps, edge);
}

float ZfxSunReach(float3 world)
{
    if (_ZfxShaft.w < 0.5) return 1.0;
    float3 spot = ZfxCoverSpot(_ZfxSunMap, world);
    float edge = ZfxCoverEdge(spot.xy);
    float near = edge > 0.0 ? step(ZfxNearAbove(spot.xy, spot.z), ZfxCoverBias) : 1.0;
    return edge < 1.0 ? lerp(ZfxFarSun(world, 1, 0.0, ZfxFarCoverBias), near, edge) : near;
}

float ZfxNearSun(float3 spot, float turn)
{
    int taps = (int)_ZfxWorldShadow.y;
    float scale = _ZfxWorldShadow.z;
    float height = 0.0;
    float blockers = 0.0;
    for (int i = 0; i < 6; i++)
    {
        float above = ZfxNearAbove(spot.xy + ZfxSpiral(i, 6, turn) * ZfxBlockerSearch * scale, spot.z);
        if (above <= ZfxShadowBias) continue;
        height += above;
        blockers += 1.0;
    }
    if (blockers < 0.5) return 1.0;
    float soft = clamp(height / blockers * ZfxPenumbra, 0.06, ZfxBlockerSearch) * scale;
    float lit = 0.0;
    for (int tap = 0; tap < taps; tap++) lit += step(ZfxNearAbove(spot.xy + ZfxSpiral(tap, taps, turn) * soft, spot.z), ZfxShadowBias);
    return lit / taps;
}

float ZfxWorldSun(float3 world, float3 normal, float turn)
{
    if (_ZfxShaft.w < 0.5) return 1.0;
    float3 spot = ZfxCoverSpot(_ZfxSunMap, world + normal * 0.05 + _ZfxSunDirection.xyz * 0.03);
    float edge = ZfxCoverEdge(spot.xy);
    float near = edge > 0.0 ? ZfxNearSun(spot, turn) : 1.0;
    return edge < 1.0 ? lerp(ZfxFarSun(world + normal * 0.35, 8, turn, ZfxFarShadowBias), near, edge) : near;
}

float ZfxCloudShade(float3 world)
{
    float3 sun = _ZfxSunDirection.xyz;
    float2 place = world.xz - sun.xz * (world.y / max(sun.y, 0.25)) + _ZfxCloudShade.yz;
    float cover = ZfxValueNoise(place * 0.011) * 0.68 + ZfxValueNoise(place * 0.031 + 31.0) * 0.24 + ZfxValueNoise(place * 0.09 + 87.0) * 0.08;
    return 1.0 - _ZfxCloudShade.x * smoothstep(0.42, 0.68, cover);
}

#endif
