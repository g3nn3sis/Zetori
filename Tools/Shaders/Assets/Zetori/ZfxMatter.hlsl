// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZFX_MATTER_INCLUDED
#define ZFX_MATTER_INCLUDED

#include "ZfxCover.hlsl"

struct ZfxMatter
{
    float3 albedo;
    float3 normal;
    float3 flat;
    float shade;
    float smooth;
    float3 emission;
    float gloss;
    float known;
    float exact;
    float player;
};

float2 ZfxSurfaceSpot(float2 uv, float depth)
{
    float limit = 0.01 + depth * 0.012;
    if (abs(LinearEyeDepth(ZFX_POINT(_ZfxSurfaceDepth, uv).r, _ZBufferParams) - depth) < limit) return uv;
    for (int i = 0; i < 4; i++)
    {
        float2 near = uv + (float2(i & 1, i >> 1) * 2.0 - 1.0) * _ZfxSize.zw * 1.2;
        if (abs(LinearEyeDepth(ZFX_POINT(_ZfxSurfaceDepth, near).r, _ZBufferParams) - depth) < limit * 2.0) return near;
    }
    return -1.0;
}

ZfxMatter ZfxReadMatter(float2 uv, float depth)
{
    ZfxMatter matter;
    matter.albedo = 0.0;
    matter.normal = float3(0.0, 1.0, 0.0);
    matter.flat = matter.normal;
    matter.shade = 1.0;
    matter.smooth = 0.0;
    matter.emission = 0.0;
    matter.gloss = 0.0;
    matter.known = 0.0;
    matter.exact = 0.0;
    matter.player = 0.0;
    if (_ZfxOwn.w < 0.5) return matter;
    uv = ZfxSurfaceSpot(uv, depth);
    if (uv.x < 0.0) return matter;
    float4 normal = ZFX_POINT(_ZfxSurfaceNormal, uv);
    if (normal.a < 0.1) return matter;
    float4 albedo = ZFX_POINT(_ZfxAlbedo, uv);
    matter.normal = normalize(normal.xyz * 2.0 - 1.0);
    float4 relief = ZFX_POINT(_ZfxRelief, uv);
    matter.smooth = relief.g;
    matter.shade = relief.g > 0.0 ? relief.r * 2.0 : 1.0;
    matter.flat = relief.g > 0.0 ? UnpackNormalOctQuadEncode(relief.ba * 2.0 - 1.0) : matter.normal;
    matter.exact = 1.0;
    matter.player = normal.a > 0.9 ? 1.0 : 0.0;
    matter.known = normal.a > 0.5 ? 1.0 : 0.0;
    matter.albedo = albedo.rgb;
    matter.gloss = albedo.a;
    matter.emission = ZFX_POINT(_ZfxEmission, uv).rgb;
    return matter;
}

float3 ZfxPlayerMove(float3 world)
{
    float closest = 1e9;
    float3 move = 0.0;
    for (int i = 0; i < (int)_ZfxPlayerCount; i++)
    {
        float away = length(world - _ZfxPlayers[i].xyz) / _ZfxPlayers[i].w;
        if (away >= closest) continue;
        closest = away;
        move = _ZfxPlayerMoves[i].xyz;
    }
    return closest < 1.6 ? move : 0.0;
}

bool ZfxIsPlayer(float2 uv, float depth)
{
    if (_ZfxPlayerCount < 0.5 || ZfxIsEmpty(depth)) return false;
    if (_ZfxOwn.w > 0.5)
    {
        uv = ZfxSurfaceSpot(uv, depth);
        return uv.x >= 0.0 && ZFX_POINT(_ZfxSurfaceNormal, uv).a > 0.9;
    }
    float3 world = ZfxToWorldPosition(ZfxViewPosition(uv, depth));
    for (int i = 0; i < (int)_ZfxPlayerCount; i++)
        if (length(world - _ZfxPlayers[i].xyz) < _ZfxPlayers[i].w * 0.6) return true;
    return false;
}

float3 ZfxPlaceBefore(float2 uv, float depth, float3 world) { return ZfxIsPlayer(uv, depth) ? world - ZfxPlayerMove(world) : world; }

float3 ZfxFirstEye(float2 uv)
{
#if defined(UNITY_STEREO_INSTANCING_ENABLED)
    return SAMPLE_TEXTURE2D_ARRAY_LOD(_ZfxBaked, sampler_PointClamp, uv, 0, 0).rgb;
#else
    return SAMPLE_TEXTURE2D_LOD(_ZfxBaked, sampler_PointClamp, uv, 0).rgb;
#endif
}

float ZfxClosedBy(float above) { return step(0.35, above) * lerp(1.0, 0.75, saturate(above / 25.0)); }

float ZfxRainReach(float3 world, float turn)
{
    if (_ZfxRain.z < 0.5) return 1.0;
    float3 near = ZfxCoverSpot(_ZfxSkyCoverMap, world);
    float edge = ZfxCoverEdge(near.xy);
    if (edge <= 0.0) return 1.0;
    float open = 0.0;
    for (int i = 0; i < 6; i++)
    {
        float stored = SAMPLE_TEXTURE2D_LOD(_ZfxSkyCover, sampler_PointClamp, near.xy + ZfxSpiral(i, 6, turn) * 1.4 * _ZfxWorldShadow.z, 0).r;
        open += step(ZfxDepthAbove(stored, near.z, _ZfxWorldShadow.w), 0.4);
    }
    return lerp(1.0, smoothstep(0.1, 0.6, open / 6.0), edge);
}

float ZfxOpenSky(float3 world, float turn)
{
    world.y += 0.25;
    float3 near = ZfxCoverSpot(_ZfxSkyCoverMap, world);
    float3 far = ZfxCoverSpot(_ZfxFarSkyMap, world);
    float nearEdge = _ZfxRain.z > 0.5 ? ZfxCoverEdge(near.xy) : 0.0;
    float farEdge = _ZfxFarCover.w > 0.5 ? ZfxCoverEdge(far.xy) : 0.0;
    float closed = 0.0;
    float total = 0.0;
    int taps = max((int)(_ZfxWorldShadow.y * 0.5), 3);
    for (int i = 0; i < taps; i++)
    {
        float2 offset = ZfxSpiral(i, taps, turn);
        float weight = 1.2 - dot(offset, offset) * 0.7;
        float covered = 0.0;
        if (nearEdge < 1.0 && farEdge > 0.0)
        {
            float stored = SAMPLE_TEXTURE2D_LOD(_ZfxFarSkyCover, sampler_PointClamp, far.xy + offset * 4.5 * _ZfxFarCover.x, 0).r;
            covered = ZfxClosedBy(ZfxDepthAbove(stored, far.z, _ZfxWorldShadow.w)) * farEdge;
        }
        if (nearEdge > 0.0)
        {
            float stored = SAMPLE_TEXTURE2D_LOD(_ZfxSkyCover, sampler_PointClamp, near.xy + offset * 4.5 * _ZfxWorldShadow.z, 0).r;
            covered = lerp(covered, ZfxClosedBy(ZfxDepthAbove(stored, near.z, _ZfxWorldShadow.w)), nearEdge);
        }
        closed += weight * covered;
        total += weight;
    }
    return saturate(1.0 - closed / total);
}

float ZfxOpenAt(float3 world)
{
    float3 near = ZfxCoverSpot(_ZfxSkyCoverMap, world);
    float3 far = ZfxCoverSpot(_ZfxFarSkyMap, world);
    float nearEdge = _ZfxRain.z > 0.5 ? ZfxCoverEdge(near.xy) : 0.0;
    float farEdge = _ZfxFarCover.w > 0.5 ? ZfxCoverEdge(far.xy) : 0.0;
    float closed = farEdge > 0.0 ? farEdge * step(0.35, ZfxDepthAbove(SAMPLE_TEXTURE2D_LOD(_ZfxFarSkyCover, sampler_PointClamp, far.xy, 0).r, far.z, _ZfxWorldShadow.w)) : 0.0;
    if (nearEdge > 0.0) closed = lerp(closed, step(0.35, ZfxDepthAbove(SAMPLE_TEXTURE2D_LOD(_ZfxSkyCover, sampler_PointClamp, near.xy, 0).r, near.z, _ZfxWorldShadow.w)), nearEdge);
    return 1.0 - closed;
}

float ZfxOpenAir(float3 eye, float3 world, float jitter)
{
    float3 ray = world - eye;
    ray *= min(1.0, 45.0 / max(length(ray), 0.01));
    float open = 0.0;
    for (int i = 0; i < 4; i++) open += ZfxOpenAt(eye + ray * ((i + jitter) * 0.25));
    return open * 0.25;
}

#endif
