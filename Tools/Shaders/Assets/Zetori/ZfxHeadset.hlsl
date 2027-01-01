// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZFX_HEADSET_INCLUDED
#define ZFX_HEADSET_INCLUDED

#include "ZfxLighting.hlsl"
#include "ZfxShafts.hlsl"
#include "ZfxFinish.hlsl"

struct ZfxShaded
{
    float3 filter : SV_Target0;
    float3 gain : SV_Target1;
    float3 veil : SV_Target2;
    float3 picture : SV_Target3;
};

float ZfxHeadroom(float peak) { return lerp(1.0, 0.16, smoothstep(0.4, 0.9, peak)); }

float3 ZfxGuessAlbedo(float3 source, float peak) { return saturate(source / max(peak, 0.05)) * saturate(0.25 + peak * 0.9); }

void ZfxPutBehind(inout ZfxShaded shaded, float4 veil)
{
    shaded.filter *= 1.0 - veil.a;
    shaded.gain *= 1.0 - veil.a;
    shaded.veil = ZfxVeil(shaded.veil, veil);
}

void ZfxShadeSurface(inout ZfxShaded shaded, float2 uv, float depth, float3 source)
{
    float4 light = ZFX_POINT(_ZfxLight, uv);
    float3 shade = ZFX_POINT(_ZfxShadow, uv).rgb;
    float shadow = shade.r;
    float3 normal = normalize(ZFX_POINT(_ZfxHalfNormal, uv).xyz * 2.0 - 1.0 + float3(0.0, 1e-5, 0.0));
    float4 reflection = ZFX_POINT(_ZfxReflection, uv);
    float3 world = ZfxToWorldPosition(ZfxViewPosition(uv, depth));
    float peak = ZfxMax(source);
    float3 albedo = ZfxGuessAlbedo(source, peak);
    float headroom = ZfxHeadroom(peak);
    float fade = saturate(1.0 - depth / _ZfxLighting.w);
    if (_ZfxCloudShade.x > 0.0) shadow *= ZfxCloudShade(world);
    float occlusion = lerp(1.0, pow(saturate(light.a), _ZfxLighting.z), _ZfxLighting.x * fade);
    float lit = saturate(dot(normal, _ZfxSunDirection.xyz));

    float3 above = ZfxSkyLight(normalize(normal + float3(0.0, 0.35, 0.0)), 6.0);
    float3 tint = lerp(1.0, above / max(ZfxLuma(above), 0.02), 0.5) * lerp(0.45, 1.08, saturate(ZfxLuma(above) * 1.6));
    shaded.filter = occlusion * lerp(1.0, tint, _ZfxRelight.x * shade.g);
    shaded.filter *= 1.0 - float3(0.77, 0.72, 0.62) * ((1.0 - shadow) * saturate(lit * 2.0) * _ZfxSunDirection.w);
    float moody = saturate((source.b - max(source.r, source.g)) / max(source.b, 0.02) * 2.2) * _ZfxFuse.z;
    shaded.filter *= lerp(1.0, float3(0.62, 0.56, 0.27), moody);
    shaded.gain = _ZfxSunColor.rgb * (lit * shadow * smoothstep(0.12, 0.5, peak) * _ZfxSunColor.a * 1.8 * lerp(occlusion, 1.0, 0.5));
    shaded.gain += light.rgb * fade;

    float still = _ZfxMatter.x + _ZfxMatter.y > 0.0 ? ZfxAwayFromPlayers(world) : 0.0;
    float near = _ZfxMatter.y * still * smoothstep(16.0, 3.0, depth) * smoothstep(0.98, 0.75, peak);
    float relief = lerp(1.0, ZfxRelief(world, normal, ZfxGrain(world, normal), shadow * saturate(_ZfxSunDirection.w * 2.0)), near);
    shaded.filter *= relief;
    shaded.gain *= relief;
    float leaf = _ZfxMatter.x * still * ZfxLeaf(albedo) * _ZfxSunDirection.w * lerp(1.0, 0.12, smoothstep(0.75, 0.97, normal.y));
    if (leaf > 0.001)
    {
        float3 view = normalize(world - _ZfxCameraToWorld[ZFX_EYE]._m03_m13_m23);
        float through = pow(saturate(dot(view, _ZfxSunDirection.xyz)), 5.0) * 1.3 + saturate(0.25 - dot(normal, _ZfxSunDirection.xyz)) * 0.3;
        shaded.gain += float3(1.0, 0.92, 0.42) * _ZfxSunColor.rgb * (leaf * through * ZfxSunReach(world + _ZfxSunDirection.xyz * 0.9) * 2.2 / headroom);
    }
    ZfxPutBehind(shaded, float4(reflection.rgb * lerp(1.0, albedo, 0.25), reflection.a));
}

float3 ZfxBrighten(float2 uv)
{
    float glow = 0.0;
    if (_ZfxRaySettings.x > 0.0) glow += ZFX_LINEAR(_ZfxRays, uv).r * _ZfxRaySettings.x;
    if (_ZfxShaft.x > 0.0) glow += ZfxShaftLight(uv) * _ZfxShaft.x;
    if (_ZfxAir.y > 0.0) glow += ZfxDust(uv, _ZfxHalfSize.w) * _ZfxAir.y;
    return glow * _ZfxSunColor.rgb;
}

float3 ZfxShine(float3 source, float3 filter, float3 gain, float3 veil)
{
    float peak = ZfxMax(source);
    return ZfxExpand(source) * filter + ZfxGuessAlbedo(source, peak) * ZfxHeadroom(peak) * gain + veil;
}

ZfxShaded ZfxShadeFragment(ZfxVaryings input)
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    ZfxShaded shaded;
    shaded.filter = 1.0;
    shaded.gain = 0.0;
    shaded.veil = 0.0;
    shaded.picture = 0.0;
    float2 uv = input.uv;
    float depth = ZfxHalfLinearDepth(uv);
    if (ZfxIsHidden(depth)) return shaded;
    float3 source = ZFX_POINT(_ZfxSource, uv).rgb;
    bool sky = ZfxIsSky(depth);
    if (!sky) ZfxShadeSurface(shaded, uv, depth, source);
    float air = sky ? 1.0 : ZFX_POINT(_ZfxShadow, uv).b;
    if (_ZfxAir.x > 0.0 && !sky) ZfxPutBehind(shaded, ZfxHaze(uv, depth, air));
    if (_ZfxFog.x > 0.0) ZfxPutBehind(shaded, ZfxMist(uv, depth, air));
    if (_ZfxRoom.x > 0.0) ZfxPutBehind(shaded, ZfxRoomAir(uv, depth));
    if (_ZfxLampSettings.x > 0.5) shaded.veil += ZfxLampMist(uv, depth);
    shaded.picture = ZfxCompress(ZfxShine(source, shaded.filter, shaded.gain, shaded.veil));
    shaded.veil += ZfxBrighten(uv);
    return shaded;
}

float2 ZfxShadedSpot(float2 uv, float depth)
{
    float2 position = uv * _ZfxHalfSize.xy - 0.5;
    float2 base = floor(position);
    float2 blend = position - base;
    float4 depths = GATHER_RED_TEXTURE2D_X(_ZfxHalfDepth, sampler_PointClamp, (base + 1.0) * _ZfxHalfSize.zw);
    float4 across = float4(1.0 - blend.x, blend.x, blend.x, 1.0 - blend.x);
    float4 along = float4(blend.y, blend.y, 1.0 - blend.y, 1.0 - blend.y);
    float4 weights = (across * along + 0.001) / (0.0005 + abs(depths - depth) / depth);
    weights /= dot(weights, 1.0);
    return (base + 0.5 + float2(weights.y + weights.z, weights.x + weights.y)) * _ZfxHalfSize.zw;
}

float3 ZfxSmoothEdge(float2 uv, float4 lumas, float low, float high)
{
    float2 texel = _ZfxSize.zw;
    float2 direction = float2(lumas.z - lumas.w, lumas.y - lumas.x);
    direction = clamp(direction / (min(abs(direction.x), abs(direction.y)) + max(dot(lumas, 0.03125), 0.0078125)), -8.0, 8.0) * texel;
    float3 near = 0.5 * (ZFX_LINEAR(_ZfxSource, uv - direction * (1.0 / 6.0)).rgb + ZFX_LINEAR(_ZfxSource, uv + direction * (1.0 / 6.0)).rgb);
    float3 far = near * 0.5 + 0.25 * (ZFX_LINEAR(_ZfxSource, uv - direction * 0.5).rgb + ZFX_LINEAR(_ZfxSource, uv + direction * 0.5).rgb);
    float luma = sqrt(ZfxLuma(far));
    return luma < low || luma > high ? near : far;
}

float3 ZfxClean(float2 uv, float3 center)
{
    float2 texel = _ZfxSize.zw;
    float3 left = ZFX_POINT(_ZfxSource, uv - float2(texel.x, 0.0)).rgb;
    float3 right = ZFX_POINT(_ZfxSource, uv + float2(texel.x, 0.0)).rgb;
    float3 down = ZFX_POINT(_ZfxSource, uv - float2(0.0, texel.y)).rgb;
    float3 up = ZFX_POINT(_ZfxSource, uv + float2(0.0, texel.y)).rgb;
    float4 lumas = sqrt(float4(ZfxLuma(left), ZfxLuma(right), ZfxLuma(down), ZfxLuma(up)));
    float middle = sqrt(ZfxLuma(center));
    float low = min(middle, min(min(lumas.x, lumas.y), min(lumas.z, lumas.w)));
    float high = max(middle, max(max(lumas.x, lumas.y), max(lumas.z, lumas.w)));
    float3 least = min(center, min(min(left, right), min(down, up)));
    float3 most = max(center, max(max(left, right), max(down, up)));
    float amount = sqrt(saturate(min(ZfxMax(least), 1.0 - ZfxMax(most)) / max(ZfxMax(most), 1e-3)));
    float weight = amount * lerp(-0.05, -0.2, _ZfxFinish.x);
    float3 clean = lerp(center, saturate((center + (left + right + down + up) * weight) / (1.0 + 4.0 * weight)), saturate(_ZfxFinish.x * 4.0));
    [branch]
    if (_ZfxFuse.y > 0.5 && high - low > max(0.05, high * 0.16)) clean = ZfxSmoothEdge(uv, lumas, low, high);
    return clean;
}

float4 ZfxFuseFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 uv = input.uv;
    float3 source = ZFX_POINT(_ZfxSource, uv).rgb;
    float depth = ZfxLinearDepth(uv);
    if (ZfxIsHidden(depth)) return float4(source, 1.0);
    if (_ZfxFinish.x + _ZfxFuse.y > 0.0) source = ZfxClean(uv, source);
    float3 light = ZfxExpand(source);
    if (_ZfxFuse.x > 0.5)
    {
        float2 spot = ZfxShadedSpot(uv, depth);
        light = ZfxShine(source, ZFX_LINEAR(_ZfxFilter, spot).rgb, ZFX_LINEAR(_ZfxGain, spot).rgb, ZFX_LINEAR(_ZfxVeil, spot).rgb);
    }
    if (_ZfxBloomSettings.z > 0.0) light += ZFX_LINEAR(_ZfxBloom, uv).rgb * _ZfxBloomSettings.z;
    if (_ZfxEye.x > 0.0) light *= exp2(ZfxMeterRead(0.5).x * _ZfxEye.x);
    return ZfxDevelop(light, uv, input.positionCS.xy);
}

#endif
