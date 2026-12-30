// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZFX_EFFECT_INCLUDED
#define ZFX_EFFECT_INCLUDED

#if defined(ZFX_EFFECT_STEREO)
#undef STEREO_INSTANCING_ON
#define STEREO_INSTANCING_ON 1
#endif

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

TEXTURE2D(_EffectSheet);
SAMPLER(sampler_EffectSheet);

float4 _EffectTint;
float4 _EffectFrames;
float _EffectGlow;
float _EffectSoftness;
float _EffectStrength;
float _EffectLift;
float _EffectPace;
float _EffectAnchor;

float4 _ZfxEffectSun;
float4 _ZfxEffectSunColor;
float4 _ZfxEffectSkyColor;
float4 _ZfxEffectGroundColor;
float _ZfxEffectReadsDepth;
float _ZfxEffectVeilScale;

float4 _ZfxEffectLamps[8];
float4 _ZfxEffectLampColors[8];
float _ZfxEffectLampCount;

TEXTURE2D(_ZfxEffectCover);
float4x4 _ZfxEffectCoverMap;
float _ZfxEffectCoverRange;

struct EffectAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 color : COLOR;
    float4 uvAgeSeed : TEXCOORD0;
    float4 centerSize : TEXCOORD1;
    float3 velocity : TEXCOORD2;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct EffectVaryings
{
    float4 positionCS : SV_POSITION;
    float4 color : COLOR;
    float2 uv : TEXCOORD0;
    nointerpolation float2 ageSeed : TEXCOORD1;
    float3 world : TEXCOORD2;
    float4 lampSun : TEXCOORD3;
    float3 lampFrom : TEXCOORD4;
    UNITY_VERTEX_OUTPUT_STEREO
};

static const float EffectCoverBias = 0.16;
static const float EffectCoverSpread = 0.14;
static const float EffectLampShare = 0.75;

float EffectSunAt(float3 world)
{
    float4 clip_ = mul(_ZfxEffectCoverMap, float4(world, 1.0));
    float2 uv = clip_.xy * 0.5 + 0.5;
    #if UNITY_UV_STARTS_AT_TOP
    uv.y = 1.0 - uv.y;
    #endif
    float2 edge = abs(uv * 2.0 - 1.0);
    float known = saturate((1.0 - max(edge.x, edge.y)) * 10.0);
    float stored = SAMPLE_TEXTURE2D_LOD(_ZfxEffectCover, sampler_PointClamp, uv, 0).r;
    #if UNITY_REVERSED_Z
    float above = (stored - saturate(clip_.z)) * _ZfxEffectCoverRange;
    #else
    float above = (saturate(clip_.z) - stored) * _ZfxEffectCoverRange;
    #endif
    return lerp(1.0, step(above, EffectCoverBias), known);
}

float EffectSunReach(float3 world)
{
    if (_ZfxEffectCoverRange <= 0.0) return 1.0;
    float3 side = normalize(cross(_ZfxEffectSun.xyz, float3(0.31, 0.2, 0.93))) * EffectCoverSpread;
    float3 other = cross(_ZfxEffectSun.xyz, side);
    return (EffectSunAt(world + side) + EffectSunAt(world - side) + EffectSunAt(world + other) + EffectSunAt(world - other)) * 0.25;
}

float3 EffectOneLamp(int index, float3 world, out float3 toward)
{
    float3 offset = _ZfxEffectLamps[index].xyz - world;
    float distance = length(offset);
    toward = offset / max(distance, 1e-3);
    float edge = saturate(1.0 - pow(distance / max(_ZfxEffectLamps[index].w, 1e-3), 4.0));
    return _ZfxEffectLampColors[index].rgb * (EffectLampShare * edge * edge / (distance * distance + 0.6));
}

float3 EffectCalm(float3 light) { return light / (1.0 + 0.6 * max(light.r, max(light.g, light.b))); }

float3 EffectLamps(float3 world, out float3 from)
{
    float3 light = 0.0;
    from = 0.0;
    float total = 1e-4;
    for (int i = 0; i < (int)_ZfxEffectLampCount; i++)
    {
        float3 toward;
        float3 own = EffectOneLamp(i, world, toward);
        float weight = own.r + own.g + own.b;
        light += own;
        from += toward * weight;
        total += weight;
    }
    from /= total;
    return EffectCalm(light);
}

float3 EffectLampsOn(float3 world, float3 normal)
{
    float3 light = 0.0;
    for (int i = 0; i < (int)_ZfxEffectLampCount; i++)
    {
        float3 toward;
        float3 own = EffectOneLamp(i, world, toward);
        light += own * saturate(dot(normal, toward) * 0.85 + 0.15);
    }
    return EffectCalm(light);
}

float3 EffectAnchored(float3 center, float size, float3 axis, float2 uv)
{
    float3 toward = normalize(GetCameraPositionWS() - center);
    float3 up = normalize(axis + float3(0, 1e-5, 0));
    float3 screenUp = normalize(UNITY_MATRIX_V[1].xyz - toward * dot(UNITY_MATRIX_V[1].xyz, toward));
    float steep = smoothstep(0.55, 0.98, abs(dot(up, toward)));
    float3 across = up - toward * dot(up, toward);
    float3 flat_ = dot(across, across) > 1e-4 ? normalize(across) : screenUp;
    up = normalize(lerp(up, flat_, 0.25 + 0.75 * steep));
    float3 right = normalize(cross(up, toward));
    return center + right * ((uv.x - 0.5) * size) + up * ((uv.y - _EffectAnchor) * size);
}

EffectVaryings EffectVertex(EffectAttributes input)
{
    EffectVaryings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    #if defined(EFFECT_FLASH) || defined(EFFECT_SPARK) || defined(EFFECT_HAZE) || defined(EFFECT_SHOCK)
    if (_ZfxEffectVeilScale > 1.0)
    {
        output = (EffectVaryings)0;
        return output;
    }
    #endif
    output.world = TransformObjectToWorld(input.positionOS.xyz);
    if (_EffectAnchor > 0.0)
    {
        float size = length(TransformObjectToWorldDir(float3(input.centerSize.w, 0, 0), false));
        output.world = EffectAnchored(TransformObjectToWorld(input.centerSize.xyz), size, TransformObjectToWorldDir(input.velocity, false), input.uvAgeSeed.xy);
    }
    output.lampSun = float4(EffectLamps(output.world, output.lampFrom), EffectSunReach(output.world));
    output.positionCS = TransformWorldToHClip(output.world);
    if (_EffectLift > 0.0)
    {
        float3 toward = normalize(GetCameraPositionWS() - output.world);
        float4 lifted = TransformWorldToHClip(output.world + toward * input.centerSize.w * _EffectLift);
        output.positionCS.z = lifted.z / max(lifted.w, 1e-4) * output.positionCS.w;
    }
    output.color = float4(FastSRGBToLinear(input.color.rgb), input.color.a);
    output.uv = input.uvAgeSeed.xy;
    output.ageSeed = saturate(input.uvAgeSeed.zw);
    return output;
}

float3 EffectSunlight(EffectVaryings input) { return _ZfxEffectSunColor.rgb * input.lampSun.w; }

float3 EffectLamplight(EffectVaryings input, float3 normal) { return input.lampSun.rgb * (0.3 + 0.9 * saturate(dot(normal, input.lampFrom) * 0.75 + 0.25)); }

float2 EffectScreenUv(float4 positionCS) { return positionCS.xy * _ScreenSize.zw; }

float EffectSceneDistance(float4 positionCS)
{
    float raw = LOAD_TEXTURE2D_X_LOD(_CameraDepthTexture, uint2(positionCS.xy * max(_ZfxEffectVeilScale, 1.0)), 0).r;
    return LinearEyeDepth(raw, _ZBufferParams);
}

float EffectFade(float4 positionCS)
{
    float own = positionCS.w;
    float near = saturate((own - _ProjectionParams.y) * 5.0 - 0.2);
    if (_ZfxEffectReadsDepth < 0.5) return near;
    if (_EffectSoftness <= 0.0) return _ZfxEffectVeilScale > 1.0 ? near * step(LinearEyeDepth(positionCS.z, _ZBufferParams), EffectSceneDistance(positionCS) + 0.01) : near;
    return near * smoothstep(0.0, 1.0, saturate((EffectSceneDistance(positionCS) - own) / _EffectSoftness));
}

float3 EffectSeen(float4 positionCS, float3 world)
{
    float3 eye = GetCameraPositionWS();
    float3 ray = world - eye;
    float forward = dot(ray, -UNITY_MATRIX_V[2].xyz);
    return eye + ray * (EffectSceneDistance(positionCS) / max(forward, 1e-3));
}

float4 EffectCell(float2 uv, float index)
{
    float2 cells = _EffectFrames.xy;
    float2 dx = ddx(uv) / cells;
    float2 dy = ddy(uv) / cells;
    uv = clamp(uv, 0.004, 0.996);
    float2 at = (float2(fmod(index, cells.x), cells.y - 1.0 - floor(index / cells.x)) + uv) / cells;
    return SAMPLE_TEXTURE2D_GRAD(_EffectSheet, sampler_EffectSheet, at, dx, dy);
}

float4 EffectSheet(float2 uv, float progress)
{
    float count = _EffectFrames.x * _EffectFrames.y;
    float at = pow(max(progress, 1e-4), _EffectPace > 0.0 ? _EffectPace : 1.0) * _EffectFrames.z;
    float first = min(floor(at), count - 1.0);
    return lerp(EffectCell(uv, first), EffectCell(uv, min(first + 1.0, count - 1.0)), frac(at));
}

void EffectAxes(float3 world, float2 uv, out float3 right, out float3 up)
{
    float3 across = ddx(world);
    float3 along = ddy(world);
    float2 u = ddx(uv);
    float2 v = ddy(uv);
    float turn = u.x * v.y - u.y * v.x;
    float side = turn < 0.0 ? -1.0 : 1.0;
    right = normalize((across * v.y - along * u.y) * side + 1e-7);
    up = normalize((along * u.x - across * v.x) * side + 1e-7);
}

float3 EffectAmbient(float3 normal) { return lerp(_ZfxEffectGroundColor.rgb, _ZfxEffectSkyColor.rgb, normal.y * 0.5 + 0.5); }

float EffectHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1);
    p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}

float EffectNoise(float3 position)
{
    float3 cell = floor(position);
    float3 f = frac(position);
    f = f * f * (3.0 - 2.0 * f);
    float4 low = float4(EffectHash(cell), EffectHash(cell + float3(1, 0, 0)), EffectHash(cell + float3(0, 1, 0)), EffectHash(cell + float3(1, 1, 0)));
    float4 high = float4(EffectHash(cell + float3(0, 0, 1)), EffectHash(cell + float3(1, 0, 1)), EffectHash(cell + float3(0, 1, 1)), EffectHash(cell + float3(1, 1, 1)));
    float4 depth = lerp(low, high, f.z);
    float2 height = lerp(depth.xy, depth.zw, f.y);
    return lerp(height.x, height.y, f.x);
}

float3 EffectLava(float heat, float3 tint)
{
    float3 glow = tint * heat * 3.0 + heat * heat * heat * float3(0.5, 0.32, 0.05);
    return 1.0 - exp(-glow);
}

float3 EffectHot(float heat, float3 tint)
{
    float3 body = tint * heat;
    float core = saturate(heat - 0.55) * 1.5;
    return 1.0 - exp(-(body * 2.6 + core * core * float3(1.0, 0.72, 0.3)));
}

#endif
