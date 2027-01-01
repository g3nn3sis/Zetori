// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZFX_LIGHTING_INCLUDED
#define ZFX_LIGHTING_INCLUDED

#include "ZfxMatter.hlsl"
#include "ZfxProbes.hlsl"

static const float2 ZfxPaintedMoon = float2(0.24, 0.32);
static const float ZfxLampMistGain = 1.3;
static const float ZfxRoomDensity = 0.055;
static const float ZfxRoomMist = 0.0045;

struct ZfxGeometry
{
    float depth : SV_Target0;
    float4 normal : SV_Target1;
};

float3 ZfxReconstructNormal(float2 uv, float depth)
{
    float2 texel = _ZfxSize.zw;
    float3 center = ZfxViewPosition(uv, depth);
    float left = ZfxLinearDepth(uv - float2(texel.x, 0.0));
    float right = ZfxLinearDepth(uv + float2(texel.x, 0.0));
    float down = ZfxLinearDepth(uv - float2(0.0, texel.y));
    float up = ZfxLinearDepth(uv + float2(0.0, texel.y));
    float3 horizontal = (abs(left - depth) < abs(right - depth) && uv.x > texel.x) || uv.x > 1.0 - texel.x
        ? center - ZfxViewPosition(uv - float2(texel.x, 0.0), left)
        : ZfxViewPosition(uv + float2(texel.x, 0.0), right) - center;
    float3 vertical = (abs(down - depth) < abs(up - depth) && uv.y > texel.y) || uv.y > 1.0 - texel.y
        ? center - ZfxViewPosition(uv - float2(0.0, texel.y), down)
        : ZfxViewPosition(uv + float2(0.0, texel.y), up) - center;
    float3 normal = cross(vertical, horizontal);
    normal *= dot(normal, center) > 0.0 ? -1.0 : 1.0;
    return normal / max(length(normal), 1e-8);
}

ZfxGeometry ZfxGeometryFragment(ZfxVaryings input)
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    ZfxGeometry output;
    float2 uv = (floor(input.positionCS.xy * (_ZfxHalfSize.zw * _ZfxSize.xy) + 0.001) + 0.5) * _ZfxSize.zw;
    float depth = ZfxLinearDepth(uv);
    output.depth = depth;
    output.normal = 0.5;
    if (ZfxIsEmpty(depth)) return output;
    ZfxMatter matter = ZfxReadMatter(uv, depth);
    float3 normal = matter.exact > 0.5 ? matter.flat : ZfxToWorldDirection(ZfxReconstructNormal(uv, depth));
    output.normal = float4(normal * 0.5 + 0.5, 1.0);
    return output;
}

struct ZfxHit
{
    bool found;
    float2 uv;
    float travelled;
};

ZfxHit ZfxMarch(float3 origin, float3 direction, float reach, int steps, float jitter, float thickness, float curve)
{
    ZfxHit hit;
    hit.found = false;
    hit.uv = 0.0;
    hit.travelled = 1.0;
    float limit = direction.z < 0.0 ? min(reach, (0.05 - origin.z) / direction.z) : reach;
    if (limit <= 0.001) return hit;
    float3 start = ZfxProject(origin);
    float3 delta = ZfxProject(origin + direction * limit) - start;
    float2 edge = (delta.xy > 0.0 ? 1.0 - start.xy : -start.xy) / (abs(delta.xy) < 1e-6 ? 1e-6 : delta.xy);
    delta *= saturate(min(edge.x, edge.y));
    float previous = 0.0;
    for (int i = 0; i < steps; i++)
    {
        float progress = pow(saturate((i + jitter) / steps), curve);
        float3 spot = start + delta * progress;
        float scene = ZfxHalfLinearDepth(spot.xy);
        float ray = 1.0 / spot.z;
        float behind = ray - scene;
        if (behind > 0.012 * scene && behind < thickness + 0.03 * scene)
        {
            float low = previous;
            float high = progress;
            for (int refine = 0; refine < 4; refine++)
            {
                float middle = 0.5 * (low + high);
                float3 probe = start + delta * middle;
                if (1.0 / probe.z > ZfxHalfLinearDepth(probe.xy)) high = middle;
                else low = middle;
            }
            float3 contact = start + delta * high;
            hit.found = true;
            hit.uv = contact.xy;
            hit.travelled = saturate(length(ZfxViewPosition(contact.xy, 1.0 / contact.z) - origin) / reach);
            return hit;
        }
        previous = progress;
    }
    return hit;
}

float3 ZfxSeenLight(float2 uv)
{
    if (_ZfxRelit.y > 0.5)
    {
        float3 world = ZfxToWorldPosition(ZfxViewPosition(uv, min(ZfxHalfLinearDepth(uv), _ZfxSky.x)));
        float4 clip = mul(_ZfxSteadyBefore, float4(world, 1.0));
        uv = clip.w > 0.0 ? saturate(clip.xy / clip.w * 0.5 + 0.5) : uv;
    }
    return ZfxExpand(ZFX_LINEAR(_ZfxSource, uv).rgb);
}

float3 ZfxHemisphere(float3 normal, float2 random)
{
    float angle = TWO_PI * random.x;
    float height = 1.0 - 2.0 * random.y;
    float radius = sqrt(saturate(1.0 - height * height));
    return normalize(normal + float3(cos(angle) * radius, height, sin(angle) * radius) * 0.999);
}

struct ZfxTraced
{
    float4 light : SV_Target0;
    float3 shadow : SV_Target1;
};

float3 ZfxLampReach(int index, float3 world, float3 normal, out float3 toward, out float distance)
{
    float3 offset = _ZfxLamps[index].xyz - world;
    distance = max(length(offset), 0.05);
    toward = offset / distance;
    float share = distance / _ZfxLamps[index].w;
    float edge = saturate(1.0 - share * share * share * share);
    return _ZfxLampColors[index].rgb * (edge * edge / (distance * distance + 0.4) * saturate(dot(normal, toward) * 0.85 + 0.15));
}

float3 ZfxLampLight(float3 origin, float3 world, float3 normal, float2 pixel)
{
    float3 toward;
    float distance;
    float total = 0.0;
    float weights[24];
    int count = (int)_ZfxLampSettings.x;
    for (int i = 0; i < count; i++)
    {
        weights[i] = ZfxMax(ZfxLampReach(i, world, normal, toward, distance));
        total += weights[i];
    }
    if (total < 0.002) return 0.0;
    float pick = ZfxNoise(pixel + 71.0, _ZfxFrame.x + 5.0) * total;
    int chosen = 0;
    for (int j = 0; j < count; j++)
    {
        chosen = j;
        pick -= weights[j];
        if (pick <= 0.0) break;
    }
    float3 light = ZfxLampReach(chosen, world, normal, toward, distance) * (total / max(weights[chosen], 1e-5));
    float reach = distance - _ZfxLampColors[chosen].w;
    if (reach > 0.1)
    {
        ZfxHit blocker = ZfxMarch(origin, ZfxToViewDirection(toward), min(reach, 9.0), (int)_ZfxRelight.w, ZfxNoise(pixel, _ZfxFrame.x + 43.0), _ZfxTrace.w * 0.7, 1.3);
        if (blocker.found) light *= 0.12;
    }
    return min(light, 8.0);
}

bool ZfxChooseProbe(float3 world, float3 normal, float2 pixel, out int3 probe)
{
    float3 from = world + normal * 0.6;
    float3 place = ZfxProbePlace(from);
    int3 corner = int3(floor(place));
    float3 share = place - corner;
    probe = corner;
    for (int i = 0; i < 4; i++)
    {
        float2 pair = ZfxNoise2(pixel + i * 23.0, _ZfxFrame.x + i * 5.0);
        float3 random = float3(pair, ZfxNoise(pixel + 131.0 + i * 41.0, _ZfxFrame.x + i * 3.0));
        probe = corner + (random < share ? 1 : 0);
        float3 stands = _ZfxGridStart.xyz + (probe + 0.5) * ZfxProbeSize;
        if (ZfxProbeTrust(probe) > 0.0 && dot(stands - world, normal) > -0.3 && !ZfxBlocked(from, stands)) return true;
    }
    return false;
}

ZfxTraced ZfxTraceFragment(ZfxVaryings input)
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    ZfxTraced output;
    output.light = float4(0.0, 0.0, 0.0, 1.0);
    output.shadow = 1.0;
    float depth = ZfxHalfLinearDepth(input.uv);
    if (ZfxIsEmpty(depth)) return output;

    float3 normal = ZFX_POINT(_ZfxHalfNormal, input.uv).xyz * 2.0 - 1.0;
    float3 position = ZfxViewPosition(input.uv, depth);
    float3 origin = position + ZfxToViewDirection(normal) * (0.008 + depth * 0.004);
    float3 spot = ZfxToWorldPosition(position);
    if (_ZfxFarCover.w + _ZfxOwn.x > 0.0)
    {
        output.shadow.y = ZfxOpenSky(spot, ZfxNoise(input.positionCS.xy, _ZfxFrame.x + 13.0) * TWO_PI);
        output.shadow.z = ZfxOpenAir(_ZfxCameraToWorld[ZFX_EYE]._m03_m13_m23, spot, ZfxNoise(input.positionCS.xy, _ZfxFrame.x + 57.0));
    }
    int rays = (int)_ZfxTrace.z;
    int steps = (int)_ZfxTrace.y;
    float reach = _ZfxTrace.x;
    float3 light = 0.0;
    float3 around = 0.0;
    float open = 0.0;
    int3 probe = 0;
    float reached = 0.0;
    [branch]
    if (_ZfxMapLight.x > 0.0)
    {
        reached = ZfxInsideGrid(spot);
        if (reached > 0.0 && !ZfxChooseProbe(spot, normal, input.positionCS.xy, probe)) reached = 0.0;
    }
    for (int i = 0; i < rays; i++)
    {
        float2 random = ZfxNoise2(input.positionCS.xy + i * 17.0, _ZfxFrame.x + i * 7.0);
        float3 direction = ZfxHemisphere(normal, random);
        ZfxHit hit = ZfxMarch(origin, ZfxToViewDirection(direction), reach, steps, frac(random.x + random.y), _ZfxTrace.w, 1.8);
        if (hit.found)
        {
            float3 bounced = ZfxSeenLight(hit.uv);
            if (_ZfxOwn.w > 0.5 && _ZfxRelit.y < 0.5) bounced += ZFX_POINT(_ZfxEmission, hit.uv).rgb * _ZfxLampSettings.y;
            float near = lerp(1.0, saturate(1.5 - hit.travelled * reach * 0.5), reached);
            light += min(bounced, 6.0) * ((1.0 - hit.travelled * hit.travelled) * near);
            if (near < 1.0) around += ZfxProbeLight(probe, direction) * (1.0 - near);
            open += hit.travelled;
        }
        else
        {
            light += ZfxSkyLight(direction, 5.0) * _ZfxRelight.y * saturate(direction.y * 0.7 + 0.4) * output.shadow.y;
            if (reached > 0.0) around += ZfxProbeLight(probe, direction) * reached;
            open += 1.0;
        }
    }
    light = light / rays * (_ZfxLighting.y * _ZfxRelit.z) + around / rays * (_ZfxMapLight.x * lerp(1.0, 0.55, output.shadow.y));
    if (_ZfxLampSettings.x > 0.5) light += ZfxLampLight(origin, ZfxToWorldPosition(position), normal, input.positionCS.xy);
    output.light = float4(light, open / rays);

    float facing = dot(normal, _ZfxSunDirection.xyz);
    if (facing <= 0.0 && _ZfxCloudShade.w + _ZfxWorldShadow.x > 0.0) output.shadow.x = 0.0;
    if (_ZfxSunDirection.w > 0.0 && facing > 0.0)
    {
        float close = 1.0;
        float jitter = ZfxNoise(input.positionCS.xy, _ZfxFrame.x + 31.0);
        if (_ZfxCloudShade.w > 0.0)
        {
            float2 cone = (ZfxNoise2(input.positionCS.yx, _ZfxFrame.x) - 0.5) * 0.035;
            float3 toward = normalize(_ZfxSunDirection.xyz + float3(cone.x, 0.0, cone.y));
            ZfxHit blocker = ZfxMarch(origin, ZfxToViewDirection(toward), _ZfxRelight.z, (int)_ZfxRelight.w, jitter, _ZfxTrace.w, 1.4);
            if (blocker.found) close = smoothstep(0.75, 1.0, blocker.travelled);
        }
        float far = _ZfxWorldShadow.x > 0.0 ? ZfxWorldSun(ZfxToWorldPosition(position), normal, jitter * TWO_PI) : 1.0;
        output.shadow.x = lerp(1.0, close, _ZfxCloudShade.w) * lerp(1.0, far, _ZfxWorldShadow.x);
    }
    return output;
}

static const float ZfxOldest = 32.0;
static const float ZfxSettledAge = 10.0;

struct ZfxResolved
{
    float4 light : SV_Target0;
    float4 shadow : SV_Target1;
};

ZfxResolved ZfxTemporalFragment(ZfxVaryings input)
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    ZfxResolved output;
    float2 texel = _ZfxHalfSize.zw;
    float depth = ZfxHalfLinearDepth(input.uv);
    float4 current = ZFX_POINT(_ZfxLight, input.uv);
    float3 shadow = ZFX_POINT(_ZfxShadow, input.uv).rgb;
    output.light = current;
    output.shadow = float4(shadow, 0.0);
    if (ZfxIsEmpty(depth) || _ZfxFrame.z < 0.5) return output;

    float3 here = ZfxToWorldPosition(ZfxViewPosition(input.uv, depth));
    float3 world = ZfxPlaceBefore(input.uv, depth, here);
    float4 clip = mul(_ZfxPreviousViewProjection[ZFX_EYE], float4(world, 1.0));
    float2 previous = clip.xy / max(clip.w, 1e-4) * 0.5 + 0.5;
    if (clip.w <= 0.0 || any(previous < 0.0) || any(previous > 1.0)) return output;
    float4 historyDepth = ZFX_POINT(_ZfxHistoryDepth, previous);
    if (abs(historyDepth.r - clip.w) > 0.06 * clip.w + 0.02) return output;

    float4 mean = 0.0;
    float4 square = 0.0;
    float3 shadowMean = 0.0;
    float3 shadowSquare = 0.0;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            float2 uv = input.uv + float2(x, y) * texel;
            float4 value = ZFX_POINT(_ZfxLight, uv);
            float3 shade = ZFX_POINT(_ZfxShadow, uv).rgb;
            mean += value;
            square += value * value;
            shadowMean += shade;
            shadowSquare += shade * shade;
        }
    }
    mean /= 9.0;
    shadowMean /= 9.0;
    float4 spread = sqrt(max(square / 9.0 - mean * mean, 0.0)) * 1.6 + 0.02;
    float3 shadowSpread = sqrt(max(shadowSquare / 9.0 - shadowMean * shadowMean, 0.0)) * 1.2 + 0.03;
    float4 history = clamp(ZFX_LINEAR(_ZfxHistory, previous), mean - spread, mean + spread);
    float3 shadowHistory = clamp(ZFX_LINEAR(_ZfxReflection, previous).rgb, shadowMean - shadowSpread, shadowMean + shadowSpread);
    float age = min(round(ZFX_POINT(_ZfxReflection, previous).a * ZfxOldest) + 1.0, ZfxOldest);
    float passing = saturate(length(ZfxPlayerMove(here)) * 25.0);
    float steady = min(age / (age + 1.0), lerp(1.0, 0.86, passing));
    output.light = lerp(current, history, min(steady, 0.93));
    output.shadow = float4(lerp(shadow, shadowHistory, min(steady, 0.88)), age / ZfxOldest);
    return output;
}

ZfxResolved ZfxDenoiseFragment(ZfxVaryings input)
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    ZfxResolved output;
    float depth = ZfxHalfLinearDepth(input.uv);
    output.light = ZFX_POINT(_ZfxLight, input.uv);
    output.shadow = ZFX_POINT(_ZfxShadow, input.uv);
    if (ZfxIsEmpty(depth)) return output;
    float3 normal = ZFX_POINT(_ZfxHalfNormal, input.uv).xyz * 2.0 - 1.0;
    float3 position = ZfxViewPosition(input.uv, depth);
    float3 viewNormal = ZfxToViewDirection(normal);
    float fresh = saturate(1.0 - output.shadow.a * ZfxOldest / ZfxSettledAge);
    float spacing = round(_ZfxTargetSize.x * (1.0 + fresh));
    float4 light = output.light;
    float3 shadow = output.shadow.rgb;
    float total = 1.0;
    float shadowTotal = 1.0;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            if (x == 0 && y == 0) continue;
            float2 uv = input.uv + float2(x, y) * _ZfxHalfSize.zw * spacing;
            float sampleDepth = ZfxHalfLinearDepth(uv);
            float3 sampleNormal = ZFX_POINT(_ZfxHalfNormal, uv).xyz * 2.0 - 1.0;
            float plane = abs(dot(ZfxViewPosition(uv, sampleDepth) - position, viewNormal));
            float weight = exp(-plane * 24.0 / (0.25 + depth * 0.25)) * pow(saturate(dot(normal, sampleNormal)), 12.0);
            weight *= x == 0 || y == 0 ? 0.7 : 0.5;
            weight *= all(uv > 0.0) && all(uv < 1.0) ? 1.0 : 0.0;
            float shadowWeight = weight * _ZfxTargetSize.y;
            light += ZFX_POINT(_ZfxLight, uv) * weight;
            shadow += ZFX_POINT(_ZfxShadow, uv).rgb * shadowWeight;
            total += weight;
            shadowTotal += shadowWeight;
        }
    }
    output.light = light / total;
    output.shadow.rgb = shadow / shadowTotal;
    return output;
}

float ZfxGloss(float3 world, float3 normal, float turn, out float roughness, out float mirror)
{
    float level = smoothstep(0.55, 0.9, normal.y);
    float puddles = smoothstep(0.52, 0.66, ZfxValueNoise(world.xz * _ZfxSurface.z) * 0.65 + ZfxValueNoise(world.xz * _ZfxSurface.z * 3.1) * 0.35);
    float wet = _ZfxSurface.y > 0.001 ? _ZfxSurface.y * ZfxRainReach(world, turn) : 0.0;
    puddles *= smoothstep(0.93, 0.99, normal.y) * wet;
    float film = wet * 0.35;
    float gloss = max(max(_ZfxSurface.x, film) * level, max(_ZfxSurface.w, film * 0.5) * (1.0 - level));
    roughness = lerp(_ZfxReflect.y, 0.015, puddles);
    mirror = lerp(0.12, 0.42, puddles);
    return max(gloss, puddles);
}

float ZfxTrueGloss(float2 uv, float depth, float guessed, inout float roughness, inout float mirror)
{
    ZfxMatter matter = ZfxReadMatter(uv, depth);
    if (matter.exact < 0.5) return guessed;
    guessed *= 1.0 - matter.player;
    float shine = matter.gloss * 0.8;
    if (shine <= guessed) return guessed;
    roughness = lerp(0.45, 0.04, matter.gloss);
    mirror = 0.3;
    return shine;
}

float3 ZfxBeyondScreen(float2 uv, float2 pixel, float3 world, float3 normal, float3 direction, float3 sky)
{
    float open = ZFX_POINT(_ZfxShadow, uv).g;
    if (open > 0.99) return sky;
    float3 indoors = sky * 0.12;
    [branch]
    if (_ZfxMapLight.x > 0.0)
    {
        int3 probe;
        float reached = ZfxInsideGrid(world);
        if (reached > 0.0 && ZfxChooseProbe(world, normal, pixel, probe)) indoors = lerp(indoors, ZfxProbeLight(probe, direction) * _ZfxMapLight.x, reached);
    }
    return lerp(indoors, sky, open);
}

float4 ZfxReflectionFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float depth = ZfxHalfLinearDepth(input.uv);
    if (ZfxIsEmpty(depth)) return 0.0;
    float3 normal = ZFX_POINT(_ZfxHalfNormal, input.uv).xyz * 2.0 - 1.0;
    float3 position = ZfxViewPosition(input.uv, depth);
    float3 world = ZfxToWorldPosition(position);
    float roughness;
    float mirror;
    float gloss = ZfxGloss(world, normal, ZfxNoise(input.positionCS.xy, _ZfxFrame.x + 23.0) * TWO_PI, roughness, mirror);
    gloss = ZfxTrueGloss(input.uv, depth, gloss, roughness, mirror);
    if (gloss < 0.01) return 0.0;

    float3 view = normalize(ZfxToWorldDirection(position));
    float2 random = ZfxNoise2(input.positionCS.xy, _ZfxFrame.x) - 0.5;
    float3 lobe = normalize(normal + float3(random.x, 0.0, random.y) * roughness * 0.6);
    float3 direction = reflect(view, lobe);
    direction = dot(direction, normal) < 0.02 ? normalize(direction + normal * 0.1) : direction;
    float fresnel = lerp(mirror, 1.0, pow(saturate(1.0 + dot(view, normal)), 4.0));
    ZfxHit hit = ZfxMarch(position + ZfxToViewDirection(normal) * (0.01 + depth * 0.004), ZfxToViewDirection(direction), _ZfxReflect.z, (int)_ZfxReflect.w, 0.5 + random.x * 0.8, 0.8, 1.5);
    float3 sky = ZfxSkyLight(normalize(float3(direction.x, max(direction.y, 0.02), direction.z)), 1.0 + roughness * 5.0);
    float3 beyond = ZfxBeyondScreen(input.uv, input.positionCS.xy, world, normal, direction, sky);
    float3 color = beyond;
    if (hit.found)
    {
        float2 border = smoothstep(0.0, 0.08, hit.uv) * smoothstep(0.0, 0.08, 1.0 - hit.uv);
        color = lerp(beyond, ZfxSeenLight(hit.uv), border.x * border.y * (1.0 - hit.travelled * 0.4));
    }
    else color *= 0.8;
    return float4(min(color, 8.0), saturate(gloss * fresnel * _ZfxReflect.x));
}

float4 ZfxReflectionResolveFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float depth = ZfxHalfLinearDepth(input.uv);
    float4 center = ZFX_POINT(_ZfxReflection, input.uv);
    if (ZfxIsEmpty(depth) || center.a <= 0.001) return center;
    float4 low = center;
    float4 high = center;
    float4 sum = center;
    float total = 1.0;
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            if (x == 0 && y == 0) continue;
            float2 uv = input.uv + float2(x, y) * _ZfxHalfSize.zw;
            float4 value = ZFX_POINT(_ZfxReflection, uv);
            float weight = exp(-abs(ZfxHalfLinearDepth(uv) - depth) * 8.0 / depth) * step(0.001, value.a) * 0.7;
            low = min(low, value);
            high = max(high, value);
            sum += value * weight;
            total += weight;
        }
    }
    float4 current = sum / total;
    if (_ZfxFrame.z < 0.5) return current;
    float3 world = ZfxPlaceBefore(input.uv, depth, ZfxToWorldPosition(ZfxViewPosition(input.uv, depth)));
    float4 clip = mul(_ZfxPreviousViewProjection[ZFX_EYE], float4(world, 1.0));
    float2 previous = clip.xy / max(clip.w, 1e-4) * 0.5 + 0.5;
    if (clip.w <= 0.0 || any(previous < 0.0) || any(previous > 1.0)) return current;
    if (abs(ZFX_POINT(_ZfxHistoryDepth, previous).r - clip.w) > 0.06 * clip.w + 0.02) return current;
    return lerp(current, clamp(ZFX_LINEAR(_ZfxHistory, previous), low, high), 0.85);
}

void ZfxUpsample(float2 uv, float depth, ZfxMatter matter, out float4 light, out float3 shadow, out float3 normal, out float4 reflection)
{
    float2 position = uv * _ZfxHalfSize.xy - 0.5;
    float2 base = floor(position);
    float2 blend = position - base;
    light = 0.0;
    shadow = 0.0;
    normal = 0.0;
    reflection = 0.0;
    float total = 0.0;
    for (int i = 0; i < 4; i++)
    {
        float2 offset = float2(i & 1, i >> 1);
        float2 corner = (base + offset + 0.5) * _ZfxHalfSize.zw;
        float2 bilinear = lerp(1.0 - blend, blend, offset);
        float weight = (bilinear.x * bilinear.y + 0.001) / (0.0005 + abs(ZfxHalfLinearDepth(corner) - depth) / depth);
        float3 facing = ZFX_POINT(_ZfxHalfNormal, corner).xyz * 2.0 - 1.0;
        if (matter.exact > 0.5) weight *= pow(saturate(dot(facing, matter.flat)), 6.0) + 0.002;
        light += ZFX_POINT(_ZfxLight, corner) * weight;
        shadow += ZFX_POINT(_ZfxShadow, corner).rgb * weight;
        normal += facing * weight;
        reflection += ZFX_POINT(_ZfxReflection, corner) * weight;
        total += weight;
    }
    light /= total;
    shadow /= total;
    reflection /= total;
    normal = normalize(normal + float3(0.0, 1e-5, 0.0));
}

float ZfxGrain(float3 world, float3 normal)
{
    float3 facing = abs(normal);
    float across = facing.x > facing.z ? world.z : world.x;
    float2 bark = float2(across * 24.0 + ZfxValueNoise(world.yy * 1.7 + across) * 2.0, world.y * 4.5);
    float2 coarse = facing.y > 0.6 ? world.xz * 13.0 : bark;
    float2 fine = facing.y > 0.6 ? world.xz * 41.0 + 19.0 : bark * 3.1 + 7.0;
    return ZfxValueNoise(coarse) * 0.6 + ZfxValueNoise(fine) * 0.4;
}

float ZfxRelief(float3 world, float3 normal, float grain, float sunlit)
{
    float3 along = ddx(world);
    float3 down = ddy(world);
    if (dot(along, along) > 0.01 || dot(down, down) > 0.01) return 1.0;
    float3 first = cross(down, normal);
    float3 second = cross(normal, along);
    float facing = dot(along, first);
    float3 slope = sign(facing) * (ddx(grain) * first + ddy(grain) * second);
    float3 bent = normalize(abs(facing) * normal - slope * 0.02 + normal * 1e-9);
    float3 toward = normalize(lerp(float3(0.25, 0.9, 0.2), _ZfxSunDirection.xyz, sunlit));
    return 1.0 + clamp(dot(bent, toward) - dot(normal, toward), -0.45, 0.45) * 1.1 + (grain - 0.5) * 0.3;
}

float ZfxLeaf(float3 color)
{
    float green = (color.g - max(color.r * 0.9, color.b)) / max(color.g, 0.04);
    return smoothstep(0.06, 0.3, green);
}

float4 ZfxHaze(float2 uv, float depth, float air)
{
    float3 ray = ZfxToWorldPosition(ZfxViewPosition(uv, depth)) - _ZfxCameraToWorld[ZFX_EYE]._m03_m13_m23;
    float distance = length(ray);
    float3 direction = ray / max(distance, 1e-4);
    float opacity = 1.0 - exp(-max(distance - 8.0, 0.0) * _ZfxAir.x);
    float3 sky = ZfxSkyLight(normalize(float3(direction.x, max(direction.y, 0.0) + 0.12, direction.z)), 4.0);
    float glow = pow(saturate(dot(direction, _ZfxSunDirection.xyz)), 6.0) * _ZfxSunDirection.w;
    return float4(sky * 0.7 + _ZfxSunColor.rgb * glow * 0.3, opacity * air);
}

float4 ZfxMist(float2 uv, float depth, float air)
{
    float3 ray = ZfxToWorldPosition(ZfxViewPosition(uv, min(depth, _ZfxSky.x))) - _ZfxCameraToWorld[ZFX_EYE]._m03_m13_m23;
    float distance = length(ray);
    float3 direction = ray / max(distance, 1e-4);
    float start = _ZfxCameraToWorld[ZFX_EYE]._m13 - _ZfxFog.z;
    float falloff = max(_ZfxFog.y, 1e-4);
    float slope = falloff * direction.y;
    slope = abs(slope) < 1e-4 ? 1e-4 : slope;
    float amount = _ZfxFog.x * exp(-falloff * max(start, -20.0)) * (1.0 - exp(-clamp(slope * distance, -20.0, 20.0))) / slope;
    float opacity = min(1.0 - exp(-max(amount, 0.0)), _ZfxFog.w);
    if (ZfxIsSky(depth))
    {
        float low = saturate(1.0 - direction.y * 4.0);
        opacity *= low * low * 0.7;
    }
    float3 sky = ZfxSkyLight(normalize(float3(direction.x, max(direction.y, 0.0) + 0.06, direction.z)), 4.0);
    float glow = pow(saturate(dot(direction, _ZfxSunDirection.xyz)), 8.0);
    float3 fog = lerp(_ZfxFogColor.rgb, sky * 0.62, _ZfxFogColor.a) + _ZfxSunColor.rgb * glow * _ZfxSunColor.a * 0.4;
    return float4(fog * lerp(0.12, 1.0, air), opacity * lerp(0.4, 1.0, air));
}

float ZfxLampSeen(float3 lamp, float size)
{
    float3 view = ZfxToViewDirection(lamp - _ZfxCameraToWorld[ZFX_EYE]._m03_m13_m23);
    if (view.z < 0.1) return 1.0;
    float2 middle = ZfxProject(view).xy;
    float2 reach = size * 0.5 / (_ZfxUnproject[ZFX_EYE].xy * view.z);
    float seen = 0.0;
    for (int i = 0; i < 4; i++)
    {
        float2 uv = middle + (float2(i & 1, i >> 1) - 0.5) * reach;
        seen += any(uv < 0.0) || any(uv > 1.0) || ZfxHalfLinearDepth(uv) > view.z - size - 0.2 ? 0.25 : 0.0;
    }
    return lerp(0.3, 1.0, seen);
}

float3 ZfxLampMist(float2 uv, float depth)
{
    float3 eye = _ZfxCameraToWorld[ZFX_EYE]._m03_m13_m23;
    float3 ray = ZfxToWorldPosition(ZfxViewPosition(uv, min(depth, _ZfxSky.x))) - eye;
    float distance = length(ray);
    float3 direction = ray / max(distance, 1e-4);
    float3 glow = 0.0;
    int count = (int)_ZfxLampSettings.x;
    for (int i = 0; i < count; i++)
    {
        float3 offset = _ZfxLamps[i].xyz - eye;
        float along = dot(offset, direction);
        float range = _ZfxLamps[i].w;
        float apart = length(offset - direction * along);
        if (apart >= range || along < -range) continue;
        float core = sqrt(apart * apart + _ZfxLampColors[i].w * _ZfxLampColors[i].w * 0.25 + 0.04);
        float gathered = (atan((distance - along) / core) + atan(along / core)) / core;
        float share = apart / range;
        float edge = 1.0 - share * share;
        float thick = max(sqrt(_ZfxFog.x * 0.01) * exp(-_ZfxFog.y * max(_ZfxLamps[i].y - _ZfxFog.z, 0.0)), _ZfxRoom.x * _ZfxRoom.y * ZfxRoomMist);
        float clear = exp(-max(along, 0.0) * thick);
        float toward = saturate(along / max(length(offset), 0.5));
        float forward = lerp(0.3, 1.0, toward * toward * toward * toward);
        glow += _ZfxLampColors[i].rgb * (max(gathered, 0.0) * edge * edge * thick * clear * forward * ZfxLampSeen(_ZfxLamps[i].xyz, _ZfxLampColors[i].w));
    }
    return glow * ZfxLampMistGain;
}

float3 ZfxGlowAround(float2 uv)
{
    float2 reach = float2(_ZfxSize.y * _ZfxSize.z, 1.0) * 0.035;
    float3 glow = ZFX_LINEAR(_ZfxGlowAround, uv).rgb * 2.0;
    glow += ZFX_LINEAR(_ZfxGlowAround, uv + float2(reach.x, reach.y)).rgb;
    glow += ZFX_LINEAR(_ZfxGlowAround, uv + float2(-reach.x, reach.y)).rgb;
    glow += ZFX_LINEAR(_ZfxGlowAround, uv + float2(reach.x, -reach.y)).rgb;
    glow += ZFX_LINEAR(_ZfxGlowAround, uv - reach).rgb;
    return ZfxExpand(glow / 6.0);
}

float ZfxRoomShare(float2 uv) { return _ZfxRoom.x * lerp(1.0 - ZFX_POINT(_ZfxShadow, uv).b, 1.0, _ZfxRoom.y); }

float4 ZfxRoomAir(float2 uv, float depth)
{
    if (_ZfxRoom.x <= 0.0 || ZfxIsSky(depth)) return 0.0;
    float away = max(depth - 1.5, 0.0);
    float opacity = (1.0 - exp(-away * ZfxRoomDensity)) * 0.75 * ZfxRoomShare(uv);
    float3 glow = ZfxGlowAround(uv);
    return float4(lerp(ZfxLuma(glow), glow, 1.25) * 0.9, opacity);
}

float4 ZfxAirLightFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float depth = ZfxHalfLinearDepth(input.uv);
    if (ZfxIsHidden(depth)) return 0.0;
    float4 room = ZfxRoomAir(input.uv, depth);
    float3 light = max(room.rgb, 0.0) * room.a;
    if (_ZfxLampSettings.x > 0.5) light += ZfxLampMist(input.uv, depth);
    return float4(light, room.a);
}

float4 ZfxReadAirLight(float2 uv, float depth)
{
    float2 size = max(floor(_ZfxHalfSize.xy * 0.5), 1.0);
    float2 position = uv * size - 0.5;
    float2 base = floor(position);
    float2 blend = position - base;
    depth = min(depth, _ZfxSky.x);
    float4 light = 0.0;
    float total = 0.0;
    for (int i = 0; i < 4; i++)
    {
        float2 offset = float2(i & 1, i >> 1);
        float2 corner = (base + offset + 0.5) / size;
        float2 bilinear = lerp(1.0 - blend, blend, offset);
        float weight = (bilinear.x * bilinear.y + 0.001) / (0.02 + abs(min(ZfxHalfLinearDepth(corner), _ZfxSky.x) - depth) / depth);
        light += ZFX_POINT(_ZfxAirLight, corner) * weight;
        total += weight;
    }
    return light / total;
}

float3 ZfxVeil(float3 color, float4 veil) { return lerp(color, veil.rgb, veil.a); }

float3 ZfxOwnLight(float3 normal, float3 above, float shadow, float open, float occlusion, float3 bounced)
{
    above = max(lerp(ZfxLuma(above), above, _ZfxRelit.w), 0.0) * (0.62 + 0.38 * normal.y);
    float3 sky = max(above * _ZfxOwn.z, _ZfxOwnFloor.rgb * (0.7 + 0.3 * normal.y)) * open * occlusion;
    float3 sun = _ZfxSunColor.rgb * (saturate(dot(normal, _ZfxSunDirection.xyz)) * shadow * _ZfxOwn.y);
    float3 ground = (_ZfxSunColor.rgb * _ZfxOwn.y * 0.16 + _ZfxOwnFloor.rgb * 0.3) * (0.5 - 0.5 * normal.y) * open * occlusion;
    return sky + sun + ground + bounced;
}

float4 ZfxBakedFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float2 shift = float2(ZfxNoise(float2(7.0, 3.0), _ZfxFrame.x), ZfxNoise(float2(2.0, 13.0), _ZfxFrame.x + 9.0));
    float3 sum = 0.0;
    float total = 0.0;
    for (int y = 0; y < 8; y++)
    {
        for (int x = 0; x < 8; x++)
        {
            float2 uv = (float2(x, y) + shift) / 8.0;
            float depth = ZfxLinearDepth(uv);
            ZfxMatter matter = ZfxReadMatter(uv, depth);
            float peak = ZfxMax(matter.albedo);
            float weight = matter.known * (1.0 - matter.player) * step(0.06, peak) * step(ZfxMax(matter.emission), 0.01);
            sum += min(ZFX_POINT(_ZfxSource, uv).rgb / max(matter.albedo, 0.03), 2.0) * weight;
            total += weight;
        }
    }
    float3 before = ZfxFirstEye(0.5);
    if (total < 4.0) return float4(before, 1.0);
    float3 baked = max(sum / total, 0.01);
    return float4(_ZfxMatter.w < 0.5 || ZfxMax(before) < 0.005 ? baked : lerp(before, baked, 0.06), 1.0);
}

float ZfxSnowShare(ZfxMatter matter, float3 normal)
{
    float low = min(matter.albedo.r, min(matter.albedo.g, matter.albedo.b));
    float high = ZfxMax(matter.albedo);
    return matter.known * (1.0 - matter.player) * smoothstep(0.42, 0.6, low) * smoothstep(0.2, 0.1, high - low) * smoothstep(0.2, 0.55, normal.y);
}

float ZfxCrystals(float3 world, float3 normal, float3 view, float depth)
{
    float footprint = depth * _ZfxUnproject[ZFX_EYE].y * 2.0 * _ZfxSize.w;
    float size = max(0.0156, exp2(ceil(log2(footprint * 3.0))));
    float2 place = world.xz / size;
    float2 cell = floor(place);
    float3 random = float3(ZfxHash(cell), ZfxHash(cell + 71.3), ZfxHash(cell + 193.7));
    float2 away = frac(place) - 0.5 - (random.yz - 0.5) * 0.5;
    float3 facet = normalize(normal + float3(random.x - 0.5, 0.0, random.y - 0.5) * 1.3);
    float flash = smoothstep(0.955, 0.995, dot(reflect(view, facet), _ZfxSunDirection.xyz));
    return flash * step(0.55, random.z) * smoothstep(0.42, 0.2, length(away)) * smoothstep(45.0, 12.0, depth);
}

float2 ZfxRings(float2 place, float time)
{
    float2 slope = 0.0;
    for (int layer = 0; layer < 2; layer++)
    {
        float2 at = place * (layer == 0 ? 3.1 : 4.7) + layer * 17.3;
        float2 cell = floor(at);
        float phase = time * 1.4 + ZfxHash(cell + layer * 5.0);
        float2 drop = cell + 0.3 + 0.4 * float2(ZfxHash(cell + floor(phase) * 1.7), ZfxHash(cell + 9.1 + floor(phase) * 2.3));
        float2 offset = at - drop;
        float away = length(offset);
        float age = frac(phase);
        float wave = sin((away - age * 0.5) * 42.0) * smoothstep(0.09, 0.0, abs(away - age * 0.45)) * (1.0 - age);
        slope += offset / max(away, 1e-3) * wave;
    }
    return slope;
}

float ZfxGlint(float3 normal, float3 view, float3 toward, float rough, float spread)
{
    float3 middle = normalize(toward - view);
    float along = saturate(dot(normal, middle));
    float across = saturate(dot(toward, middle));
    float peak = along * along * (spread * spread - 1.0) + 1.00001;
    return min(spread * spread / (peak * peak * max(0.1, across * across) * (rough * 4.0 + 2.0)), 24.0) * 0.04 * saturate(dot(normal, toward));
}

float ZfxSunGlint(float3 normal, float3 view, float smooth)
{
    float rough = 1.0 - smooth;
    return ZfxGlint(normal, view, _ZfxSunDirection.xyz, rough, max(rough * rough, 0.02));
}

float3 ZfxLampGlints(float3 world, float3 normal, float3 view, float smooth, float3 received)
{
    float rough = 1.0 - smooth;
    float sharp = max(rough * rough, 0.02);
    float3 shine = 0.0;
    float expected = 0.0;
    int count = (int)_ZfxLampSettings.x;
    for (int i = 0; i < count; i++)
    {
        float3 offset = _ZfxLamps[i].xyz - world;
        float away = max(length(offset), 0.05);
        if (away >= _ZfxLamps[i].w) continue;
        float3 toward = offset / away;
        float share = away / _ZfxLamps[i].w;
        float edge = 1.0 - share * share * share * share;
        float3 arriving = _ZfxLampColors[i].rgb * (edge * edge / (away * away + 0.4));
        expected += ZfxLuma(arriving) * (saturate(dot(normal, toward)) * 0.85 + 0.15);
        float spread = saturate(sharp + _ZfxLampColors[i].w / (away * 3.0));
        float fuller = sharp / spread;
        float grazing = 1.0 + 24.0 * pow(1.0 - saturate(dot(toward, normalize(toward - view))), 5.0);
        shine += arriving * (ZfxGlint(normal, view, toward, rough, spread) * fuller * fuller * grazing);
    }
    return shine * smoothstep(0.25, 0.8, ZfxLuma(received) / max(expected, 1e-3));
}

float ZfxLampPolish(ZfxMatter matter, float3 world, float3 normal)
{
    float roughness;
    float mirror;
    float gloss = ZfxGloss(world, normal, 0.0, roughness, mirror);
    float wet = gloss > 0.08 ? min(1.0 - roughness, 0.8) * saturate(gloss * 1.5) : 0.0;
    return max(max(matter.smooth, matter.gloss * 0.8), wet);
}

float ZfxLean(ZfxMatter matter, float sunlit)
{
    float3 toward = normalize(lerp(float3(0.25, 0.9, 0.2), _ZfxSunDirection.xyz, sunlit));
    return 1.0 + clamp(dot(matter.normal, toward) - dot(matter.flat, toward), -0.45, 0.45) * 1.1;
}

struct ZfxSpot
{
    float2 uv;
    float depth;
    float3 source;
    float3 world;
    float3 normal;
    float3 albedo;
    float3 above;
    float4 light;
    float shadow;
    float open;
    float occlusion;
    float fade;
};

float3 ZfxTouchUp(ZfxSpot spot)
{
    float peak = ZfxMax(spot.source);
    float lit = saturate(dot(spot.normal, _ZfxSunDirection.xyz));
    float3 tint = lerp(1.0, spot.above / max(ZfxLuma(spot.above), 0.02), 0.5);
    float brightness = saturate(ZfxLuma(spot.above) * 1.6);
    float3 color = ZfxExpand(spot.source) * spot.occlusion * lerp(1.0, tint * lerp(0.45, 1.08, brightness), _ZfxRelight.x * spot.open);
    float exposed = smoothstep(0.12, 0.5, peak);
    float headroom = lerp(1.0, 0.16, smoothstep(0.4, 0.9, peak));
    color *= 1.0 - float3(0.77, 0.72, 0.62) * ((1.0 - spot.shadow) * saturate(lit * 2.0) * _ZfxSunDirection.w);
    color += spot.albedo * _ZfxSunColor.rgb * (lit * spot.shadow * exposed * headroom * _ZfxSunColor.a * 1.8 * lerp(spot.occlusion, 1.0, 0.5));
    return color + spot.albedo * spot.light.rgb * (spot.fade * headroom);
}

float3 ZfxDayLamps(float3 baked, float3 usual, float share)
{
    float3 lamps = max(baked - usual * share, 0.0);
    float peak = ZfxMax(lamps);
    return lamps * (smoothstep(0.24, 0.6, peak) * smoothstep(0.7, 1.3, peak / ZfxMax(usual)));
}

float3 ZfxNightLamps(float3 baked)
{
    float2 warm = max(baked.rg - baked.b * ZfxPaintedMoon, 0.0);
    float white = smoothstep(0.6, 0.85, min(baked.r, min(baked.g, baked.b)) / max(ZfxMax(baked), 0.01));
    return lerp(float3(warm, min(warm.r, warm.g) * 0.35), baked, white) * smoothstep(0.03, 0.16, max(warm.r, warm.g));
}

float3 ZfxSoftLamps(float3 lamps)
{
    float warmest = max(lamps.r, lamps.g);
    float peak = max(ZfxMax(lamps), 1e-4);
    float split = max((warmest - min(lamps.r, lamps.g)) / max(warmest, peak * 0.05), (lamps.b - warmest) / peak);
    float amount = (1.0 - _ZfxLampSettings.w) * smoothstep(0.72, 0.93, split);
    return lerp(lamps, ZfxLuma(lamps) * float3(1.379, 0.938, 0.498), amount) / (1.0 + amount * peak * 0.35);
}

float3 ZfxRelitSurface(ZfxSpot spot, ZfxMatter matter, float3 painted, float3 view)
{
    float3 baked = min(max(spot.source - matter.emission, 0.0) / max(painted, 0.03), 2.5);
    float3 usual = max(ZfxFirstEye(0.5), 0.02);
    float share = min(min(baked.r / usual.r, baked.g / usual.g), baked.b / usual.b);
    float3 lamps = ZfxSoftLamps(lerp(ZfxDayLamps(baked, usual, share), ZfxNightLamps(baked), _ZfxOwnFloor.a)) * (1.0 - matter.player);
    float3 cast = lerp(1.0, usual / max(ZfxLuma(usual), 0.02), _ZfxSky.w);
    float3 hue = max(lerp(ZfxLuma(spot.above), spot.above, 0.4), _ZfxOwnFloor.rgb) * cast;
    float3 sheltered = hue / max(ZfxLuma(hue), 1e-3) * (ZfxLuma(usual) * min(share, 1.4) * 0.55 * spot.occlusion);
    float3 bounced = spot.light.rgb * spot.fade;
    float3 indoors = lerp(sheltered + bounced, max(sheltered, sheltered * 0.5 + bounced), _ZfxMapLight.x > 0.0 ? saturate(_ZfxMapLight.x) * ZfxInsideGrid(spot.world) : 0.0);
    float3 relit = lerp(indoors, ZfxOwnLight(spot.normal, spot.above * cast, spot.shadow, spot.open, spot.occlusion, bounced), smoothstep(0.05, 0.5, spot.open));
    float3 glint = matter.smooth > 0.0 ? _ZfxSunColor.rgb * (ZfxSunGlint(matter.normal, view, matter.smooth) * spot.shadow * _ZfxOwn.y * spot.open) : 0.0;
    return (matter.albedo * (relit + lamps * 0.75) + glint) * 1.6 + ZfxExpand(matter.emission) * 1.2;
}

float3 ZfxLitSurface(float2 uv, float depth, float3 source, out float air)
{
    ZfxSpot spot;
    float3 shade;
    float4 reflection;
    ZfxMatter matter = ZfxReadMatter(uv, depth);
    ZfxUpsample(uv, depth, matter, spot.light, shade, spot.normal, reflection);
    if (matter.exact > 0.5) spot.normal = matter.normal;
    float peak = ZfxMax(source);
    spot.uv = uv;
    spot.depth = depth;
    spot.source = source;
    spot.albedo = lerp(saturate(source / max(peak, 0.05)) * saturate(0.25 + peak * 0.9), matter.albedo, matter.known);
    spot.fade = saturate(1.0 - depth / _ZfxLighting.w);
    spot.world = ZfxToWorldPosition(ZfxViewPosition(uv, depth));
    spot.shadow = _ZfxCloudShade.x > 0.0 ? shade.x * ZfxCloudShade(spot.world) : shade.x;
    spot.open = shade.y;
    air = shade.z;
    spot.occlusion = lerp(1.0, pow(saturate(spot.light.a), _ZfxLighting.z), _ZfxLighting.x * spot.fade);
    spot.above = ZfxSkyLight(normalize(spot.normal + float3(0.0, 0.35, 0.0)), 6.0);
    float still = matter.exact > 0.5 ? 1.0 - matter.player : _ZfxMatter.x + _ZfxMatter.y > 0.0 ? ZfxAwayFromPlayers(spot.world) : 0.0;

    float3 view = normalize(spot.world - _ZfxCameraToWorld[ZFX_EYE]._m03_m13_m23);
    float snow = _ZfxRain.w > 0.001 ? ZfxSnowShare(matter, matter.exact > 0.5 ? matter.flat : spot.normal) : 0.0;
    float3 painted = matter.albedo;
    matter.albedo = lerp(matter.albedo, float3(0.8, 0.83, 0.87) * lerp(1.0, ZfxLuma(matter.albedo) / 0.8, 0.22), snow * 0.94 * saturate(_ZfxRain.w * 1.4));

    float own = _ZfxOwn.x * matter.known * smoothstep(0.0, 0.12, spot.open) * lerp(1.0, 0.45, matter.player);
    float3 color = 0.0;
    [branch]
    if (own < 0.999) color = ZfxTouchUp(spot);
    [branch]
    if (own > 0.001) color = lerp(color, ZfxRelitSurface(spot, matter, painted, view), own);
    if (matter.smooth > 0.0) color *= matter.shade * lerp(ZfxLean(matter, spot.shadow * saturate(_ZfxSunDirection.w * 2.0)), 1.0, own);

    float near = _ZfxMatter.y * (matter.smooth > 0.0 ? 0.0 : still) * smoothstep(16.0, 3.0, depth) * smoothstep(0.98, 0.75, peak);
    color *= lerp(1.0, ZfxRelief(spot.world, spot.normal, ZfxGrain(spot.world, spot.normal), spot.shadow * saturate(_ZfxSunDirection.w * 2.0)), near);
    float leaf = _ZfxMatter.x * still * ZfxLeaf(spot.albedo) * _ZfxSunDirection.w * lerp(1.0, 0.12, smoothstep(0.75, 0.97, spot.normal.y));
    if (leaf > 0.001)
    {
        float through = pow(saturate(dot(view, _ZfxSunDirection.xyz)), 5.0) * 1.3 + saturate(0.25 - dot(spot.normal, _ZfxSunDirection.xyz)) * 0.3;
        color += spot.albedo * float3(1.0, 0.92, 0.42) * _ZfxSunColor.rgb * (leaf * through * ZfxSunReach(spot.world + _ZfxSunDirection.xyz * 0.9) * 2.2);
    }
    [branch]
    if (_ZfxLampSettings.x > 0.5 && still > 0.0 && spot.fade > 0.0)
    {
        float polish = ZfxLampPolish(matter, spot.world, spot.normal);
        if (polish > 0.05) color += ZfxLampGlints(spot.world, spot.normal, view, polish, spot.light.rgb) * (still * spot.fade * 3.2);
    }
    if (snow > 0.001) color += _ZfxSunColor.rgb * (ZfxCrystals(spot.world, spot.normal, view, depth) * snow * spot.shadow * _ZfxSunDirection.w * _ZfxRain.w * 26.0);
    color = lerp(color, reflection.rgb * lerp(1.0, spot.albedo, 0.25), reflection.a);
    [branch]
    if (_ZfxRain.y > 0.001 && still > 0.0)
    {
        float wet = _ZfxRain.y * (_ZfxOwn.x > 0.0 ? smoothstep(0.3, 0.7, spot.open) : ZfxRainReach(spot.world, 0.0)) * still;
        color *= 1.0 - wet * 0.36 * (1.0 - reflection.a) * lerp(1.0, 0.35, snow);
        float level = _ZfxRain.x * wet * smoothstep(0.85, 0.97, spot.normal.y) * smoothstep(20.0, 6.0, depth);
        if (level > 0.001)
        {
            float2 slope = ZfxRings(spot.world.xz, _ZfxFrame.y);
            color += (spot.above * 0.9 + ZfxLuma(color) * 0.5) * (dot(slope, normalize(view.xz + 1e-4)) * level * lerp(0.6, 0.0, snow));
        }
    }
    return max(color, 0.0);
}

float4 ZfxLightFragment(ZfxVaryings input) : SV_Target
{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
    float3 seen = ZFX_POINT(_ZfxSource, input.uv).rgb;
    float depth = ZfxLinearDepth(input.uv);
    if (ZfxIsHidden(depth)) return float4(seen, 1.0);
    float3 source = _ZfxRelit.x > 0.5 ? ZFX_POINT(_ZfxOpaque, input.uv).rgb : seen;
    float3 passed = saturate((seen + 0.004) / (source + 0.004));
    float through = ZfxMax(source) < 0.002 && ZfxMax(seen) > 0.004 ? 0.0 : min(passed.r, min(passed.g, passed.b));
    through = min(through, ZFX_LINEAR(_ZfxUncovered, input.uv).r);
    float3 front = max(seen - source * through, 0.0);

    bool sky = ZfxIsSky(depth);
    float air = 1.0;
    float3 color = sky ? ZfxExpand(source) : ZfxLitSurface(input.uv, depth, source, air);
    if (_ZfxAir.x > 0.0 && !sky) color = ZfxVeil(color, ZfxHaze(input.uv, depth, air));
    if (_ZfxFog.x > 0.0) color = ZfxVeil(color, ZfxMist(input.uv, depth, air));
    [branch]
    if (_ZfxRoom.z > 0.5)
    {
        float4 glowing = ZfxReadAirLight(input.uv, depth);
        color = color * (1.0 - glowing.a) + glowing.rgb;
    }
    return float4(ZfxCompress(color * through + ZfxExpand(front)), 1.0);
}

#endif
