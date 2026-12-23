// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;

namespace Zetori.Zfx.Effects
{
    internal sealed class EffectSettings
    {
        private const string Section = "ZFX Effects";

        private readonly EffectGroupSettings[] groups;

        internal EffectSettings(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", true, "Use your changes to the game's effects. Only your screen changes.");
            groups = EffectGroups.All.Select(info => new EffectGroupSettings(config, Section, info)).ToArray();
            All = new ConfigEntryBase[] { Enabled }.Concat(groups.SelectMany(group => group.All)).ToArray();
        }

        internal ConfigEntry<bool> Enabled { get; }

        internal IReadOnlyList<EffectGroupSettings> Groups => groups;

        internal ConfigEntryBase[] All { get; }

        internal EffectGroupSettings Of(EffectGroup group) => groups[(int)group];

        internal EffectTuning Read(EffectGroup group) => Enabled.Value ? Of(group).Read() : EffectTuning.Plain;
    }
}
