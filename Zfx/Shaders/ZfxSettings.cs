// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Sky;
using Zetori.Zfx.Shaders.Looks;

namespace Zetori.Zfx.Shaders
{
    internal sealed class ZfxSettings
    {
        private const string Section = "ZFX";
        private const float Tolerance = 0.0005f;

        private readonly ConfigEntry<float>[] controls = new ConfigEntry<float>[ZfxControls.Count];

        internal ZfxSettings(ConfigFile config)
        {
            Enabled = config.Bind(Section, "Enabled", true, "Ray-traced light, reflections, glow and colour on top of the game.");
            OnScreen = config.Bind(Section, "Game Window", true, "Use ZFX on the game window.");
            InHeadset = config.Bind(Section, "Headset", true, "Use ZFX in your headset view.");
            Preset = config.Bind(Section, "Preset", ZfxPresets.DefaultName, "The look last picked. Changing any slider keeps it as the starting point.");
            Strength = config.Bind(Section, "Strength", 1f, new ConfigDescription("How much of the look is used, from the plain game to the full look.", new AcceptableValueRange<float>(0f, 1f)));
            ScreenQuality = config.Bind(Section, "Window Quality", ZfxQuality.Quality, "How many rays and steps ZFX uses on the game window. Lower is faster.");
            HeadsetQuality = config.Bind(Section, "Headset Quality", ZfxQuality.Performance, "How many rays and steps ZFX uses in the headset. Lower is faster.");
            KeepFrameRate = config.Bind(Section, "Keep Frame Rate", true, "Lower ZFX quality by itself when the game falls behind, and raise it again when there is room. With a headset on, the game window stays at Performance so your view comes first.");
            SmoothEdges = config.Bind(Section, "Smooth Edges", true, "Anti-aliasing that softens jagged edges.");
            RealSurfaces = config.Bind(Section, "Real Surfaces", true, "Reads the true colour, shape and shine of everything in view, for sharper light and Own Light. Draws the map once more, so turn it off on a slow PC. In the headset only Own Light uses it.");
            SteadyPicture = config.Bind(Section, "Steady Picture", false, "Blends each frame with the last few so edges and leaves stop shimmering. Never used in the headset.");
            RainReacts = config.Bind(Section, "Rain Wets The World", true, "Add puddles, wet surfaces and mist while it rains in the game.");
            ZfxLook shipped = ZfxPresets.Find(ZfxPresets.DefaultName)!.Look;
            for (int i = 0; i < controls.Length; i++)
            {
                ZfxControlInfo info = ZfxControls.Of((ZfxControl)i);
                controls[i] = config.Bind(Section, info.Name, shipped[info.Control], new ConfigDescription(info.Description, new AcceptableValueRange<float>(info.Minimum, info.Maximum)));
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

        internal ConfigEntry<bool> SteadyPicture { get; }

        internal ConfigEntry<bool> RealSurfaces { get; }

        internal ConfigEntry<bool> RainReacts { get; }

        internal IReadOnlyList<ConfigEntry<float>> Controls => controls;

        internal ConfigEntryBase[] All
        {
            get
            {
                var entries = new List<ConfigEntryBase> { Enabled, OnScreen, InHeadset, Preset, Strength, ScreenQuality, HeadsetQuality, KeepFrameRate, SmoothEdges, SteadyPicture, RealSurfaces, RainReacts };
                entries.AddRange(controls);
                return entries.ToArray();
            }
        }

        internal ConfigEntry<float> Of(ZfxControl control) => controls[(int)control];

        internal void Read(ZfxLook look)
        {
            for (int i = 0; i < controls.Length; i++) look[(ZfxControl)i] = controls[i].Value;
        }

        internal ZfxPreset? Upgrade(HashSet<(string Section, string Key)> stored, SkyScene sky)
        {
            bool natural = Preset.Value == ZfxPresets.Natural;
            bool first = !stored.Contains(KeyOf(ZfxControl.WorldShadows)) && Holds(FormerNatural.ValueOf, stored);
            if (natural && (first || Holds(control => ClassicLook.Look[control], stored)))
            {
                Use(ZfxPresets.Find(ZfxPresets.Natural)!);
                return null;
            }
            ZfxPreset? former = stored.Contains(KeyOf(ZfxControl.LampColor)) ? null : FormerPresets.Named(Preset.Value).FirstOrDefault(preset => (preset.Sky is not { } scene || scene.Equals(sky)) && Holds(control => preset.Look[control], stored));
            if (former != null && ZfxPresets.Find(former.Name) is { } renewed) Use(renewed);
            else FillMissing(stored);
            return former;
        }

        private bool Holds(Func<ZfxControl, float> expected, HashSet<(string Section, string Key)> stored)
        {
            for (int i = 0; i < controls.Length; i++)
            {
                var control = (ZfxControl)i;
                if (stored.Contains(KeyOf(control)) && Math.Abs(controls[i].Value - expected(control)) > Tolerance) return false;
            }
            return true;
        }

        internal void FillMissing(HashSet<(string Section, string Key)> stored)
        {
            ZfxPreset? preset = ZfxPresets.Find(Preset.Value);
            if (preset == null)
            {
                preset = ZfxPresets.Find(ZfxPresets.Natural)!;
                Preset.Value = preset.Name;
            }
            for (int i = 0; i < controls.Length; i++)
                if (!stored.Contains(KeyOf((ZfxControl)i))) controls[i].Value = preset.Look[(ZfxControl)i];
            if (!stored.Contains(KeyOf(ZfxControl.LampColor)) && Of(ZfxControl.OwnLight).Value <= 0f) Of(ZfxControl.LampColor).Value = ClassicLook.Look[ZfxControl.LampColor];
        }

        private static (string Section, string Key) KeyOf(ZfxControl control) => (Section, ZfxControls.Of(control).Name);

        internal void Pick(ZfxPreset preset)
        {
            Use(preset);
            if (preset.Look.Uses(ZfxControl.OwnLight)) RealSurfaces.Value = true;
        }

        internal void Use(ZfxPreset preset)
        {
            Preset.Value = preset.Name;
            for (int i = 0; i < controls.Length; i++) controls[i].Value = preset.Look[(ZfxControl)i];
        }
    }
}
