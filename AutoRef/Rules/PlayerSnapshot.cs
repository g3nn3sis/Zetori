// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Rules
{
    internal sealed class PlayerSnapshot
    {
        public PlayerSnapshot(string key, bool inTaggerZone, bool inRunnerZone, bool tagged, string name = "")
        {
            Key = key;
            InTaggerZone = inTaggerZone;
            InRunnerZone = inRunnerZone;
            Tagged = tagged;
            Name = name;
        }

        public string Key { get; }

        public string Name { get; }

        public bool InTaggerZone { get; }

        public bool InRunnerZone { get; }

        public bool Tagged { get; }
    }
}
