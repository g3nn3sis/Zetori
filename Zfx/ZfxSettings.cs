// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Zfx.Looks;

namespace Zetori.Zfx
{
    internal sealed class ZfxSettings
    {
        private const string Section = "ZFX";

        private readonly ConfigEntry<float>[] controls = new ConfigEntry<float>[ZfxControls.Count];

        internal ZfxSettings(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", true, "Ray-traced light, reflections, glow and colour on top of the game.");
            OnScreen = config.Bind(Section, "Game Window", true, "Use ZFX on the game window and in photos.");
            InHeadset = config.Bind(Section, "Headset", true, "Use ZFX in your headset view.");
            Preset = config.Bind(Section, "Preset", ZfxPresets.DefaultName, "The look last picked. Changing any slider keeps it as the starting point.");
            Strength = config.Bind(Section, "Strength", 1f, new ConfigDescription("How much of the look is used, from the plain game to the full look.", new AcceptableValueRange<float>(0f, 1f)));
            ScreenQuality = config.Bind(Section, "Window Quality", ZfxQuality.Quality, "How many rays and steps ZFX uses on the game window. Lower is faster.");
            HeadsetQuality = config.Bind(Section, "Headset Quality", ZfxQuality.Balanced, "How many rays and steps ZFX uses in the headset. Lower is faster.");
            KeepFrameRate = config.Bind(Section, "Keep Frame Rate", true, "Lower ZFX quality by itself when the game falls behind, and raise it again when there is room.");
            SmoothEdges = config.Bind(Section, "Smooth Edges", true, "Anti-aliasing that softens jagged edges.");
            RainReacts = config.Bind(Section, "Rain Wets The World", true, "Add puddles, wet surfaces and mist while it rains in the game.");
            for (int i = 0; i < controls.Length; i++)
            {
                ZfxControlInfo info = ZfxControls.Of((ZfxControl)i);
                controls[i] = config.Bind(Section, info.Name, info.Default, new ConfigDescription(info.Description, new AcceptableValueRange<float>(info.Minimum, info.Maximum)));
            }
        }

        internal ConfigEntry<bool> Enabled { get; }

        internal ConfigEntry<bool> OnScreen { get; }

        internal ConfigEntry<bool> InHeadset { get; }

        internal ConfigEntry<string> Preset { get; }

        internal ConfigEntry<float> Strength { get; }

        internal ConfigEntry<ZfxQuality> ScreenQuality { get; }

        internal ConfigEntry<ZfxQuality> HeadsetQuality { get; }

        internal ConfigEntry<bool> KeepFrameRate { get; }

        internal ConfigEntry<bool> SmoothEdges { get; }

        internal ConfigEntry<bool> RainReacts { get; }

        internal IReadOnlyList<ConfigEntry<float>> Controls => controls;

        internal ConfigEntryBase[] All
        {
            get
            {
                var entries = new List<ConfigEntryBase> { Enabled, OnScreen, InHeadset, Preset, Strength, ScreenQuality, HeadsetQuality, KeepFrameRate, SmoothEdges, RainReacts };
                entries.AddRange(controls);
                return entries.ToArray();
            }
        }

        internal ConfigEntry<float> Of(ZfxControl control) => controls[(int)control];

        internal void Read(ZfxLook look)
        {
            for (int i = 0; i < controls.Length; i++) look[(ZfxControl)i] = controls[i].Value;
        }

        internal void Use(ZfxPreset preset)
        {
            Preset.Value = preset.Name;
            for (int i = 0; i < controls.Length; i++) controls[i].Value = preset.Look[(ZfxControl)i];
        }
    }
}
