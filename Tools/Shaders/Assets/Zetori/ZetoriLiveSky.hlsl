// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZETORI_LIVE_SKY_INCLUDED
#define ZETORI_LIVE_SKY_INCLUDED

TEXTURE2D(_ZetoriLiveAir);
TEXTURE2D(_ZetoriLiveGalaxy);
TEXTURE2D(_ZetoriLiveCloudsA);
TEXTURE2D(_ZetoriLiveCloudsB);
TEXTURE2D(_ZetoriLivePeaks);
float4 _ZetoriLiveSun;
float4 _ZetoriLiveMoon;
float4 _ZetoriLiveNight;
float4 _ZetoriLiveView;
float4 _ZetoriLiveBlend;
float4 _ZetoriLivePeakView;
float4 _ZetoriLiveCloudLight;
float4 _ZetoriLiveCloudColor;
float4x4 _ZetoriLiveStars;
float4x4 _ZetoriLiveGalaxyFrame;

static const float LivePlanet = 6360.0;
static const float LiveAirTop = 6460.0;
static const float LiveEyeHeight = 0.4;
static const float3 LiveRayleigh = float3(5.802e-3, 13.558e-3, 33.1e-3);
static const float3 LiveOzone = float3(1.0e-3, 2.9e-3, 0.13e-3);
static const float LiveMie = 6.0e-3;
static const float LiveMieLoss = 6.7e-3;
static const float LiveSunSize = 0.014;
static const float LiveCloudTexel = 1.0 / 1536.0;
static const float LiveMoonSize = 0.026;
static const float LivePeakSlope = 0.24;
static const float LivePeakReach = 40.0;
static const float LivePeakHeight = 5.0;

float LiveHash(float3 value)
{
    value = frac(value * float3(0.1031, 0.1030, 0.0973));
    value += dot(value, value.yxz + 33.33);
    return frac((value.x + value.y) * value.z);
}

float3 LiveHash3(float3 value)
{
    value = frac(value * float3(0.1031, 0.1030, 0.0973));
    value += dot(value, value.yxz + 33.33);
    return frac((value.xxy + value.yxx) * value.zyx);
}

float LiveNoise(float3 position)
{
    float3 cell = floor(position);
    float3 blend = frac(position);
    blend = blend * blend * blend * (blend * (blend * 6.0 - 15.0) + 10.0);
    float4 near = float4(LiveHash(cell), LiveHash(cell + float3(1, 0, 0)), LiveHash(cell + float3(0, 1, 0)), LiveHash(cell + float3(1, 1, 0)));
    float4 far = float4(LiveHash(cell + float3(0, 0, 1)), LiveHash(cell + float3(1, 0, 1)), LiveHash(cell + float3(0, 1, 1)), LiveHash(cell + float3(1, 1, 1)));
    float4 plane = lerp(near, far, blend.z);
    float2 rows = lerp(plane.xz, plane.yw, blend.x);
    return lerp(rows.x, rows.y, blend.y);
}

float LiveFractal(float3 position, int octaves)
{
    float sum = 0.0;
    float weight = 0.5;
    float total = 0.0;
    for (int i = 0; i < octaves; i++)
    {
        sum += LiveNoise(position) * weight;
        total += weight;
        position = position.yzx * 2.03 + 17.1;
        weight *= 0.5;
    }
    return sum / total;
}

float LiveSphereExit(float radius, float slope, float sphere)
{
    return -radius * slope + sqrt(max(radius * radius * (slope * slope - 1.0) + sphere * sphere, 0.0));
}

float3 LiveDensity(float height)
{
    return float3(exp(-height / 8.0), exp(-height / 1.2), saturate(1.0 - abs(height - 25.0) / 15.0));
}

float3 LiveLoss(float3 density)
{
    return LiveRayleigh * density.x + LiveMieLoss * density.y + LiveOzone * density.z;
}

float3 LiveSunThrough(float radius, float slope)
{
    float horizon = -sqrt(max(1.0 - LivePlanet * LivePlanet / (radius * radius), 0.0));
    float open = smoothstep(horizon - 0.012, horizon + 0.012, slope);
    if (open <= 0.0) return 0.0;
    float reach = LiveSphereExit(radius, max(slope, horizon), LiveAirTop);
    float3 depth = 0.0;
    float before = 0.0;
    for (int i = 0; i < 10; i++)
    {
        float share = (i + 1.0) / 10.0;
        float after = reach * share * share;
        float middle = 0.5 * (before + after);
        float height = sqrt(radius * radius + middle * middle + 2.0 * radius * middle * slope) - LivePlanet;
        depth += LiveLoss(LiveDensity(max(height, 0.0))) * (after - before);
        before = after;
    }
    return exp(-depth) * open;
}

float LiveForward(float cosine, float g)
{
    float base = 1.0 + g * g - 2.0 * g * cosine;
    return (1.0 - g * g) / (4.0 * PI * base * sqrt(base));
}

float2 LiveAirUv(float3 direction, float3 sun)
{
    float2 across = normalize(direction.xz + float2(1e-5, 0.0));
    float2 toward = normalize(sun.xz + float2(1e-5, 0.0));
    float turn = acos(clamp(dot(across, toward), -1.0, 1.0)) * INV_PI;
    float height = asin(clamp(direction.y, -1.0, 1.0)) / HALF_PI;
    return float2(turn, 0.5 + 0.5 * sign(height) * sqrt(abs(height)));
}

float3 LiveAir(float3 direction)
{
    return SAMPLE_TEXTURE2D_LOD(_ZetoriLiveAir, sampler_LinearClamp, LiveAirUv(direction, _ZetoriLiveSun.xyz), 0).rgb;
}

float2 LiveCloudUv(float3 direction)
{
    return direction.xz / (1.0 + max(direction.y, 0.0)) * 0.5 + 0.5;
}

float4 LiveClouds(float3 direction)
{
    float2 uv = LiveCloudUv(direction);
    float4 clouds = 0.0;
    for (int i = 0; i < 4; i++)
    {
        float2 spot = uv + (float2(i & 1, i >> 1) * 1.5 - 0.75) * LiveCloudTexel;
        clouds += lerp(SAMPLE_TEXTURE2D_LOD(_ZetoriLiveCloudsA, sampler_LinearClamp, spot, 0), SAMPLE_TEXTURE2D_LOD(_ZetoriLiveCloudsB, sampler_LinearClamp, spot, 0), _ZetoriLiveBlend.x) * 0.25;
    }
    float shown = smoothstep(0.0, 0.05, direction.y);
    return lerp(float4(0.0, 0.0, 0.0, 1.0), clouds, shown);
}

float3 LiveGalaxy(float3 direction)
{
    float3 local = mul((float3x3)_ZetoriLiveGalaxyFrame, direction);
    float2 uv = float2(atan2(local.x, local.z) * (0.5 * INV_PI) + 0.5, asin(clamp(local.y, -1.0, 1.0)) * (2.0 * INV_PI) + 0.5);
    float3 color = SAMPLE_TEXTURE2D_LOD(_ZetoriLiveGalaxy, sampler_LinearRepeat, float2(uv.x, clamp(uv.y, 0.002, 0.998)), 0).rgb;
    return color * smoothstep(0.0, 0.12, uv.y) * smoothstep(1.0, 0.88, uv.y);
}

float3 LiveStarLayer(float3 direction, float grid, float share, float brightness, float footprint, float twinkle)
{
    float3 size = abs(direction);
    float3 faced = size.x > size.y && size.x > size.z ? float3(direction.yz / size.x, direction.x > 0.0 ? 1.0 : 2.0)
        : size.y > size.z ? float3(direction.xz / size.y, direction.y > 0.0 ? 3.0 : 4.0)
        : float3(direction.xy / size.z, direction.z > 0.0 ? 5.0 : 6.0);
    float2 position = faced.xy * grid;
    float2 cell = floor(position);
    float3 seed = float3(cell, faced.z * 71.0 + grid + _ZetoriLiveNight.w);
    float3 random = LiveHash3(seed);
    if (random.x > share) return 0.0;
    float3 look = LiveHash3(seed + 127.7);
    float2 center = cell + 0.25 + 0.5 * float2(random.y, random.z);
    float magnitude = 0.12 + 0.88 * pow(look.x, 11.0);
    float radius = max(footprint, 0.0009) * (0.75 + 0.55 * magnitude);
    float away = length(position - center) / grid / radius;
    float flicker = 1.0 + (sin(_ZetoriLiveBlend.y * (2.0 + 5.0 * look.y) + look.z * 400.0) * 0.6) * twinkle;
    float3 hue = look.y < 0.5 ? lerp(float3(0.62, 0.75, 1.0), 1.0, look.y * 2.0) : lerp(1.0, float3(1.0, 0.72, 0.48), look.y * 2.0 - 1.0);
    return hue * (exp(-away * away * 1.6) * magnitude * brightness * flicker);
}

float3 LiveStarField(float3 direction, float footprint, float galaxy)
{
    float3 local = mul((float3x3)_ZetoriLiveStars, direction);
    float twinkle = lerp(0.85, 0.25, saturate(direction.y * 1.6));
    float3 stars = LiveStarLayer(local, 21.0, 0.32, 5.0, footprint * 1.25, twinkle);
    stars += LiveStarLayer(local, 54.0, 0.3, 1.6, footprint, twinkle);
    stars += LiveStarLayer(local, 118.0, saturate(0.14 + galaxy * 1.6), 0.55, footprint, twinkle);
    stars += LiveStarLayer(local, 190.0, saturate(0.07 + galaxy * 2.4), 0.3, footprint, twinkle);
    return stars;
}

float3 LiveMeteor(float3 direction)
{
    float cycle = _ZetoriLiveBlend.y * 0.09;
    float index = floor(cycle) + _ZetoriLiveNight.w;
    float progress = frac(cycle) * 11.0;
    if (progress > 1.0 || LiveHash(float3(index, 9.0, 2.0)) > 0.55) return 0.0;
    float angle = LiveHash(float3(index, 1.0, 2.0)) * TWO_PI;
    float3 start = normalize(float3(sin(angle), lerp(0.4, 1.0, LiveHash(float3(index, 3.0, 4.0))), cos(angle)));
    float3 along = normalize(cross(start, float3(0.0, 1.0, 0.0)) * (LiveHash(float3(index, 5.0, 6.0)) > 0.5 ? 1.0 : -1.0) - float3(0.0, 0.5, 0.0));
    float3 offset = direction - normalize(start + along * progress * 0.55);
    float behind = -dot(offset, along);
    float tail = saturate(1.0 - behind / 0.2) * step(0.0, behind);
    return float3(0.8, 0.92, 1.0) * (tail * tail * smoothstep(0.0024, 0.0, length(offset + along * behind)) * sin(progress * PI) * 2.5);
}

float4 LiveMoonDisc(float3 direction)
{
    float3 moon = _ZetoriLiveMoon.xyz;
    float facing = dot(direction, moon);
    if (facing < 0.99) return 0.0;
    float3 side = normalize(cross(float3(0.0, 1.0, 0.0), moon));
    float3 up = cross(moon, side);
    float2 disc = float2(dot(direction, side), dot(direction, up)) / LiveMoonSize;
    float radius = length(disc);
    float cover = smoothstep(1.0, 0.965, radius);
    if (cover <= 0.0) return 0.0;
    float depth = sqrt(saturate(1.0 - radius * radius));
    float3 local = float3(disc, depth);
    float3 normal = normalize(side * disc.x + up * disc.y - moon * depth);
    float seas = smoothstep(0.42, 0.62, LiveFractal(local * 1.7 + 4.2, 4));
    float rough = LiveFractal(local * 7.0 + 9.0, 4);
    float3 spot = local * 5.0;
    float3 cell = floor(spot);
    float rim = 0.0;
    for (int i = 0; i < 8; i++)
    {
        float3 corner = cell + float3(i & 1, (i >> 1) & 1, i >> 2) - step(frac(spot), 0.5);
        float3 random = LiveHash3(corner);
        float reach = length(spot - corner - random) / (0.18 + 0.3 * random.x);
        rim += smoothstep(1.25, 1.0, reach) * smoothstep(0.7, 1.0, reach) * 0.22 - smoothstep(0.95, 0.4, reach) * 0.1;
    }
    float ground = lerp(0.95, 0.48, seas) * (0.8 + 0.4 * rough) + rim * (1.0 - seas * 0.6);
    float lit = saturate(dot(normal, _ZetoriLiveSun.xyz) * 1.25 + (rough - 0.5) * 0.12);
    return float4(float3(1.0, 0.96, 0.9) * ground * (sqrt(lit) * 1.9 + 0.012), cover);
}

float3 LiveBehindClouds(float3 direction, float footprint, bool discs)
{
    float3 upward = float3(direction.x, max(direction.y, 0.0), direction.z);
    float3 air = LiveAir(normalize(upward + float3(0.0, 1e-4, 0.0))) * _ZetoriLiveView.x;
    float night = _ZetoriLiveNight.x;
    float low = exp(-max(direction.y, 0.0) * 5.0);
    float moonlight = _ZetoriLiveMoon.w * night;
    float3 color = air + (float3(0.0042, 0.0072, 0.0155) + float3(0.005, 0.0062, 0.0075) * low) * night;
    color += float3(0.012, 0.021, 0.042) * (moonlight * (0.6 + 0.5 * low));
    float clear = smoothstep(-0.005, 0.22, direction.y);
    float moonFacing = saturate(dot(direction, _ZetoriLiveMoon.xyz));
    color += float3(0.55, 0.68, 1.0) * (moonlight * (pow(moonFacing, 900.0) * 0.2 + pow(moonFacing, 60.0) * 0.035));
    if (night > 0.001 && direction.y > -0.01)
    {
        float3 galaxy = LiveGalaxy(direction);
        float faint = clear * night * (1.0 - 0.72 * moonlight);
        color += galaxy * (_ZetoriLiveNight.z * faint);
        if (discs) color += (LiveStarField(direction, footprint, dot(galaxy, 0.34)) + LiveMeteor(direction)) * (_ZetoriLiveNight.y * night * smoothstep(0.0, 0.14, direction.y) * (1.0 - 0.45 * moonlight));
    }
    float sunFacing = dot(direction, _ZetoriLiveSun.xyz);
    if (sunFacing < 0.9 && !discs) return color;
    float3 sunlight = sunFacing > 0.9 ? LiveSunThrough(LivePlanet + LiveEyeHeight, direction.y) : 0.0;
    float halo = pow(saturate(sunFacing), 700.0) * 0.9 + pow(saturate(sunFacing), 60.0) * 0.1;
    color += sunlight * (halo * _ZetoriLiveSun.w);
    if (discs)
    {
        float4 moon = LiveMoonDisc(direction);
        float3 through = moon.a > 0.0 ? LiveSunThrough(LivePlanet + LiveEyeHeight, max(direction.y, 0.02)) : 0.0;
        color = lerp(color, air + moon.rgb * through * lerp(0.35, 1.0, night), moon.a * smoothstep(-0.01, 0.03, direction.y));
    }
    return color;
}

float3 LiveSunDisc(float3 direction, float footprint)
{
    float facing = dot(direction, _ZetoriLiveSun.xyz);
    if (facing < 0.999) return 0.0;
    float away = acos(min(facing, 1.0));
    float disc = smoothstep(LiveSunSize + footprint, LiveSunSize - footprint, away) * smoothstep(-0.004, 0.004, direction.y);
    float3 light = LiveSunThrough(LivePlanet + LiveEyeHeight, direction.y);
    light /= max(max(light.r, max(light.g, light.b)), 0.18);
    return pow(max(light, 0.0), 0.4) * (disc * 16.0 * _ZetoriLiveSun.w);
}

float4 LivePeaks(float3 direction, float3 rim)
{
    if (_ZetoriLivePeakView.x <= 0.0 || direction.y < -0.002) return 0.0;
    float slope = direction.y / max(length(direction.xz), 1e-4) / (LivePeakSlope * _ZetoriLivePeakView.x);
    if (slope >= 1.0) return 0.0;
    float2 uv = float2(atan2(direction.x, direction.z) * (0.5 * INV_PI) + 0.5, clamp(slope, 0.001, 0.999));
    float4 peak = SAMPLE_TEXTURE2D_LOD(_ZetoriLivePeaks, sampler_LinearRepeat, uv, 0);
    float cover = saturate(peak.a * 5.0);
    if (cover <= 0.01) return 0.0;
    peak.rgb /= cover;
    float height = saturate((peak.a / cover - 0.2) / 0.8) * LivePeakHeight;
    float2 lean = peak.rg * 2.0 - 1.0;
    float3 normal = float3(lean.x, sqrt(saturate(1.0 - dot(lean, lean))), lean.y);
    float snow = smoothstep(0.95, 1.7, height + (normal.y - 0.62) * 1.8) * smoothstep(0.3, 0.55, normal.y);
    float3 ground = lerp(float3(0.1, 0.115, 0.085), float3(0.17, 0.165, 0.165), smoothstep(0.2, 0.9, height));
    ground = lerp(ground, float3(0.78, 0.82, 0.88), snow);
    float3 above = LiveAir(float3(0.0, 1.0, 0.0)) * _ZetoriLiveView.x + float3(0.006, 0.009, 0.016) * _ZetoriLiveNight.x;
    float3 light = _ZetoriLiveCloudColor.rgb * (saturate(dot(normal, _ZetoriLiveCloudLight.xyz)) * 0.62) + (above * 1.3 + rim * 0.35) * (0.55 + 0.45 * normal.y);
    float away = peak.b * LivePeakReach;
    float3 veil = lerp(LiveAir(normalize(float3(direction.x, 0.3, direction.z))) * _ZetoriLiveView.x + float3(0.006, 0.01, 0.018) * _ZetoriLiveNight.x, rim, 0.35);
    float3 color = lerp(veil, ground * light, exp(-away * (0.018 + 0.03 * _ZetoriLiveView.w)));
    return float4(lerp(color, rim, exp(-max(direction.y, 0.0) * 42.0) * 0.9), cover * _ZetoriLivePeakView.y);
}

float3 LiveSkyColor(float3 direction, float footprint, bool discs)
{
    float3 color = LiveBehindClouds(direction, footprint, discs);
    float4 clouds = LiveClouds(direction);
    color = color * clouds.a + clouds.rgb;
    float luma = dot(color, float3(0.2126, 0.7152, 0.0722));
    color = max(lerp(luma, color, _ZetoriLiveView.z), 0.0);
    float3 level = normalize(float3(direction.x, 0.0, direction.z) + float3(0.0, 0.025, 1e-5));
    float3 rim = LiveAir(level) * _ZetoriLiveView.x + float3(0.0082, 0.0125, 0.021) * _ZetoriLiveNight.x * (1.0 + _ZetoriLiveMoon.w);
    rim *= 1.0 - 0.45 * _ZetoriLiveBlend.w;
    float4 peaks = LivePeaks(direction, rim);
    float haze = exp(-abs(direction.y) * 11.0) * _ZetoriLiveView.w;
    haze = max(haze, exp(-abs(direction.y) * 38.0) * 0.9);
    haze = direction.y < 0.0 ? max(haze, saturate(-direction.y * 6.0)) : haze;
    color = lerp(color, rim * lerp(1.0, 0.42, saturate(-direction.y * 3.5)), saturate(haze));
    color = lerp(color, peaks.rgb, peaks.a);
    if (discs) color += LiveSunDisc(direction, footprint) * (clouds.a * (1.0 - peaks.a));
    color *= _ZetoriLiveView.y;
    return color / (1.0 + 0.92 * max(color.r, max(color.g, color.b)));
}

#endif
