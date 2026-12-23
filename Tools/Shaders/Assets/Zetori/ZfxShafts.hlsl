// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZFX_SHAFTS_INCLUDED
#define ZFX_SHAFTS_INCLUDED

#include "ZfxCommon.hlsl"

static const float ZfxCoverBias = 0.002;
static const float ZfxForwardScatter = 0.6;
static const float ZfxSideLight = 0.25;
static const float ZfxBeamScale = 0.55;
static const float ZfxBeamGain = 3.0;
static const float ZfxNearDistance = 18.0;

float ZfxSunReach(float3 world)
{
    if (_ZfxShaft.w < 0.5) return 1.0;
    float4 clip = mul(_ZfxSunMap, float4(world, 1.0));
    float2 uv = clip.xy * 0.5 + 0.5;
#if UNITY_UV_STARTS_AT_TOP
    uv.y = 1.0 - uv.y;
#endif
    if (any(uv < 0.0) || any(uv > 1.0)) return 1.0;
    float stored = SAMPLE_TEXTURE2D_LOD(_ZfxSunCover, sampler_PointClamp, uv, 0).r;
#if UNITY_REVERSED_Z
    float lit = step(stored, saturate(clip.z) + ZfxCoverBias);
#else
    float lit = step(saturate(clip.z) - ZfxCoverBias, stored);
#endif
    float2 edge = abs(uv * 2.0 - 1.0);
    return lerp(1.0, lit, saturate((1.0 - max(edge.x, edge.y)) * 10.0));
}

float ZfxHash3(float3 value)
{
    float3 p = frac(value * 0.1031);
    p += dot(p, p.zyx + 31.32);
    return frac((p.x + p.y) * p.z);
}

float ZfxValueNoise3(float3 position)
{
    float3 cell = floor(position);
    float3 blend = frac(position);
    blend = blend * blend * (3.0 - 2.0 * blend);
    float near = lerp(
        lerp(ZfxHash3(cell), ZfxHash3(cell + float3(1.0, 0.0, 0.0)), blend.x),
        lerp(ZfxHash3(cell + float3(0.0, 1.0, 0.0)), ZfxHash3(cell + float3(1.0, 1.0, 0.0)), blend.x), blend.y);
    float far = lerp(
        lerp(ZfxHash3(cell + float3(0.0, 0.0, 1.0)), ZfxHash3(cell + float3(1.0, 0.0, 1.0)), blend.x),
        lerp(ZfxHash3(cell + float3(0.0, 1.0, 1.0)), ZfxHash3(cell + float3(1.0, 1.0, 1.0)), blend.x), blend.y);
    return lerp(near, far, blend.z);
}

float ZfxPhase(float cosine)
{
    float g = ZfxForwardScatter;
    float ratio = (1.0 - g) * (1.0 - g) / (1.0 + g * g - 2.0 * g * cosine);
    return max(ratio * sqrt(ratio), ZfxSideLight);
}

float4 ZfxShaftsFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float depth = min(ZfxHalfLinearDepth(input.uv), _ZfxShaft.y);
    float3 eye = _ZfxCameraToWorld[ZFX_EYE]._m03_m13_m23;
    float3 ray = ZfxToWorldPosition(ZfxViewPosition(input.uv, depth)) - eye;
    float span = length(ray);
    int steps = (int)_ZfxShaftSteps.x;
    float jitter = ZfxNoise(input.positionCS.xy, _ZfxFrame.x);
    float3 drift = float3(0.21, 0.06, 0.14) * _ZfxFrame.y;
    float sum = 0.0;
    [loop]
    for (int i = 0; i < steps; i++)
    {
        float progress = (i + jitter) / steps;
        float3 spot = eye + ray * progress;
        float3 across = spot - _ZfxSunDirection.xyz * dot(spot, _ZfxSunDirection.xyz);
        float beam = smoothstep(0.45, 0.75, ZfxValueNoise3(across * ZfxBeamScale + drift));
        float height = exp(-max(spot.y - _ZfxFog.z, 0.0) * _ZfxFog.y);
        sum += ZfxSunReach(spot) * beam * height * exp(-span * progress / ZfxNearDistance);
    }
    sum *= _ZfxShaft.z * ZfxBeamGain * span / steps;
    return saturate(1.0 - exp(-sum)) * ZfxPhase(dot(ray / max(span, 1e-4), _ZfxSunDirection.xyz));
}

float4 ZfxShaftsResolveFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float depth = ZfxHalfLinearDepth(input.uv);
    float center = ZFX_POINT(_ZfxShafts, input.uv).r;
    float low = center;
    float high = center;
    float sum = center;
    float total = 1.0;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            if (x == 0 && y == 0) continue;
            float2 uv = input.uv + float2(x, y) * _ZfxTargetSize.zw;
            float value = ZFX_POINT(_ZfxShafts, uv).r;
            float weight = exp(-abs(ZfxHalfLinearDepth(uv) - depth) * 8.0 / depth) * 0.7;
            low = min(low, value);
            high = max(high, value);
            sum += value * weight;
            total += weight;
        }
    }
    float current = sum / total;
    if (_ZfxFrame.z < 0.5) return current;
    float3 world = ZfxToWorldPosition(ZfxViewPosition(input.uv, min(depth, _ZfxShaft.y)));
    float4 clip = mul(_ZfxPreviousViewProjection[ZFX_EYE], float4(world, 1.0));
    float2 previous = clip.xy / max(clip.w, 1e-4) * 0.5 + 0.5;
    if (clip.w <= 0.0 || any(previous < 0.0) || any(previous > 1.0)) return current;
    float before = min(ZFX_POINT(_ZfxHistoryDepth, previous).r, _ZfxShaft.y);
    if (abs(before - min(clip.w, _ZfxShaft.y)) > 0.06 * clip.w + 0.02) return current;
    return lerp(current, clamp(ZFX_LINEAR(_ZfxHistory, previous).r, low, high), 0.85);
}

#endif
