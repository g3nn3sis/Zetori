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

float4 _ZfxEffectSun;
float4 _ZfxEffectSunColor;
float4 _ZfxEffectSkyColor;
float4 _ZfxEffectGroundColor;
float _ZfxEffectReadsDepth;

struct EffectAttributes
{
    float4 positionOS : POSITION;
    float3 normalOS : NORMAL;
    float4 color : COLOR;
    float4 uvAgeSeed : TEXCOORD0;
    float4 centerSize : TEXCOORD1;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct EffectVaryings
{
    float4 positionCS : SV_POSITION;
    float4 color : COLOR;
    float2 uv : TEXCOORD0;
    nointerpolation float2 ageSeed : TEXCOORD1;
    float3 world : TEXCOORD2;
    UNITY_VERTEX_OUTPUT_STEREO
};

EffectVaryings EffectVertex(EffectAttributes input)
{
    EffectVaryings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.world = TransformObjectToWorld(input.positionOS.xyz);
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

float2 EffectScreenUv(float4 positionCS) { return positionCS.xy * _ScreenSize.zw; }

float EffectSceneDistance(float4 positionCS)
{
    float raw = LOAD_TEXTURE2D_X_LOD(_CameraDepthTexture, uint2(positionCS.xy), 0).r;
    return LinearEyeDepth(raw, _ZBufferParams);
}

float EffectFade(float4 positionCS)
{
    float own = positionCS.w;
    float near = saturate((own - _ProjectionParams.y) * 5.0 - 0.2);
    if (_ZfxEffectReadsDepth < 0.5 || _EffectSoftness <= 0.0) return near;
    return near * smoothstep(0.0, 1.0, saturate((EffectSceneDistance(positionCS) - own) / _EffectSoftness));
}

float4 EffectSheet(float2 uv, float progress)
{
    float2 cells = _EffectFrames.xy;
    float count = cells.x * cells.y;
    float at = progress * _EffectFrames.z;
    uv = clamp(uv, 0.004, 0.996);
    float first = fmod(floor(at), count);
    float second = _EffectFrames.w > 0.5 ? fmod(first + 1.0, count) : min(first + 1.0, count - 1.0);
    float2 dx = ddx(uv) / cells;
    float2 dy = ddy(uv) / cells;
    float2 a = (float2(fmod(first, cells.x), cells.y - 1.0 - floor(first / cells.x)) + uv) / cells;
    float2 b = (float2(fmod(second, cells.x), cells.y - 1.0 - floor(second / cells.x)) + uv) / cells;
    return lerp(SAMPLE_TEXTURE2D_GRAD(_EffectSheet, sampler_EffectSheet, a, dx, dy), SAMPLE_TEXTURE2D_GRAD(_EffectSheet, sampler_EffectSheet, b, dx, dy), frac(at));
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

float3 EffectHot(float heat, float3 tint)
{
    float3 body = tint * heat;
    float core = saturate(heat - 0.55) * 1.5;
    return 1.0 - exp(-(body * 2.6 + core * core * float3(1.0, 0.72, 0.3)));
}

#endif
