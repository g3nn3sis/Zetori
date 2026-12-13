// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Collections.Generic;

namespace Zetori.AutoRef.Rules.Rounds
{
    internal sealed class PlaceHold
    {
        private const float AbsenceAllowed = 2f;

        private readonly HashSet<string> placed = new HashSet<string>();
        private readonly Dictionary<string, float> leftAt = new Dictionary<string, float>();

        public bool Holds(string key, bool inZone, float now)
        {
            if (inZone)
            {
                placed.Add(key);
                leftAt.Remove(key);
                return true;
            }

            if (!placed.Contains(key))
                return false;

            if (!leftAt.TryGetValue(key, out var since))
            {
                since = now;
                leftAt[key] = since;
            }

            return now - since < AbsenceAllowed;
        }

        public float? LeftAt(string key) => leftAt.TryGetValue(key, out var since) ? since : (float?)null;

        public void Clear()
        {
            placed.Clear();
            leftAt.Clear();
        }
    }
}
