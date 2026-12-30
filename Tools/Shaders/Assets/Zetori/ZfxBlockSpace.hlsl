// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

#ifndef ZFX_BLOCK_SPACE_INCLUDED
#define ZFX_BLOCK_SPACE_INCLUDED

#define ZFX_BLOCKS int3(160, 80, 160)
#define ZFX_PROBES int3(40, 20, 40)

static const float ZfxBlockSize = 0.5;
static const float ZfxProbeSize = 2.0;
static const float ZfxBrightestGlow = 4.0;

float4 _ZfxGridStart;

float3 ZfxBlockPlace(float3 world) { return (world - _ZfxGridStart.xyz) / ZfxBlockSize; }

int3 ZfxBlockAt(float3 world) { return int3(floor(ZfxBlockPlace(world))); }

float ZfxInsideGrid(float3 world)
{
    float3 place = ZfxBlockPlace(world);
    float3 room = min(place, ZFX_BLOCKS - place) * ZfxBlockSize;
    return saturate((min(room.x, min(room.y, room.z)) - 1.5) / 6.0);
}

bool ZfxIsBlock(int3 block) { return all(block >= 0) && all(block < ZFX_BLOCKS); }

#endif
