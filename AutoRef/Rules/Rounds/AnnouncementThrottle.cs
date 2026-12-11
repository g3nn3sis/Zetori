// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.Generic;

namespace Zetori.AutoRef.Rules.Rounds
{
    internal sealed class AnnouncementThrottle
    {
        private readonly Dictionary<string, float> lastAnnounced = new Dictionary<string, float>();

        public bool Ready(string key, float now, float interval)
        {
            if (lastAnnounced.TryGetValue(key, out var last) && now - last < interval)
                return false;

            lastAnnounced[key] = now;
            return true;
        }

        public void Clear()
        {
            lastAnnounced.Clear();
        }
    }
}
