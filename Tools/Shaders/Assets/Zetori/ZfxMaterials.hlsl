// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZFX_MATERIALS_INCLUDED
#define ZFX_MATERIALS_INCLUDED

#define ZFX_KIND_ROWS 8
#define ZFX_MASK_SIDE 64
#define ZFX_UPRIGHT 8
#define ZFX_SNOW 1
#define ZFX_ROCK 2
#define ZFX_BARK 3
#define ZFX_PLANKS 4
#define ZFX_STONE 5

Texture2D<float4> _ZfxKinds;
Texture2D<float> _ZfxKindMasks;
Texture2DArray _ZfxLayers;
SamplerState zfx_trilinear_repeat_aniso4_sampler;
float4 _ZfxKindShapes[ZFX_KIND_ROWS];
float4 _ZfxMaterial;

static const int ZfxLayerOf[6] = { 0, 0, 1, 2, 3, 1 };
static const float ZfxTileOf[6] = { 1.0, 2.4, 3.0, 2.6, 1.6, 1.0 };
static const float ZfxSlopeOf[6] = { 0.0, 0.9, 1.2, 1.3, 1.8, 0.8 };
static const float ZfxDrawnReliefOf[6] = { 0.0, 0.0, 0.05, 0.02, 0.012, 0.03 };

struct ZfxKind
{
    int kind;
    bool upright;
    float size;
};

struct ZfxPlace
{
    float3 world;
    float3 worldX;
    float3 worldY;
    float3 own;
    float3 ownX;
    float3 ownY;
    float3 facing;
    float3 scale;
    float2 uv;
    float2 uvX;
    float2 uvY;
    float depth;
};

struct ZfxDetail
{
    float3 normal;
    float shade;
    float smooth;
};

int ZfxKindRow(float width, float slices)
{
    for (int row = 0; row < (int)_ZfxMaterial.z; row++)
        if (_ZfxKindShapes[row].x == width && _ZfxKindShapes[row].y == slices) return row;
    return -1;
}

ZfxKind ZfxFindKind(int row, float slice, float2 uv)
{
    ZfxKind found;
    float4 stored = _ZfxKinds.Load(int3(round(slice), row, 0)) * 255.0;
    int mask = (int)round(stored.b);
    int value = (int)round(stored.r);
    if (mask > 0) value = (int)round(_ZfxKindMasks.Load(int3(int2(frac(uv) * ZFX_MASK_SIDE) + int2(0, (mask - 1) * ZFX_MASK_SIDE), 0)) * 255.0);
    found.upright = mask > 0 ? value >= ZFX_UPRIGHT : stored.a > 127.0;
    found.kind = value & (ZFX_UPRIGHT - 1);
    found.size = max(stored.g / 16.0, 0.0625);
    return found;
}

float4 ZfxLayer(float2 uv, float2 across, float2 down, int layer)
{
    return _ZfxLayers.SampleGrad(zfx_trilinear_repeat_aniso4_sampler, float3(uv, layer), across, down);
}

float4 ZfxLayerFarAndNear(float2 uv, float2 across, float2 down, int layer, float far)
{
    const float wide = 0.27;
    float4 found = ZfxLayer(uv, across, down, layer);
    [branch]
    if (far > 0.01) found = lerp(found, ZfxLayer(uv * wide + 0.37, across * wide, down * wide, layer), far);
    return found;
}

float4 ZfxAround(ZfxPlace place, int kind, float far, out float3 slope)
{
    int layer = ZfxLayerOf[kind];
    float scale = 1.0 / ZfxTileOf[kind];
    float3 weight = pow(abs(place.facing), 6.0);
    if (_ZfxMaterial.x < 1.5) weight = weight >= max(weight.x, max(weight.y, weight.z)) ? 1.0 : 0.0;
    weight /= weight.x + weight.y + weight.z;
    weight = weight < 0.04 ? 0.0 : weight;
    float3 spot = place.own * scale;
    float3 across = place.ownX * scale;
    float3 down = place.ownY * scale;
    float4 sum = 0.0;
    slope = 0.0;
    [branch]
    if (weight.x > 0.0)
    {
        float4 side = ZfxLayerFarAndNear(spot.zy, across.zy, down.zy, layer, far) * weight.x;
        slope.zy += side.xy * 2.0 - weight.x;
        sum += side;
    }
    [branch]
    if (weight.y > 0.0)
    {
        float4 side = ZfxLayerFarAndNear(spot.xz, across.xz, down.xz, layer, far) * weight.y;
        slope.xz += side.xy * 2.0 - weight.y;
        sum += side;
    }
    [branch]
    if (weight.z > 0.0)
    {
        float4 side = ZfxLayerFarAndNear(spot.xy, across.xy, down.xy, layer, far) * weight.z;
        slope.xy += side.xy * 2.0 - weight.z;
        sum += side;
    }
    slope = TransformObjectToWorldDir(slope / max(place.scale, 1e-5), false);
    return sum / max(weight.x + weight.y + weight.z, 0.01);
}

float4 ZfxAlong(ZfxPlace place, ZfxKind kind, out float3 slope)
{
    slope = 0.0;
    float area = place.uvX.x * place.uvY.y - place.uvX.y * place.uvY.x;
    if (abs(area) < 1e-14) return float4(0.5, 0.5, 0.5, 0.0);
    float3 right = (place.worldX * place.uvY.y - place.worldY * place.uvX.y) / area;
    float3 up = (place.worldY * place.uvX.x - place.worldX * place.uvY.x) / area;
    float metres = sqrt(max(length(right) * length(up), 1e-8));
    float level = log2(metres / ZfxTileOf[kind.kind] * kind.size);
    float low = floor(level);
    float share = smoothstep(0.35, 0.65, level - low);
    float scale = exp2(share < 0.5 ? low : low + 1.0);
    int layer = ZfxLayerOf[kind.kind];
    float2 uv = kind.upright ? place.uv.yx : place.uv;
    float2 across = kind.upright ? place.uvX.yx : place.uvX;
    float2 down = kind.upright ? place.uvY.yx : place.uvY;
    float4 found = ZfxLayer(uv * scale, across * scale, down * scale, layer);
    [branch]
    if (_ZfxMaterial.x > 1.5 && abs(share - 0.5) < 0.499)
    {
        float other = exp2(share < 0.5 ? low + 1.0 : low);
        found = lerp(found, ZfxLayer(uv * other, across * other, down * other, layer), min(share, 1.0 - share));
    }
    float2 lean = found.xy * 2.0 - 1.0;
    lean = kind.upright ? lean.yx : lean;
    slope = normalize(right) * lean.x + normalize(up) * lean.y;
    return found;
}

float3 ZfxRaise(ZfxPlace place, float3 normal, float2 rise)
{
    float3 first = cross(place.worldY, normal);
    float3 second = cross(normal, place.worldX);
    float facing = dot(place.worldX, first);
    float3 slope = sign(facing) * (rise.x * first + rise.y * second) / max(abs(facing), 1e-9);
    float steep = length(slope);
    return -slope * min(1.0, 0.8 / max(steep, 1e-5));
}

ZfxDetail ZfxDetailed(ZfxPlace place, ZfxKind kind, float3 normal, float2 drawnRise)
{
    ZfxDetail detail;
    float3 slope;
    float far = _ZfxMaterial.x > 1.5 ? smoothstep(8.0, 30.0, place.depth) * 0.7 : 0.0;
    bool grained = kind.kind == ZFX_BARK || kind.kind == ZFX_PLANKS;
    float4 found;
    [branch]
    if (grained) found = ZfxAlong(place, kind, slope);
    else found = ZfxAround(place, kind.kind, far, slope);
    slope *= ZfxSlopeOf[kind.kind];
    if (_ZfxMaterial.x > 1.5) slope += ZfxRaise(place, normal, drawnRise * ZfxDrawnReliefOf[kind.kind]);
    detail.normal = normalize(normal + (slope - normal * dot(slope, normal)) * _ZfxMaterial.y);
    detail.shade = lerp(1.0, found.b * 2.0, min(_ZfxMaterial.y, 1.0));
    detail.smooth = clamp(found.a, 0.01, 1.0);
    return detail;
}

#endif
