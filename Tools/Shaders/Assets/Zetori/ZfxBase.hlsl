// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZFX_BASE_INCLUDED
#define ZFX_BASE_INCLUDED

TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);
TEXTURE2D_ARRAY(_BaseMap_Atlas);
SAMPLER(sampler_BaseMap_Atlas);
TEXTURE2D(_EmissionMap);
TEXTURE2D_ARRAY(_EmissionMap_Atlas);

float4 _BaseMap_ST;
float4 _BaseColor;
float4 _EmissionColor;
float4 _EmissionMap_ST;
int _ColorSource;
int _TransparencyMode;
float _BaseMap_AtlasSlice;
float _BaseMap_AtlasSliceSource;
float _USE_TEX_ARRAY_ATLAS;
float _EmissionMap_AtlasSlice;
float _EmissionToggle;
float _EmissionMaskByBaseMapAlpha;
float _UseVertexColor;
float _Cutoff;

float4 ZfxBaseColor(float4 place, float4 tint)
{
    float2 uv = place.xy * _BaseMap_ST.xy + _BaseMap_ST.zw;
    float slice = _BaseMap_AtlasSliceSource > 0.5 ? place.z : _BaseMap_AtlasSlice;
    float4 packed = SAMPLE_TEXTURE2D_ARRAY(_BaseMap_Atlas, sampler_BaseMap_Atlas, uv, slice);
    float4 plain = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
    float4 base = _USE_TEX_ARRAY_ATLAS > 0.5 ? packed : plain;
    base = _ColorSource == 1 ? base : 1.0;
    base *= _BaseColor;
    return _UseVertexColor > 0.5 ? base * tint : base;
}

float3 ZfxGlow(float2 position, float alpha)
{
    if (_EmissionToggle < 0.5) return 0.0;
    float2 uv = position * _EmissionMap_ST.xy + _EmissionMap_ST.zw;
    float3 packed = SAMPLE_TEXTURE2D_ARRAY_LOD(_EmissionMap_Atlas, sampler_BaseMap_Atlas, uv, _EmissionMap_AtlasSlice, 0).rgb;
    float3 plain = SAMPLE_TEXTURE2D_LOD(_EmissionMap, sampler_BaseMap, uv, 0).rgb;
    float3 glow = _USE_TEX_ARRAY_ATLAS > 0.5 ? packed : plain;
    return glow * _EmissionColor.rgb * (_EmissionMaskByBaseMapAlpha > 0.5 ? alpha : 1.0);
}

#endif
