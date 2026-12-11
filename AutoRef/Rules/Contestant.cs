// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef.Rules.Colors;

namespace Zetori.AutoRef.Rules
{
    internal sealed class Contestant
    {
        public Contestant(string key, string name, RefColor color, PlayerTraits? traits = null)
        {
            Key = key;
            Name = name;
            Color = color;
            Traits = traits ?? PlayerTraits.None;
        }

        public string Key { get; }

        public string Name { get; }

        public RefColor Color { get; }

        public PlayerTraits Traits { get; }
    }
}
