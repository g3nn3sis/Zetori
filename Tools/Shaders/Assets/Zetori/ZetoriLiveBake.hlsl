// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZETORI_LIVE_BAKE_INCLUDED
#define ZETORI_LIVE_BAKE_INCLUDED

#include "ZetoriLiveSky.hlsl"

TEXTURE3D(_ZetoriLiveNoise);
float4 _ZetoriLiveTarget;
float4 _ZetoriLiveWeather;

static const float LiveCloudBase = 1.2;
static const float LiveCloudTop = 3.0;
static const float LiveCirrusHeight = 9.0;
static const float LiveCloudLoss = 16.0;

static const float PeakNearest = 9.0;
static const float PeakFurthest = 36.0;
static const int PeakSteps = 320;

float2 PeakHash(float2 cell)
{
    float3 value = frac(cell.xyx * float3(0.1031, 0.1030, 0.0973));
    value += dot(value, value.yzx + 33.33);
    return frac((value.xx + value.yz) * value.zy);
}

float PeakNoise(float2 position)
{
    float2 cell = floor(position);
    float2 inside = position - cell;
    float2 blend = inside * inside * inside * (inside * (inside * 6.0 - 15.0) + 10.0);
    float4 corners;
    for (int i = 0; i < 4; i++)
    {
        float2 offset = float2(i & 1, i >> 1);
        corners[i] = dot(PeakHash(cell + offset) * 2.0 - 1.0, inside - offset);
    }
    return lerp(lerp(corners.x, corners.y, blend.x), lerp(corners.z, corners.w, blend.x), blend.y);
}

float PeakGround(float2 place, int octaves)
{
    float away = length(place);
    float group = smoothstep(-0.28, 0.3, PeakNoise(place * 0.045 + 11.0) + 0.35 * PeakNoise(place * 0.11 + 31.0));
    float2 spot = place * 0.115 + 0.35 * float2(PeakNoise(place * 0.21 + 3.0), PeakNoise(place * 0.21 + 57.0));
    float ridge = 0.0;
    float strength = 0.58;
    float carried = 1.0;
    for (int i = 0; i < octaves; i++)
    {
        float crest = 1.0 - abs(PeakNoise(spot)) * 1.8;
        crest *= crest;
        ridge += crest * strength * carried;
        carried = saturate(crest * 1.3);
        strength *= 0.48;
        spot = float2(spot.x * 1.66 - spot.y * 1.2, spot.x * 1.2 + spot.y * 1.66) + 7.3;
    }
    return lerp(0.12, 1.0, group) * ridge * sqrt(ridge) * 4.1 * smoothstep(PeakNearest - 1.0, 17.0, away);
}

float2 LiveBakeUv(MapVaryings input) { return input.positionCS.xy * _ZetoriLiveTarget.zw; }

float LiveTiledGradient(float3 position, float period)
{
    float3 cell = floor(position);
    float3 inside = position - cell;
    float3 blend = inside * inside * inside * (inside * (inside * 6.0 - 15.0) + 10.0);
    float corners[8];
    for (int i = 0; i < 8; i++)
    {
        float3 offset = float3(i & 1, (i >> 1) & 1, i >> 2);
        float3 corner = cell + offset;
        corner -= floor(corner / period) * period;
        float3 slope = LiveHash3(corner + period * 3.7) * 2.0 - 1.0;
        corners[i] = dot(slope, inside - offset);
    }
    float4 rows = lerp(float4(corners[0], corners[2], corners[4], corners[6]), float4(corners[1], corners[3], corners[5], corners[7]), blend.x);
    float2 planes = lerp(rows.xz, rows.yw, blend.y);
    return lerp(planes.x, planes.y, blend.z);
}

float LiveTiledCells(float3 position, float period)
{
    float3 cell = floor(position);
    float3 inside = position - cell;
    float nearest = 1.0;
    for (int z = -1; z <= 1; z++)
    {
        for (int y = -1; y <= 1; y++)
        {
            for (int x = -1; x <= 1; x++)
            {
                float3 offset = float3(x, y, z);
                float3 corner = cell + offset;
                corner -= floor(corner / period) * period;
                float3 apart = offset + LiveHash3(corner + period * 1.3) - inside;
                nearest = min(nearest, dot(apart, apart));
            }
        }
    }
    return 1.0 - sqrt(saturate(nearest));
}

float4 LiveNoiseFragment(MapVaryings input) : SV_Target
{
    float3 position = float3(LiveBakeUv(input), _ZetoriLiveWeather.w);
    float billow = 0.0;
    float weight = 0.5;
    for (int octave = 0; octave < 4; octave++)
    {
        float period = 4.0 * (1 << octave);
        billow += LiveTiledGradient(position * period, period) * weight;
        weight *= 0.5;
    }
    billow = saturate(billow * 1.1 + 0.5);
    float cells = LiveTiledCells(position * 4.0, 4.0) * 0.625 + LiveTiledCells(position * 8.0, 8.0) * 0.25 + LiveTiledCells(position * 16.0, 16.0) * 0.125;
    float fine = LiveTiledCells(position * 6.0, 6.0) * 0.55 + LiveTiledCells(position * 12.0, 12.0) * 0.3 + LiveTiledCells(position * 24.0, 24.0) * 0.15;
    float shape = saturate((billow - (cells - 1.0)) / (2.0 - cells));
    return float4(shape, fine, billow, cells);
}

float4 LiveAirFragment(MapVaryings input) : SV_Target
{
    float2 uv = LiveBakeUv(input);
    float turn = uv.x * PI;
    float height = uv.y * 2.0 - 1.0;
    height = sign(height) * height * height * HALF_PI;
    float sunSlope = _ZetoriLiveSun.y;
    float sunFlat = sqrt(saturate(1.0 - sunSlope * sunSlope));
    float3 direction = float3(sin(turn) * cos(height), sin(height), cos(turn) * cos(height));
    float cosine = dot(direction, float3(0.0, sunSlope, sunFlat));
    float eye = LivePlanet + LiveEyeHeight;
    float ground = -eye * direction.y - sqrt(max(eye * eye * (direction.y * direction.y - 1.0) + LivePlanet * LivePlanet, 0.0));
    bool lands = direction.y < 0.0 && eye * eye * (direction.y * direction.y - 1.0) + LivePlanet * LivePlanet > 0.0;
    float reach = lands ? ground : LiveSphereExit(eye, direction.y, LiveAirTop);
    float rayleighPhase = 3.0 / (16.0 * PI) * (1.0 + cosine * cosine);
    float miePhase = LiveForward(cosine, 0.76);
    float3 light = 0.0;
    float3 through = 1.0;
    float before = 0.0;
    const int steps = 40;
    for (int i = 0; i < steps; i++)
    {
        float share = (i + 1.0) / steps;
        float after = reach * share * share;
        float stride = after - before;
        float middle = 0.5 * (before + after);
        before = after;
        float radius = sqrt(eye * eye + middle * middle + 2.0 * eye * middle * direction.y);
        float3 density = LiveDensity(max(radius - LivePlanet, 0.0));
        float slope = (eye * sunSlope + middle * cosine) / radius;
        float3 loss = max(LiveLoss(density), 1e-7);
        float3 rayleigh = LiveRayleigh * density.x;
        float mie = LiveMie * density.y;
        float3 sunlight = LiveSunThrough(radius, slope);
        float3 spread = LiveSunThrough(radius, slope * 0.75 + 0.22) * smoothstep(-0.32, 0.1, slope);
        float3 source = sunlight * (rayleigh * rayleighPhase + mie * miePhase) + spread * (rayleigh + mie) * 0.034;
        float3 kept = exp(-loss * stride);
        light += through * source * (1.0 - kept) / loss;
        through *= kept;
    }
    return float4(light, 1.0);
}

float4 LiveGalaxyFragment(MapVaryings input) : SV_Target
{
    float2 uv = LiveBakeUv(input);
    float along = (uv.x - 0.5) * TWO_PI;
    float across = (uv.y - 0.5) * HALF_PI;
    float3 direction = float3(sin(along) * cos(across), sin(across), cos(along) * cos(across));
    float3 seeded = direction + _ZetoriLiveNight.w * 0.37;
    float3 warp = float3(LiveFractal(seeded * 3.0, 5), LiveFractal(seeded * 3.0 + 31.0, 5), LiveFractal(seeded * 3.0 + 57.0, 5)) - 0.5;
    float bent = across + warp.x * 0.16 + sin(along * 2.0 + 1.0) * 0.015;
    float bulge = exp(-along * along * 1.5);
    float width = 0.085 + 0.1 * bulge + 0.03 * warp.y;
    float band = exp(-bent * bent / (width * width));
    float wide = exp(-bent * bent / (width * width * 7.0));
    float clumps = LiveFractal(seeded * 7.0 + warp * 2.6, 7);
    float wisps = LiveFractal(seeded * 17.0 + warp * 5.0, 6);
    float glow = band * (0.3 + 1.5 * pow(saturate(clumps), 1.7)) + wide * 0.17 * (0.5 + clumps);
    float ridge = 1.0 - abs(LiveFractal(seeded * 5.5 + warp * 3.4 + 11.0, 7) * 2.0 - 1.0);
    float lane = exp(-pow(abs(bent + 0.012 + warp.z * 0.1) / (width * 0.62), 2.0));
    float dust = saturate(smoothstep(0.62, 0.95, ridge) * 1.1 + smoothstep(0.52, 0.72, wisps) * 0.45) * lane;
    float3 warm = float3(1.0, 0.76, 0.52);
    float3 cool = float3(0.52, 0.66, 1.0);
    float3 color = lerp(cool, warm, saturate(bulge * 0.95 + (clumps - 0.45) * 0.7)) * glow * (0.7 + 0.8 * bulge);
    color *= lerp(1.0, float3(0.12, 0.07, 0.05), dust);
    float clouds = smoothstep(0.6, 0.82, LiveFractal(seeded * 9.0 + 73.0, 6)) * band;
    color += float3(1.0, 0.24, 0.42) * clouds * 0.42;
    color += float3(0.2, 0.55, 0.75) * smoothstep(0.64, 0.85, LiveFractal(seeded * 8.0 + 143.0, 6)) * band * 0.35;
    return float4(color * 0.2, 1.0);
}

float LiveCloudAmount(float3 place, float rise, bool detailed)
{
    float3 blown = float3(place.x + _ZetoriLiveWeather.y, place.y, place.z + _ZetoriLiveWeather.z);
    float region = SAMPLE_TEXTURE3D_LOD(_ZetoriLiveNoise, sampler_LinearRepeat, float3(blown.xz / 43.0, 0.31).xzy, 0).b;
    float cover = saturate(_ZetoriLiveWeather.x + (region - 0.5) * 1.1);
    float shape = SAMPLE_TEXTURE3D_LOD(_ZetoriLiveNoise, sampler_LinearRepeat, blown / 7.6 + 0.13, 0).r;
    float profile = smoothstep(0.0, 0.1, rise) * smoothstep(1.0, lerp(0.15, 0.55, cover), rise);
    float amount = saturate((shape * profile - (1.0 - cover)) / max(cover, 0.05));
    if (amount <= 0.0 || !detailed) return amount;
    float3 fine = blown / 1.7;
    float erosion = SAMPLE_TEXTURE3D_LOD(_ZetoriLiveNoise, sampler_LinearRepeat, fine, 0).g * 0.7 + SAMPLE_TEXTURE3D_LOD(_ZetoriLiveNoise, sampler_LinearRepeat, fine * 3.3, 0).g * 0.3;
    float edge = lerp(erosion, 1.0 - erosion, saturate(rise * 4.0));
    return saturate((amount - edge * 0.42) / 0.4);
}

float LiveCloudHeight(float3 place) { return length(place + float3(0.0, LivePlanet, 0.0)) - LivePlanet; }

float LiveCloudRise(float3 place) { return saturate((LiveCloudHeight(place) - LiveCloudBase) / (LiveCloudTop - LiveCloudBase)); }

float LiveCloudShade(float3 place)
{
    static const float strides[6] = { 0.06, 0.12, 0.22, 0.4, 0.75, 1.3 };
    float depth = 0.0;
    float travelled = 0.0;
    for (int i = 0; i < 6; i++)
    {
        travelled += strides[i];
        float3 spot = place + _ZetoriLiveCloudLight.xyz * (travelled - strides[i] * 0.5);
        depth += LiveCloudAmount(spot, LiveCloudRise(spot), i < 2) * strides[i];
    }
    return depth * LiveCloudLoss;
}

float LiveCloudScatter(float depth, float cosine)
{
    float light = 0.0;
    float share = 1.0;
    float spread = 1.0;
    for (int i = 0; i < 4; i++)
    {
        float phase = lerp(LiveForward(cosine, -0.25 * spread), LiveForward(cosine, 0.78 * spread), 0.68);
        light += share * exp(-depth * spread) * phase;
        share *= 0.62;
        spread *= 0.42;
    }
    return light;
}

float4 LiveCloudsFragment(MapVaryings input) : SV_Target
{
    float2 disc = LiveBakeUv(input) * 2.0 - 1.0;
    float square = dot(disc, disc);
    if (square > 1.06) return float4(0.0, 0.0, 0.0, 1.0);
    float3 direction = normalize(float3(2.0 * disc.x, max(1.0 - square, 0.0), 2.0 * disc.y) + float3(0.0, 0.004, 0.0));
    float eye = LivePlanet + LiveEyeHeight;
    float enter = LiveSphereExit(eye, direction.y, LivePlanet + LiveCloudBase);
    float leave = LiveSphereExit(eye, direction.y, LivePlanet + LiveCloudTop);
    float3 start = float3(0.0, LiveEyeHeight, 0.0);
    float cosine = dot(direction, _ZetoriLiveCloudLight.xyz);
    float3 sunlight = _ZetoriLiveCloudColor.rgb;
    float exposure = _ZetoriLiveView.x;
    float3 zenith = LiveAir(float3(0.0, 1.0, 0.0)) * exposure;
    float3 side = LiveAir(normalize(float3(direction.x, 0.12, direction.z))) * exposure;
    float3 nightAir = float3(0.004, 0.006, 0.011) * _ZetoriLiveNight.x * (1.0 + 3.0 * _ZetoriLiveMoon.w);
    float3 ambientTop = zenith * 0.85 + side * 0.35 + nightAir;
    float3 ambientBase = zenith * 0.22 + side * 0.24 + nightAir * 0.5;
    float3 behind = LiveAir(normalize(float3(direction.x, max(direction.y, 0.015), direction.z))) * exposure + nightAir;

    float3 light = 0.0;
    float through = 1.0;
    float reach = min(leave - enter, 9.0);
    int steps = (int)lerp(96.0, 60.0, saturate(direction.y * 1.5));
    float stride = reach / steps;
    float jitter = LiveHash(float3(input.positionCS.xy, 3.0));
    float seen = 0.0;
    for (int i = 0; i < steps && through > 0.01; i++)
    {
        float travelled = enter + (i + 0.25 + jitter * 0.5) * stride;
        float3 place = start + direction * travelled;
        float rise = LiveCloudRise(place);
        float amount = LiveCloudAmount(place, rise, true);
        if (amount <= 0.001) continue;
        float loss = amount * LiveCloudLoss;
        float shade = LiveCloudShade(place);
        float powder = 1.0 - 0.75 * exp(-loss * 0.55 - shade * 0.35);
        float3 source = sunlight * (LiveCloudScatter(shade, cosine) * lerp(1.0, powder, saturate(0.6 - cosine * 0.6)));
        source += lerp(ambientBase, ambientTop, rise) * (0.55 + 0.45 * exp(-amount * 1.5)) * _ZetoriLiveCloudColor.a;
        float kept = exp(-loss * stride);
        light += through * source * (1.0 - kept);
        seen += through * (1.0 - kept) * travelled;
        through *= kept;
    }
    float solid = 1.0 - through;
    if (solid > 0.001)
    {
        float haze = 1.0 - exp(-max(seen / solid - 4.0, 0.0) / 24.0);
        light = lerp(light, behind * solid, haze);
        float near = exp(-max(seen / solid - 14.0, 0.0) / 16.0);
        light *= near;
        through = lerp(1.0, through, near);
    }

    float high = LiveSphereExit(eye, direction.y, LivePlanet + LiveCirrusHeight);
    float2 streak = (direction.xz * high + _ZetoriLiveWeather.yz * 1.7) / float2(150.0, 90.0);
    float veil = SAMPLE_TEXTURE3D_LOD(_ZetoriLiveNoise, sampler_LinearRepeat, float3(streak, 0.7), 0).b * 0.6
        + SAMPLE_TEXTURE3D_LOD(_ZetoriLiveNoise, sampler_LinearRepeat, float3(streak * float2(2.3, 3.9), 0.2), 0).b * 0.4;
    veil = smoothstep(0.5, 0.95, veil + _ZetoriLiveWeather.x * 0.12) * 0.5 * smoothstep(0.02, 0.2, direction.y);
    float3 thin = sunlight * (LiveForward(cosine, 0.6) * 0.8 + 0.09) + ambientTop * 0.6;
    light += through * veil * lerp(thin, behind, 1.0 - exp(-high / 110.0));
    through *= 1.0 - veil;
    return float4(light, through);
}

float4 LiveMapFragment(MapVaryings input) : SV_Target
{
    float2 uv = LiveBakeUv(input);
    float turn = (uv.x - 0.5) * TWO_PI;
    float height = (uv.y - 0.5) * PI;
    float3 direction = float3(sin(turn) * cos(height), sin(height), cos(turn) * cos(height));
    return float4(LiveSkyColor(direction, 0.01, false), 1.0);
}

float4 LivePeaksFragment(MapVaryings input) : SV_Target
{
    float2 uv = LiveBakeUv(input);
    float angle = (uv.x - 0.5) * TWO_PI;
    float2 forward = float2(sin(angle), cos(angle));
    float rise = uv.y * LivePeakSlope;
    float before = PeakNearest;
    float away = PeakNearest;
    bool found = false;
    for (int i = 0; i < PeakSteps && !found; i++)
    {
        before = away;
        away = PeakNearest * pow(PeakFurthest / PeakNearest, (i + 1.0) / PeakSteps);
        found = PeakGround(forward * away, 7) > rise * away;
    }
    if (!found) return 0.0;
    for (int refine = 0; refine < 6; refine++)
    {
        float middle = 0.5 * (before + away);
        if (PeakGround(forward * middle, 7) > rise * middle) away = middle;
        else before = middle;
    }
    float2 place = forward * away;
    float width = away * 0.0016;
    float height = PeakGround(place, 8);
    float2 climb = float2(PeakGround(place + float2(width, 0.0), 8) - PeakGround(place - float2(width, 0.0), 8), PeakGround(place + float2(0.0, width), 8) - PeakGround(place - float2(0.0, width), 8)) / (2.0 * width);
    float3 normal = normalize(float3(-climb.x, 1.0, -climb.y));
    return float4(normal.xz * 0.5 + 0.5, away / LivePeakReach, 0.2 + 0.8 * saturate(height / LivePeakHeight));
}

#endif
