// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZFX_PROBES_INCLUDED
#define ZFX_PROBES_INCLUDED

#include "ZfxBlockSpace.hlsl"

Texture3D<float4> _ZfxBlocks;
Texture3D<float4> _ZfxProbes;

bool ZfxIsProbe(int3 probe) { return all(probe >= 0) && all(probe < ZFX_PROBES); }

int3 ZfxProbeTexel(int3 probe, int side) { return int3(probe.xy, probe.z + side * ZFX_PROBES.z); }

float ZfxProbeTrust(int3 probe) { return ZfxIsProbe(probe) ? _ZfxProbes.Load(int4(probe, 0)).a : 0.0; }

float3 ZfxProbeLight(int3 probe, float3 direction)
{
    float3 share = direction * direction;
    int3 side = int3(0, 2, 4) + (direction < 0.0 ? 1 : 0);
    float3 light = _ZfxProbes.Load(int4(ZfxProbeTexel(probe, side.x), 0)).rgb * share.x;
    light += _ZfxProbes.Load(int4(ZfxProbeTexel(probe, side.y), 0)).rgb * share.y;
    return light + _ZfxProbes.Load(int4(ZfxProbeTexel(probe, side.z), 0)).rgb * share.z;
}

float3 ZfxProbePlace(float3 world) { return (world - _ZfxGridStart.xyz) / ZfxProbeSize - 0.5; }

bool ZfxBlocked(float3 from, float3 to)
{
    float3 start = ZfxBlockPlace(from);
    float3 path = ZfxBlockPlace(to) - start;
    int steps = (int)ceil(max(abs(path.x), max(abs(path.y), abs(path.z))) * 1.5);
    for (int i = 1; i < steps; i++)
    {
        int3 block = int3(floor(start + path * ((float)i / steps)));
        if (ZfxIsBlock(block) && _ZfxBlocks.Load(int4(block, 0)).a > 0.0) return true;
    }
    return false;
}

#endif
