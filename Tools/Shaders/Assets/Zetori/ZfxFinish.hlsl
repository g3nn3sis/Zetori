// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZFX_FINISH_INCLUDED
#define ZFX_FINISH_INCLUDED

#include "ZfxMatter.hlsl"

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

float2 ZfxMeterRead(float2 uv)
{
#if defined(UNITY_STEREO_INSTANCING_ENABLED)
    return SAMPLE_TEXTURE2D_ARRAY_LOD(_ZfxMeter, sampler_PointClamp, uv, 0, 0).rg;
#else
    return SAMPLE_TEXTURE2D_LOD(_ZfxMeter, sampler_PointClamp, uv, 0).rg;
#endif
}

float ZfxBlurSize(float depth, float focus)
{
    float circle = min(abs(depth - focus) / max(depth, 0.05), 1.5) * _ZfxFocus.y;
    return clamp((circle - 0.04) * _ZfxFocus.z, 0.0, _ZfxFocus.z);
}

float4 ZfxFocusFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float centerDepth = ZfxLinearDepth(input.uv);
    float focus = exp2(ZfxMeterRead(0.5).y);
    float centerSize = ZfxBlurSize(centerDepth, focus);
    float3 color = ZfxExpand(ZFX_POINT(_ZfxSource, input.uv).rgb);
    float total = 1.0;
    float angle = ZfxNoise(input.positionCS.xy, 0.0) * TWO_PI;
    float radius = 0.7;
    for (int i = 0; i < 44 && radius < _ZfxFocusPull.y + 0.5; i++)
    {
        float2 uv = input.uv + float2(cos(angle), sin(angle)) * _ZfxSize.zw * radius;
        float3 value = ZfxExpand(ZFX_LINEAR(_ZfxSoft, uv).rgb);
        float depth = ZfxLinearDepth(uv);
        float size = ZfxBlurSize(depth, focus);
        if (depth > centerDepth) size = clamp(size, 0.0, centerSize * 2.0);
        float share = smoothstep(radius - 0.5, radius + 0.5, size);
        color += lerp(color / total, value, share);
        total += 1.0;
        angle += 2.39996323;
        radius += _ZfxFocus.z * 0.55 / (radius + 1.0) * 0.32;
    }
    return float4(ZfxCompress(color / total), 1.0);
}

float2 ZfxMotionFrom(float2 uv, float3 before)
{
    float4 clip = mul(_ZfxPreviousViewProjection[ZFX_EYE], float4(before, 1.0));
    return clip.w > 0.0 ? (uv - (clip.xy / clip.w * 0.5 + 0.5)) * _ZfxFocus.w : 0.0;
}

float2 ZfxMotionAt(float2 uv, float depth, bool player)
{
    float3 world = ZfxToWorldPosition(ZfxViewPosition(uv, min(depth, _ZfxSky.x)));
    float2 motion = ZfxMotionFrom(uv, world);
    float longest = min(length(motion), 0.045);
    if (player) motion = ZfxMotionFrom(uv, world - ZfxPlayerMove(world));
    float speed = length(motion);
    return motion * (min(speed, longest) / max(speed, 1e-5));
}

float4 ZfxMotionFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float depth = ZfxLinearDepth(input.uv);
    float3 color = ZFX_POINT(_ZfxSource, input.uv).rgb;
    bool player = ZfxIsPlayer(input.uv, depth);
    float2 motion = ZfxMotionAt(input.uv, depth, player);
    float speed = length(motion);
    if (speed < 0.5 * _ZfxSize.w) return float4(color, 1.0);
    float jitter = ZfxNoise(input.positionCS.xy, _ZfxFrame.x) - 0.5;
    float3 sum = color * 0.01;
    float total = 0.01;
    bool watches = !player && _ZfxPlayerCount > 0.5;
    for (int i = 0; i < 9; i++)
    {
        float2 uv = input.uv + motion * ((i + jitter) / 8.0 - 0.5);
        float weight = 1.0;
        [branch]
        if (watches)
        {
            float near = ZfxLinearDepth(uv);
            if (near < depth * 0.98 && ZfxIsPlayer(uv, near)) weight = saturate(length(ZfxMotionAt(uv, near, true)) / speed);
        }
        sum += ZFX_LINEAR(_ZfxSource, uv).rgb * weight;
        total += weight;
    }
    return float4(sum / total, 1.0);
}

float ZfxStops(float3 light) { return log2(ZfxLuma(light) + 0.01); }

float4 ZfxClarityReadFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 sum = 0.0;
    for (int i = 0; i < 4; i++)
    {
        float stops = ZfxStops(ZfxExpand(ZFX_LINEAR(_ZfxSource, input.uv + (float2(i & 1, i >> 1) * 2.0 - 1.0) * _ZfxSize.zw).rgb));
        sum += float2(stops, stops * stops);
    }
    return float4(sum * 0.25, 0.0, 1.0);
}

float4 ZfxClarityFitFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 sum = 0.0;
    float total = 0.0;
    for (int y = -3; y <= 3; y++)
    {
        for (int x = -3; x <= 3; x++)
        {
            float weight = exp(-(x * x + y * y) * 0.12);
            sum += ZFX_LINEAR(_ZfxSource, input.uv + float2(x, y) * 2.0 * _ZfxTargetSize.zw).rg * weight;
            total += weight;
        }
    }
    sum /= total;
    float spread = max(sum.y - sum.x * sum.x, 0.0);
    float follows = spread / (spread + 0.3);
    return float4(follows, sum.x * (1.0 - follows), 0.0, 1.0);
}

float ZfxClarity(float2 uv, float3 light)
{
    float2 texel = _ZfxSize.zw * 4.0;
    float2 fit = ZFX_LINEAR(_ZfxClarityFit, uv + texel * float2(0.5, 0.5)).rg + ZFX_LINEAR(_ZfxClarityFit, uv + texel * float2(-0.5, 0.5)).rg;
    fit += ZFX_LINEAR(_ZfxClarityFit, uv + texel * float2(0.5, -0.5)).rg + ZFX_LINEAR(_ZfxClarityFit, uv - texel * 0.5).rg;
    fit *= 0.25;
    float stops = ZfxStops(light);
    return exp2(clamp((stops - fit.x * stops - fit.y) * _ZfxRoom.w, -0.9, 0.6));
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

float ZfxDust(float2 uv, float texel)
{
    float3 eye = _ZfxCameraToWorld[ZFX_EYE]._m03_m13_m23;
    float3 ray = ZfxToWorldPosition(ZfxViewPosition(uv, min(ZfxLinearDepth(uv), 9.0))) - eye;
    float reach = length(ray);
    float3 direction = ray / max(reach, 1e-4);
    float time = _ZfxFrame.y;
    const float size = 0.5;
    float3 drift = float3(0.05, -0.018, 0.034) * time;
    float3 start = (eye - drift) / size;
    float3 cell = floor(start);
    float3 forward = sign(direction);
    float3 per = 1.0 / max(abs(direction), 1e-5);
    float3 next = (forward > 0.0 ? 1.0 - frac(start) : frac(start)) * per;
    float pixel = _ZfxUnproject[ZFX_EYE].y * 2.0 * texel;
    float light = 0.0;
    for (int i = 0; i < (int)_ZfxAir.z; i++)
    {
        float chance = ZfxHash(cell.xy + cell.z * 37.17);
        if (chance > 0.45)
        {
            float2 more = float2(ZfxHash(cell.zy + cell.x * 11.3), ZfxHash(cell.xz + cell.y * 23.9));
            float3 inside = 0.25 + 0.5 * float3(frac(chance * 17.3), more);
            inside += sin(time * float3(0.31, 0.47, 0.39) + more.xyx * 40.0) * 0.12;
            float3 mote = (cell + inside) * size + drift;
            float3 offset = mote - eye;
            float along = dot(offset, direction);
            if (along > 0.35 && along < reach)
            {
                float grain = lerp(0.0011, 0.0024, more.x);
                float radius = max(grain, along * pixel * 0.75);
                float across = length(offset - direction * along) / radius;
                if (across < 2.2)
                {
                    float share = grain / radius;
                    light += exp(-across * across * 1.4) * share * sqrt(share) * ZfxSunReach(mote) * smoothstep(0.35, 0.9, along) * smoothstep(8.0, 4.0, along) * (0.55 + 0.45 * sin(time * 1.7 + more.y * 60.0));
                }
            }
        }
        float3 pick = next.x < next.y ? (next.x < next.z ? float3(1, 0, 0) : float3(0, 0, 1)) : (next.y < next.z ? float3(0, 1, 0) : float3(0, 0, 1));
        cell += pick * forward;
        next += pick * per;
    }
    float facing = saturate(dot(direction, _ZfxSunDirection.xyz) * 0.5 + 0.5);
    return light * (0.2 + 1.8 * facing * facing * facing);
}

float3 ZfxMeterSource(float2 uv)
{
#if defined(UNITY_STEREO_INSTANCING_ENABLED)
    return SAMPLE_TEXTURE2D_ARRAY_LOD(_ZfxSource, sampler_LinearClamp, uv, 0, 0).rgb;
#else
    return SAMPLE_TEXTURE2D_LOD(_ZfxSource, sampler_LinearClamp, uv, 0).rgb;
#endif
}

float ZfxFirstEyeDepth(float2 uv)
{
#if defined(UNITY_STEREO_INSTANCING_ENABLED)
    return LinearEyeDepth(SAMPLE_TEXTURE2D_ARRAY_LOD(_ZfxDepth, sampler_PointClamp, uv, 0, 0).r, _ZBufferParams);
#else
    return ZfxLinearDepth(uv);
#endif
}

float ZfxFindFocus()
{
    if (_ZfxFocus.x > 0.0) return log2(_ZfxFocus.x);
    float sum = 0.0;
    float total = 0.0;
    for (int y = -2; y <= 2; y++)
    {
        for (int x = -2; x <= 2; x++)
        {
            float2 offset = float2(x, y) * 0.03;
            float weight = exp(-dot(offset, offset) * 350.0);
            sum += log2(clamp(ZfxLinearDepth(0.5 + offset), 0.4, 60.0)) * weight;
            total += weight;
        }
    }
    return sum / total;
}

float4 ZfxMeterFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 shift = float2(ZfxNoise(float2(3.0, 5.0), _ZfxFrame.x), ZfxNoise(float2(11.0, 2.0), _ZfxFrame.x + 9.0));
    float sum = 0.0;
    float total = 0.0;
    for (int y = 0; y < 14; y++)
    {
        for (int x = 0; x < 14; x++)
        {
            float2 uv = (float2(x, y) + shift) / 14.0;
            float2 away = uv - 0.5;
            float weight = ZfxIsHidden(ZfxFirstEyeDepth(uv)) ? 0.0 : exp(-dot(away, away) * 3.0);
            sum += log2(ZfxLuma(ZfxMeterSource(uv)) + 0.012) * weight;
            total += weight;
        }
    }
    float wanted = clamp(log2(0.19) - sum / max(total, 1e-3), _ZfxEye.z, _ZfxEye.w);
    float2 now = float2(wanted, ZfxFindFocus());
    return float4(_ZfxMatter.w < 0.5 ? now : lerp(ZfxMeterRead(0.5), now, float2(_ZfxEye.y, _ZfxFocusPull.x)), 0.0, 1.0);
}

float3 ZfxToChroma(float3 color) { return float3(dot(color, float3(0.25, 0.5, 0.25)), dot(color, float3(0.5, 0.0, -0.5)), dot(color, float3(-0.25, 0.5, -0.25))); }

float3 ZfxFromChroma(float3 color) { return float3(color.x + color.y - color.z, color.x + color.z, color.x - color.y - color.z); }

float3 ZfxSharpHistory(float2 uv)
{
    float2 position = uv * _ZfxSize.xy;
    float2 center = floor(position - 0.5) + 0.5;
    float2 f = position - center;
    float2 w0 = f * (-0.5 + f * (1.0 - 0.5 * f));
    float2 w1 = 1.0 + f * f * (-2.5 + 1.5 * f);
    float2 w2 = f * (0.5 + f * (2.0 - 1.5 * f));
    float2 w3 = f * f * (-0.5 + 0.5 * f);
    float2 w12 = w1 + w2;
    float2 middle = (center + w2 / w12) * _ZfxSize.zw;
    float2 before = (center - 1.0) * _ZfxSize.zw;
    float2 after = (center + 2.0) * _ZfxSize.zw;
    float4 sum = float4(ZFX_LINEAR(_ZfxHistory, middle).rgb, 1.0) * (w12.x * w12.y);
    sum += float4(ZFX_LINEAR(_ZfxHistory, float2(before.x, middle.y)).rgb, 1.0) * (w0.x * w12.y);
    sum += float4(ZFX_LINEAR(_ZfxHistory, float2(after.x, middle.y)).rgb, 1.0) * (w3.x * w12.y);
    sum += float4(ZFX_LINEAR(_ZfxHistory, float2(middle.x, before.y)).rgb, 1.0) * (w12.x * w0.y);
    sum += float4(ZFX_LINEAR(_ZfxHistory, float2(middle.x, after.y)).rgb, 1.0) * (w12.x * w3.y);
    return max(sum.rgb / sum.a, 0.0);
}

float4 ZfxSteadyFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float3 color = ZFX_POINT(_ZfxSource, input.uv).rgb;
    if (_ZfxMatter.z < 0.5) return float4(color, 1.0);
    float3 current = ZfxToChroma(color);
    float3 mean = 0.0;
    float3 square = 0.0;
    float nearest = 1e9;
    float2 spot = input.uv;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            float2 uv = input.uv + float2(x, y) * _ZfxSize.zw;
            float3 value = ZfxToChroma(ZFX_POINT(_ZfxSource, uv).rgb);
            mean += value;
            square += value * value;
            float depth = ZfxLinearDepth(uv);
            if (depth >= nearest) continue;
            nearest = depth;
            spot = uv;
        }
    }
    mean /= 9.0;
    float3 spread = sqrt(max(square / 9.0 - mean * mean, 0.0)) * 1.15 + 0.002;
    float4 world = float4(ZfxToWorldPosition(ZfxViewPosition(spot, min(nearest, _ZfxSky.x))), 1.0);
    float4 now = mul(_ZfxSteadyNow, world);
    if (ZfxReadMatter(spot, nearest).player > 0.5) world.xyz -= ZfxPlayerMove(world.xyz);
    float4 then = mul(_ZfxSteadyBefore, world);
    if (then.w <= 0.0 || now.w <= 0.0) return float4(color, 1.0);
    float2 previous = input.uv - (now.xy / now.w - then.xy / then.w) * 0.5;
    if (any(previous < 0.0) || any(previous > 1.0)) return float4(color, 1.0);
    float3 history = ZfxToChroma(ZfxSharpHistory(previous));
    float3 offset = history - mean;
    float3 units = abs(offset / spread);
    float outside = max(units.x, max(units.y, units.z));
    history = outside > 1.0 ? mean + offset / outside : history;
    float keep = lerp(0.93, 0.78, saturate((outside - 1.0) * 0.35));
    float currentWeight = (1.0 - keep) / (1.0 + current.x);
    float historyWeight = keep / (1.0 + history.x);
    float3 steady = (current * currentWeight + history * historyWeight) / (currentWeight + historyWeight);
    return float4(max(ZfxFromChroma(steady), 0.0), 1.0);
}

float4 ZfxDevelop(float3 light, float2 uv, float2 pixel)
{
    float3 color = ZfxCompress(light);
    if (_ZfxStyle.x > 0.0) color = lerp(color, _ZfxStyleColor.rgb, ZfxOutline(uv) * _ZfxStyle.x);
    color = ZfxGrade(color);
    if (_ZfxStyle.z > 1.0)
    {
        float luma = max(ZfxLuma(color), 1e-3);
        float level = sqrt(luma) * _ZfxStyle.z;
        float stepped = max(floor(level) + smoothstep(0.42, 0.58, frac(level)), 0.45) / _ZfxStyle.z;
        color *= stepped * stepped / luma;
    }
    float vignette = smoothstep(0.85, 0.85 - _ZfxLens.z, length((uv - 0.5) * float2(1.15, 1.0)) * 1.1);
    color *= lerp(1.0, vignette, _ZfxLens.y);
    float noise = ZfxHash(pixel + _ZfxFrame.w) - 0.5;
    float brightness = ZfxLuma(color);
    color += noise * _ZfxLens.w * 0.16 * sqrt(saturate(brightness)) * (1.0 - brightness * 0.6);
    float3 encoded = LinearToSRGB(saturate(color)) + noise * _ZfxFinish.z / 255.0;
    return float4(SRGBToLinear(saturate(encoded)), 1.0);
}

float4 ZfxFinishFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 uv = input.uv;
    float2 fromCenter = uv - 0.5;
    float3 color = ZFX_POINT(_ZfxSource, uv).rgb;
    if (ZfxIsHidden(ZfxLinearDepth(uv))) return float4(color, 1.0);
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
    if (_ZfxRoom.w > 0.0) light *= ZfxClarity(uv, light);
    if (_ZfxFinish.y != 0.0 || _ZfxBloomSettings.z > 0.0)
    {
        float3 bloom = ZFX_LINEAR(_ZfxBloom, uv).rgb;
        light += bloom * _ZfxBloomTint.rgb * _ZfxBloomSettings.z;
    }
    if (_ZfxRaySettings.x > 0.0) light += ZFX_LINEAR(_ZfxRays, uv).r * _ZfxSunColor.rgb * _ZfxRaySettings.x;
    if (_ZfxShaft.x > 0.0) light += ZfxShaftLight(uv) * _ZfxSunColor.rgb * _ZfxShaft.x;
    if (_ZfxAir.y > 0.0) light += ZfxDust(uv, _ZfxSize.w) * _ZfxSunColor.rgb * _ZfxAir.y;
    if (_ZfxEye.x > 0.0) light *= exp2(ZfxMeterRead(0.5).x * _ZfxEye.x);
    return ZfxDevelop(light, uv, input.positionCS.xy);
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
