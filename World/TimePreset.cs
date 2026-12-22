// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.World
{
    internal readonly struct TimePreset
    {
        internal TimePreset(string name, double clock, bool raining)
        {
            Name = name;
            Clock = clock;
            Raining = raining;
        }

        internal string Name { get; }
        internal double Clock { get; }
        internal bool Raining { get; }

        internal bool IsNamed(string name) => string.Equals(Name, name, StringComparison.OrdinalIgnoreCase);
    }
}
