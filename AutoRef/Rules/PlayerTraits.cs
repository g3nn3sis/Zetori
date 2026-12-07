// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System;
using System.Collections.Generic;

namespace Zetori.AutoRef.Rules
{
    internal sealed class PlayerTraits
    {
        public const string UnknownPlatform = "Unknown";

        public static readonly PlayerTraits None = new PlayerTraits(UnknownPlatform, Array.Empty<string>(), false, 0);

        public PlayerTraits(string platform, IReadOnlyList<string> cosmetics, bool zetoriUser, int cheatSignals)
        {
            Platform = platform;
            Cosmetics = cosmetics;
            ZetoriUser = zetoriUser;
            CheatSignals = cheatSignals;
        }

        public string Platform { get; }

        public IReadOnlyList<string> Cosmetics { get; }

        public bool ZetoriUser { get; }

        public int CheatSignals { get; }
    }
}
