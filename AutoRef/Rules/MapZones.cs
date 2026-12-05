// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Rules
{
    internal sealed class MapZones
    {
        public ZoneShape? Tagger { get; set; }

        public ZoneShape? Runner { get; set; }

        public bool Complete => Tagger.HasValue && Runner.HasValue;

        public bool InTaggerZone(float x, float y, float z)
        {
            return Tagger.HasValue && Tagger.Value.Contains(x, y, z);
        }

        public bool InRunnerZone(float x, float y, float z)
        {
            return Runner.HasValue && Runner.Value.Contains(x, y, z) && !InTaggerZone(x, y, z);
        }
    }
}
