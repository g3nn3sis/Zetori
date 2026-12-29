// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Sky;

namespace Zetori.Zfx.Shaders.Looks
{
    internal sealed class ZfxPreset
    {
        private readonly ZfxLook look = new ZfxLook();

        internal ZfxPreset(string name, string description, params (ZfxControl Control, float Value)[] changes)
        {
            Name = name;
            Description = description;
            foreach ((ZfxControl control, float value) in changes) look[control] = value;
        }

        internal ZfxPreset(string name, string description, ZfxLook basis, params (ZfxControl Control, float Value)[] changes) : this(name, description)
        {
            look.CopyFrom(basis);
            foreach ((ZfxControl control, float value) in changes) look[control] = value;
        }

        internal string Name { get; }

        internal string Description { get; }

        internal ZfxLook Look => look;

        internal SkyScene? Sky { get; set; }
    }
}
