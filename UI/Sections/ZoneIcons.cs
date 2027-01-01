// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Icons;

namespace Zetori.UI.Sections
{
    internal static class ZoneIcons
    {
        internal static IconGlyph Of(GTZone zone) => zone switch
        {
            GTZone.forest or GTZone.bayou or GTZone.forestWithCity => IconGlyph.Tree,
            GTZone.city or GTZone.cityNoBuildings or GTZone.cityWithSkyJungle or GTZone.Metropolis => IconGlyph.City,
            GTZone.canyon => IconGlyph.Canyon,
            GTZone.beach => IconGlyph.Palm,
            GTZone.mountain => IconGlyph.Mountains,
            GTZone.skyJungle => IconGlyph.Cloud,
            GTZone.cave => IconGlyph.Cave,
            GTZone.mines or GTZone.drill or GTZone.ghostReactorDrill => IconGlyph.Pickaxe,
            GTZone.monkeBlocks or GTZone.monkeBlocksShared or GTZone.monkeBlocksFeaturedA or GTZone.monkeBlocksFeaturedB => IconGlyph.Blocks,
            GTZone.arcade => IconGlyph.Gamepad,
            GTZone.mall => IconGlyph.Bag,
            GTZone.critters => IconGlyph.Paw,
            GTZone.ghostReactor or GTZone.ghostReactorTunnel => IconGlyph.Ghost,
            GTZone.spaceMap => IconGlyph.Planet,
            GTZone.arena or GTZone.ranked or GTZone.GTFC => IconGlyph.Trophy,
            GTZone.tutorial => IconGlyph.Checklist,
            GTZone.rotating => IconGlyph.Replay,
            GTZone.basement or GTZone.attic => IconGlyph.Layers,
            GTZone.eventZone => IconGlyph.Burst,
            GTZone.hoverboard => IconGlyph.Gauge,
            GTZone.SilverbackStudios or GTZone.VIMExperience1 or GTZone.VIMExperience2 or GTZone.VIMExperience3 or GTZone.VIMExperience4 => IconGlyph.Camcorder,
            _ => IconGlyph.Map
        };
    }
}
