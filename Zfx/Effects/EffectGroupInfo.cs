// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Effects
{
    internal sealed class EffectGroupInfo
    {
        internal EffectGroupInfo(EffectGroup group, string key, string title, string description, (float Red, float Green, float Blue) color)
        {
            Group = group;
            Key = key;
            Title = title;
            Description = description;
            Color = color;
        }

        internal EffectGroup Group { get; }

        internal string Key { get; }

        internal string Title { get; }

        internal string Description { get; }

        internal (float Red, float Green, float Blue) Color { get; }
    }
}
