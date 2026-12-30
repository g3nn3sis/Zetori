// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders
{
    internal struct MapLightVote
    {
        private float painted;
        private float changing;
        private bool unknown;

        internal readonly bool? KeepsPaintedLight
        {
            get
            {
                if (painted + changing > 0f) return painted > changing;
                return unknown ? false : null;
            }
        }

        internal void Count(float distance, bool? keepsPaintedLight)
        {
            float weight = 1f / (1f + distance);
            if (keepsPaintedLight == null) unknown = true;
            else if (keepsPaintedLight.Value) painted += weight;
            else changing += weight;
        }
    }
}
