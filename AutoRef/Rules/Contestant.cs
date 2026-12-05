// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.AutoRef.Rules
{
    internal sealed class Contestant
    {
        public Contestant(string key, string name, RefColor color)
        {
            Key = key;
            Name = name;
            Color = color;
        }

        public string Key { get; }

        public string Name { get; }

        public RefColor Color { get; }
    }
}
