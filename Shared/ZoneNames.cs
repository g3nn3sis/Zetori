// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Shared
{
    internal static class ZoneNames
    {
        internal static string? Current()
        {
            ZoneManagement? zones = ZoneManagement.instance;
            if (zones == null || zones.activeZones.Count == 0) return null;
            return Of(zones.activeZones[0]);
        }

        private static string? Of(GTZone zone) => zone switch
        {
            GTZone.none => null,
            GTZone.canyon => "Canyons",
            GTZone.mountain => "Mountains",
            GTZone.skyJungle => "Clouds",
            GTZone.cave => "Caves",
            GTZone.cityWithSkyJungle or GTZone.cityNoBuildings => "City",
            GTZone.forestWithCity => "Forest",
            GTZone.customMaps => "Virtual Stump",
            GTZone.monkeBlocks or GTZone.monkeBlocksShared => "Monke Blocks",
            GTZone.hoverboard => "Hoverpark",
            GTZone.ghostReactor or GTZone.ghostReactorTunnel or GTZone.ghostReactorDrill => "Ghost Reactor",
            _ => DisplayNames.Humanize(zone.ToString())
        };
    }
}
