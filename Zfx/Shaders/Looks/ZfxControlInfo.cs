// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Zfx.Shaders.Looks
{
    internal readonly struct ZfxControlInfo
    {
        internal readonly ZfxControl Control;
        internal readonly ZfxGroup Group;
        internal readonly string Name;
        internal readonly float Default;
        internal readonly float Minimum;
        internal readonly float Maximum;
        internal readonly string Format;
        internal readonly string Unit;
        internal readonly string Description;

        internal ZfxControlInfo(ZfxControl control, ZfxGroup group, string name, float value, float minimum, float maximum, string format, string unit, string description)
        {
            Control = control;
            Group = group;
            Name = name;
            Default = value;
            Minimum = minimum;
            Maximum = maximum;
            Format = format;
            Unit = unit;
            Description = description;
        }

        internal float Clamp(float value) => Math.Min(Maximum, Math.Max(Minimum, value));
    }
}
