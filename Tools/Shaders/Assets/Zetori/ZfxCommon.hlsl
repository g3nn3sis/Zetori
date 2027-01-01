// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZFX_COMMON_INCLUDED
#define ZFX_COMMON_INCLUDED

#if defined(ZFX_STEREO)
#undef STEREO_INSTANCING_ON
#define STEREO_INSTANCING_ON 1
#endif

#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

TEXTURE2D_X(_ZfxSource);
TEXTURE2D_X_FLOAT(_ZfxDepth);
TEXTURE2D_X_FLOAT(_ZfxHalfDepth);
TEXTURE2D_X(_ZfxHalfNormal);
TEXTURE2D_X(_ZfxLight);
TEXTURE2D_X(_ZfxShadow);
TEXTURE2D_X(_ZfxHistory);
TEXTURE2D_X_FLOAT(_ZfxHistoryDepth);
TEXTURE2D_X(_ZfxReflection);
TEXTURE2D_X(_ZfxBloom);
TEXTURE2D_X(_ZfxRays);
TEXTURE2D(_ZfxLut);
TEXTURE2D(_ZfxSkyMap);
TEXTURE2D_X(_ZfxShafts);
TEXTURE2D_X(_ZfxAirLight);
TEXTURE2D_X(_ZfxGlowAround);
TEXTURE2D_X(_ZfxClarityFit);
TEXTURE2D(_ZfxSunCover);
TEXTURE2D_X(_ZfxMeter);
TEXTURE2D_X(_ZfxBaked);
TEXTURE2D_X(_ZfxFilter);
TEXTURE2D_X(_ZfxGain);
TEXTURE2D_X(_ZfxUncovered);
TEXTURE2D_X(_ZfxOpaque);
TEXTURE2D_X(_ZfxVeil);
TEXTURE2D_X(_ZfxSoft);
TEXTURE2D_X(_ZfxAlbedo);
TEXTURE2D_X(_ZfxSurfaceNormal);
TEXTURE2D_X(_ZfxEmission);
TEXTURE2D_X(_ZfxRelief);
TEXTURE2D_X_FLOAT(_ZfxSurfaceDepth);
TEXTURE2D(_ZfxSkyCover);
TEXTURE2D(_ZfxFarSunCover);
TEXTURE2D(_ZfxFarSkyCover);

float4 _ZfxUnproject[2];
float4x4 _ZfxCameraToWorld[2];
float4x4 _ZfxWorldToCamera[2];
float4x4 _ZfxPreviousViewProjection[2];
float4 _ZfxSunUv[2];
float4x4 _ZfxSunMap;

float4 _ZfxShaft;
float4 _ZfxShaftSteps;
float4 _ZfxWorldShadow;
float4 _ZfxCloudShade;
float4 _ZfxMatter;
float4 _ZfxAir;
float4 _ZfxEye;
float4 _ZfxFocusPull;
float4x4 _ZfxSteadyNow;
float4x4 _ZfxSteadyBefore;
float4 _ZfxPlayers[32];
float4 _ZfxPlayerMoves[32];
float _ZfxPlayerCount;
float4x4 _ZfxSkyCoverMap;
float4x4 _ZfxFarSunMap;
float4x4 _ZfxFarSkyMap;
float4 _ZfxFarCover;
float4 _ZfxOwn;
float4 _ZfxMapLight;
float4 _ZfxOwnFloor;
float4 _ZfxLamps[24];
float4 _ZfxLampColors[24];
float4 _ZfxLampSettings;

float4 _ZfxSize;
float4 _ZfxHalfSize;
float4 _ZfxTargetSize;
float4 _ZfxFrame;
float4 _ZfxSky;
float4 _ZfxTrace;
float4 _ZfxLighting;
float4 _ZfxSunDirection;
float4 _ZfxSunColor;
float4 _ZfxRelight;
float4 _ZfxReflect;
float4 _ZfxSurface;
float4 _ZfxFog;
float4 _ZfxFogColor;
float4 _ZfxBloomSettings;
float4 _ZfxBloomTint;
float4 _ZfxRaySettings;
float4 _ZfxLens;
float4 _ZfxFocus;
float4 _ZfxFinish;
float4 _ZfxFuse;
float4 _ZfxRelit;
float4 _ZfxRain;
float4 _ZfxStyle;
float4 _ZfxStyleColor;
float4 _ZfxRoom;

#define ZFX_EYE unity_StereoEyeIndex
#define ZFX_POINT(tex, uv) SAMPLE_TEXTURE2D_X_LOD(tex, sampler_PointClamp, uv, 0)
#define ZFX_LINEAR(tex, uv) SAMPLE_TEXTURE2D_X_LOD(tex, sampler_LinearClamp, uv, 0)

static const float ZfxExpansion = 0.92;

struct ZfxAttributes
{
    uint vertexID : SV_VertexID;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct ZfxVaryings
{
    float4 positionCS : SV_POSITION;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_OUTPUT_STEREO
};

ZfxVaryings ZfxVertex(ZfxAttributes input)
{
    ZfxVaryings output;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
    output.positionCS = GetFullScreenTriangleVertexPosition(input.vertexID);
    output.uv = GetFullScreenTriangleTexCoord(input.vertexID);
    return output;
}

float ZfxMax(float3 color) { return max(color.r, max(color.g, color.b)); }

float ZfxLuma(float3 color) { return dot(color, float3(0.2126, 0.7152, 0.0722)); }

float3 ZfxExpand(float3 color)
{
    color = saturate(color);
    return color / (1.0 - ZfxExpansion * ZfxMax(color));
}

float3 ZfxCompress(float3 color)
{
    color = max(color, 0.0);
    return color / (1.0 + ZfxExpansion * ZfxMax(color));
}

float ZfxLinearDepth(float2 uv) { return LinearEyeDepth(ZFX_POINT(_ZfxDepth, uv).r, _ZBufferParams); }

float ZfxHalfLinearDepth(float2 uv) { return ZFX_POINT(_ZfxHalfDepth, uv).r; }

bool ZfxIsSky(float linearDepth) { return linearDepth > _ZfxSky.x; }

bool ZfxIsHidden(float linearDepth) { return linearDepth <= _ProjectionParams.y * 1.001; }

bool ZfxIsEmpty(float linearDepth) { return ZfxIsSky(linearDepth) || ZfxIsHidden(linearDepth); }

float3 ZfxViewPosition(float2 uv, float linearDepth)
{
    float4 unproject = _ZfxUnproject[ZFX_EYE];
    float2 ndc = uv * 2.0 - 1.0;
    return float3((ndc * unproject.xy + unproject.zw) * linearDepth, linearDepth);
}

float3 ZfxProject(float3 viewPosition)
{
    float4 unproject = _ZfxUnproject[ZFX_EYE];
    float depth = max(viewPosition.z, 1e-4);
    float2 ndc = (viewPosition.xy / depth - unproject.zw) / unproject.xy;
    return float3(ndc * 0.5 + 0.5, 1.0 / depth);
}

float3 ZfxToWorldDirection(float3 viewDirection)
{
    return mul((float3x3)_ZfxCameraToWorld[ZFX_EYE], float3(viewDirection.xy, -viewDirection.z));
}

float3 ZfxToViewDirection(float3 worldDirection)
{
    float3 view = mul((float3x3)_ZfxWorldToCamera[ZFX_EYE], worldDirection);
    return float3(view.xy, -view.z);
}

float3 ZfxToWorldPosition(float3 viewPosition)
{
    return mul(_ZfxCameraToWorld[ZFX_EYE], float4(viewPosition.xy, -viewPosition.z, 1.0)).xyz;
}

float ZfxNoise(float2 pixel, float frame)
{
    pixel += 5.588238 * fmod(frame, 64.0);
    return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
}

float2 ZfxNoise2(float2 pixel, float frame)
{
    return float2(ZfxNoise(pixel, frame), ZfxNoise(pixel.yx + 47.31, frame + 19.0));
}

float ZfxHash(float2 value)
{
    float3 p = frac(value.xyx * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float ZfxValueNoise(float2 position)
{
    float2 cell = floor(position);
    float2 blend = frac(position);
    blend = blend * blend * (3.0 - 2.0 * blend);
    float bottom = lerp(ZfxHash(cell), ZfxHash(cell + float2(1.0, 0.0)), blend.x);
    float top = lerp(ZfxHash(cell + float2(0.0, 1.0)), ZfxHash(cell + float2(1.0, 1.0)), blend.x);
    return lerp(bottom, top, blend.y);
}

float ZfxAwayFromPlayers(float3 world)
{
    float away = 1.0;
    for (int i = 0; i < (int)_ZfxPlayerCount; i++)
    {
        float reach = _ZfxPlayers[i].w;
        away = min(away, saturate((length(world - _ZfxPlayers[i].xyz) - reach * 0.8) / (reach * 0.2)));
    }
    return away;
}

float2 ZfxPanoramaUv(float3 direction)
{
    float longitude = atan2(direction.x, direction.z) * (0.5 * INV_PI) + 0.5 + _ZfxSky.z;
    return float2(frac(longitude), saturate(asin(clamp(direction.y, -1.0, 1.0)) * INV_PI + 0.5));
}

float3 ZfxSkyLight(float3 direction, float level)
{
    float2 uv = ZfxPanoramaUv(direction);
    return ZfxExpand(SAMPLE_TEXTURE2D_LOD(_ZfxSkyMap, sampler_TrilinearRepeat, float2(uv.x, clamp(uv.y, 0.02, 0.98)), level).rgb) * _ZfxSky.y;
}

#endif
