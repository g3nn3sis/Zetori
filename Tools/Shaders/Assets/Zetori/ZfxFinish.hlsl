// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZFX_FINISH_INCLUDED
#define ZFX_FINISH_INCLUDED

#include "ZfxCommon.hlsl"

float4 ZfxShrinkFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 offset = _ZfxSize.zw * 0.5;
    float3 color = ZFX_LINEAR(_ZfxSource, input.uv + offset * float2(-1.0, -1.0)).rgb;
    color += ZFX_LINEAR(_ZfxSource, input.uv + offset * float2(1.0, -1.0)).rgb;
    color += ZFX_LINEAR(_ZfxSource, input.uv + offset * float2(-1.0, 1.0)).rgb;
    color += ZFX_LINEAR(_ZfxSource, input.uv + offset).rgb;
    return float4(color * 0.25, 1.0);
}

float3 ZfxBloomSample(float2 uv)
{
    float3 color = ZfxExpand(ZFX_LINEAR(_ZfxSource, uv).rgb);
    float peak = ZfxMax(color);
    float knee = _ZfxBloomSettings.y;
    float soft = clamp(peak - _ZfxBloomSettings.x + knee, 0.0, 2.0 * knee);
    soft = soft * soft / (4.0 * knee + 1e-4);
    color *= max(soft, peak - _ZfxBloomSettings.x) / max(peak, 1e-4);
    return min(color, 5.0) / (1.0 + ZfxLuma(color));
}

float4 ZfxBloomFilterFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 texel = _ZfxSize.zw;
    float3 color = ZfxBloomSample(input.uv + texel * float2(-1.0, -1.0));
    color += ZfxBloomSample(input.uv + texel * float2(1.0, -1.0));
    color += ZfxBloomSample(input.uv + texel * float2(-1.0, 1.0));
    color += ZfxBloomSample(input.uv + texel);
    color *= 0.25;
    return float4(color / max(1.0 - ZfxLuma(color), 0.08), 1.0);
}

float4 ZfxBloomDownFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 texel = _ZfxTargetSize.zw;
    float3 center = ZFX_LINEAR(_ZfxSource, input.uv).rgb * 4.0;
    center += ZFX_LINEAR(_ZfxSource, input.uv + texel * float2(-1.0, -1.0)).rgb;
    center += ZFX_LINEAR(_ZfxSource, input.uv + texel * float2(1.0, -1.0)).rgb;
    center += ZFX_LINEAR(_ZfxSource, input.uv + texel * float2(-1.0, 1.0)).rgb;
    center += ZFX_LINEAR(_ZfxSource, input.uv + texel).rgb;
    return float4(center / 8.0, 1.0);
}

float4 ZfxBloomUpFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 texel = _ZfxTargetSize.zw;
    float3 wide = ZFX_LINEAR(_ZfxBloom, input.uv + texel * float2(-2.0, 0.0)).rgb;
    wide += ZFX_LINEAR(_ZfxBloom, input.uv + texel * float2(2.0, 0.0)).rgb;
    wide += ZFX_LINEAR(_ZfxBloom, input.uv + texel * float2(0.0, -2.0)).rgb;
    wide += ZFX_LINEAR(_ZfxBloom, input.uv + texel * float2(0.0, 2.0)).rgb;
    wide += 2.0 * ZFX_LINEAR(_ZfxBloom, input.uv + texel * float2(-1.0, 1.0)).rgb;
    wide += 2.0 * ZFX_LINEAR(_ZfxBloom, input.uv + texel).rgb;
    wide += 2.0 * ZFX_LINEAR(_ZfxBloom, input.uv + texel * float2(1.0, -1.0)).rgb;
    wide += 2.0 * ZFX_LINEAR(_ZfxBloom, input.uv - texel).rgb;
    return float4(lerp(ZFX_LINEAR(_ZfxSource, input.uv).rgb, wide / 12.0, _ZfxBloomSettings.w), 1.0);
}

float4 ZfxRaysFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float4 sun = _ZfxSunUv[ZFX_EYE];
    if (sun.z <= 0.0) return 0.0;
    int samples = (int)_ZfxRaySettings.w;
    float2 toward = (sun.xy - input.uv) * _ZfxRaySettings.y;
    float jitter = ZfxNoise(input.positionCS.xy, _ZfxFrame.x);
    float aspect = _ZfxSize.x * _ZfxSize.w;
    float light = 0.0;
    float weight = 1.0;
    float total = 0.0;
    for (int i = 0; i < samples; i++)
    {
        float2 uv = input.uv + toward * ((i + jitter) / samples);
        float inside = all(uv > 0.0) && all(uv < 1.0) ? 1.0 : 0.0;
        float open = ZfxIsSky(ZfxHalfLinearDepth(uv)) ? 1.0 : 0.0;
        float2 away = (uv - sun.xy) * float2(aspect, 1.0);
        float bright = saturate(ZfxLuma(ZFX_LINEAR(_ZfxSource, uv).rgb) * 1.7 - 0.45);
        light += open * inside * weight * bright * exp(-dot(away, away) * 7.0);
        total += weight;
        weight *= _ZfxRaySettings.z;
    }
    return light / total * sun.z;
}

float ZfxBlurSize(float depth)
{
    float focus = _ZfxFocus.x;
    float circle = abs(depth - focus) / max(depth, 0.05) * _ZfxFocus.y;
    return clamp((circle - 0.04) * _ZfxFocus.z, 0.0, _ZfxFocus.z);
}

float4 ZfxFocusFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float centerDepth = ZfxLinearDepth(input.uv);
    float centerSize = ZfxBlurSize(centerDepth);
    float3 color = ZfxExpand(ZFX_POINT(_ZfxSource, input.uv).rgb);
    float total = 1.0;
    float angle = ZfxNoise(input.positionCS.xy, 0.0) * TWO_PI;
    float radius = 0.7;
    for (int i = 0; i < 44 && radius < _ZfxFocus.z; i++)
    {
        float2 uv = input.uv + float2(cos(angle), sin(angle)) * _ZfxSize.zw * radius;
        float3 value = ZfxExpand(ZFX_LINEAR(_ZfxSource, uv).rgb);
        float depth = ZfxLinearDepth(uv);
        float size = ZfxBlurSize(depth);
        if (depth > centerDepth) size = clamp(size, 0.0, centerSize * 2.0);
        float share = smoothstep(radius - 0.5, radius + 0.5, size);
        color += lerp(color / total, value, share);
        total += 1.0;
        angle += 2.39996323;
        radius += _ZfxFocus.z * 0.55 / (radius + 1.0) * 0.32;
    }
    return float4(ZfxCompress(color / total), 1.0);
}

float4 ZfxMotionFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float depth = min(ZfxLinearDepth(input.uv), _ZfxSky.x);
    float3 world = ZfxToWorldPosition(ZfxViewPosition(input.uv, depth));
    float4 clip = mul(_ZfxPreviousViewProjection[ZFX_EYE], float4(world, 1.0));
    float3 color = ZFX_POINT(_ZfxSource, input.uv).rgb;
    if (clip.w <= 0.0) return float4(color, 1.0);
    float2 motion = (input.uv - (clip.xy / clip.w * 0.5 + 0.5)) * _ZfxFocus.w;
    float speed = length(motion);
    motion *= min(speed, 0.045) / max(speed, 1e-5);
    float jitter = ZfxNoise(input.positionCS.xy, _ZfxFrame.x) - 0.5;
    float3 sum = 0.0;
    for (int i = 0; i < 9; i++) sum += ZFX_LINEAR(_ZfxSource, input.uv + motion * ((i + jitter) / 8.0 - 0.5)).rgb;
    return float4(sum / 9.0, 1.0);
}

float3 ZfxGrade(float3 color)
{
    float size = _ZfxFinish.w;
    float3 encoded = saturate(LinearToSRGB(saturate(color))) * (size - 1.0);
    float slice = floor(encoded.b);
    float2 texel = float2(1.0 / (size * size), 1.0 / size);
    float2 uv = (encoded.rg + 0.5) * texel;
    float3 low = SAMPLE_TEXTURE2D_LOD(_ZfxLut, sampler_LinearClamp, uv + float2(slice / size, 0.0), 0).rgb;
    float3 high = SAMPLE_TEXTURE2D_LOD(_ZfxLut, sampler_LinearClamp, uv + float2(min(slice + 1.0, size - 1.0) / size, 0.0), 0).rgb;
    return lerp(low, high, encoded.b - slice);
}

float ZfxOutline(float2 uv)
{
    float2 texel = _ZfxSize.zw * _ZfxStyle.y;
    float center = ZfxLinearDepth(uv);
    float left = ZfxLinearDepth(uv - float2(texel.x, 0.0));
    float right = ZfxLinearDepth(uv + float2(texel.x, 0.0));
    float down = ZfxLinearDepth(uv - float2(0.0, texel.y));
    float up = ZfxLinearDepth(uv + float2(0.0, texel.y));
    float bend = abs(left + right - 2.0 * center) + abs(down + up - 2.0 * center);
    float edge = smoothstep(0.04, 0.12, bend / max(min(center, min(min(left, right), min(down, up))), 0.05));
    return edge * saturate(1.5 - center / 60.0);
}

float ZfxShaftLight(float2 uv)
{
    float depth = min(ZfxLinearDepth(uv), _ZfxShaft.y);
    float2 position = uv * _ZfxShaftSteps.yz - 0.5;
    float2 base = floor(position);
    float2 blend = position - base;
    float light = 0.0;
    float total = 0.0;
    for (int i = 0; i < 4; i++)
    {
        float2 offset = float2(i & 1, i >> 1);
        float2 corner = (base + offset + 0.5) / _ZfxShaftSteps.yz;
        float2 bilinear = lerp(1.0 - blend, blend, offset);
        float weight = (bilinear.x * bilinear.y + 0.001) / (0.0005 + abs(min(ZfxHalfLinearDepth(corner), _ZfxShaft.y) - depth) / depth);
        light += ZFX_POINT(_ZfxShafts, corner).r * weight;
        total += weight;
    }
    return light / total;
}

float4 ZfxFinishFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 uv = input.uv;
    float2 fromCenter = uv - 0.5;
    float3 color = ZFX_POINT(_ZfxSource, uv).rgb;
    if (_ZfxLens.x > 0.0)
    {
        float2 shift = fromCenter * dot(fromCenter, fromCenter) * _ZfxLens.x * 0.05;
        color.r = ZFX_LINEAR(_ZfxSource, uv - shift).r;
        color.b = ZFX_LINEAR(_ZfxSource, uv + shift).b;
    }
    if (_ZfxFinish.x > 0.0)
    {
        float3 left = ZFX_POINT(_ZfxSource, uv - float2(_ZfxSize.z, 0.0)).rgb;
        float3 right = ZFX_POINT(_ZfxSource, uv + float2(_ZfxSize.z, 0.0)).rgb;
        float3 down = ZFX_POINT(_ZfxSource, uv - float2(0.0, _ZfxSize.w)).rgb;
        float3 up = ZFX_POINT(_ZfxSource, uv + float2(0.0, _ZfxSize.w)).rgb;
        float3 low = min(color, min(min(left, right), min(down, up)));
        float3 high = max(color, max(max(left, right), max(down, up)));
        float amount = sqrt(saturate(min(ZfxMax(low), 1.0 - ZfxMax(high)) / max(ZfxMax(high), 1e-3)));
        float weight = amount * lerp(-0.05, -0.2, _ZfxFinish.x);
        color = lerp(color, saturate((color + (left + right + down + up) * weight) / (1.0 + 4.0 * weight)), saturate(_ZfxFinish.x * 4.0));
    }
    float3 light = ZfxExpand(color);
    if (_ZfxFinish.y != 0.0 || _ZfxBloomSettings.z > 0.0)
    {
        float3 bloom = ZFX_LINEAR(_ZfxBloom, uv).rgb;
        light += bloom * _ZfxBloomTint.rgb * _ZfxBloomSettings.z;
    }
    if (_ZfxRaySettings.x > 0.0) light += ZFX_LINEAR(_ZfxRays, uv).r * _ZfxSunColor.rgb * _ZfxRaySettings.x;
    if (_ZfxShaft.x > 0.0) light += ZfxShaftLight(uv) * _ZfxSunColor.rgb * _ZfxShaft.x;
    color = ZfxCompress(light);
    if (_ZfxStyle.x > 0.0) color = lerp(color, _ZfxStyleColor.rgb, ZfxOutline(uv) * _ZfxStyle.x);
    color = ZfxGrade(color);
    if (_ZfxStyle.z > 1.0)
    {
        float luma = max(ZfxLuma(color), 1e-3);
        float level = sqrt(luma) * _ZfxStyle.z;
        float stepped = max(floor(level) + smoothstep(0.42, 0.58, frac(level)), 0.45) / _ZfxStyle.z;
        color *= stepped * stepped / luma;
    }
    float vignette = smoothstep(0.85, 0.85 - _ZfxLens.z, length(fromCenter * float2(1.15, 1.0)) * 1.1);
    color *= lerp(1.0, vignette, _ZfxLens.y);
    float noise = ZfxHash(input.positionCS.xy + _ZfxFrame.w) - 0.5;
    float brightness = ZfxLuma(color);
    color += noise * _ZfxLens.w * 0.16 * sqrt(saturate(brightness)) * (1.0 - brightness * 0.6);
    float3 encoded = LinearToSRGB(saturate(color)) + noise * _ZfxFinish.z / 255.0;
    return float4(SRGBToLinear(saturate(encoded)), 1.0);
}

float ZfxEdgeLuma(float2 uv) { return sqrt(ZfxLuma(ZFX_LINEAR(_ZfxSource, uv).rgb)); }

float4 ZfxSmoothFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 texel = _ZfxSize.zw;
    float2 uv = input.uv;
    float3 center = ZFX_POINT(_ZfxSource, uv).rgb;
    float middle = sqrt(ZfxLuma(center));
    float northWest = ZfxEdgeLuma(uv + texel * float2(-0.5, 0.5));
    float northEast = ZfxEdgeLuma(uv + texel * float2(0.5, 0.5));
    float southWest = ZfxEdgeLuma(uv + texel * float2(-0.5, -0.5));
    float southEast = ZfxEdgeLuma(uv + texel * float2(0.5, -0.5));
    float low = min(middle, min(min(northWest, northEast), min(southWest, southEast)));
    float high = max(middle, max(max(northWest, northEast), max(southWest, southEast)));
    if (high - low < max(0.035, high * 0.11)) return float4(center, 1.0);
    float2 direction = float2(southWest + southEast - northWest - northEast, northWest + southWest - northEast - southEast);
    float reduce = max((northWest + northEast + southWest + southEast) * 0.03125, 0.0078125);
    direction = clamp(direction / (min(abs(direction.x), abs(direction.y)) + reduce), -8.0, 8.0) * texel;
    float3 near = 0.5 * (ZFX_LINEAR(_ZfxSource, uv - direction * (1.0 / 6.0)).rgb + ZFX_LINEAR(_ZfxSource, uv + direction * (1.0 / 6.0)).rgb);
    float3 far = near * 0.5 + 0.25 * (ZFX_LINEAR(_ZfxSource, uv - direction * 0.5).rgb + ZFX_LINEAR(_ZfxSource, uv + direction * 0.5).rgb);
    float luma = sqrt(ZfxLuma(far));
    return float4(luma < low || luma > high ? near : far, 1.0);
}

float4 ZfxCopyFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    return ZFX_POINT(_ZfxSource, input.uv);
}

#endif
