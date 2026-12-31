// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppSettings
    {
        internal const float SmallestScale = 0.75f, LargestScale = 1.75f;
        internal const float NarrowestSidebar = 170f, WidestSidebar = 300f;
        internal const float LeastOpacity = 0.15f, MostBlur = 40f, MostDim = 0.8f;
        internal const int SmallestText = 10, LargestText = 16, RoundestCorners = 20;
        private const float FullSize = 0.9f;
        private const float FirstGloss = 0.6f, FirstOpacity = 0.94f;
        private const string Section = "App";
        private const string PlaceSection = "Layout";

        internal AppSettings(ConfigFile config)
        {
            Interface = config.Bind(Section, "Desktop UI", DesktopInterface.App, "App is one window with every section in a sidebar on the left. Panels are separate windows in columns.");
            Palette = config.Bind(Section, "Palette", AppPalette.Graphite, "The surface colours of the app window.");
            Accent = config.Bind(Section, "Accent", AppAccent.Silver, "The colour of the logo, the chosen page, switches and sliders. Custom brings up a colour wheel.");
            AccentRed = Slider(config, "Accent Red", 1f, 0f, 1f, "Red part of the Custom accent.");
            AccentGreen = Slider(config, "Accent Green", 0.25f, 0f, 1f, "Green part of the Custom accent.");
            AccentBlue = Slider(config, "Accent Blue", 0.25f, 0f, 1f, "Blue part of the Custom accent.");
            Gloss = Slider(config, "Gloss", 1f, 0f, 1f, "How strongly surfaces, buttons and edges catch the light. 0 is flat.");
            Glass = config.Bind(Section, "Glass", true, "Blur the game behind the window and let it show through.");
            GlassBlur = Slider(config, "Glass Blur", 26f, 0f, MostBlur, "How strongly the game behind the window is blurred. 0 leaves it sharp.");
            Opacity = Slider(config, "Opacity", 0.4f, LeastOpacity, 1f, "How solid the window is. Lower lets more of the game show through.");
            Dim = Slider(config, "Dim Game", 0f, 0f, MostDim, "Darken the game around the window while it is open.");
            Corners = Number(config, "Corners", 12, 0, RoundestCorners, "How round the window, cards and buttons are.");
            Scale = Slider(config, "Size", 1f, SmallestScale, LargestScale, "Size of everything in the window, on top of automatic resolution scaling.");
            TextSize = Number(config, "Text Size", 13, SmallestText, LargestText, "Size of the text. Rows grow with it.");
            Compact = config.Bind(Section, "Compact", false, "Shorter rows and tighter spacing, so more fits.");
            Animations = config.Bind(Section, "Animations", true, "Slide, fade and scroll smoothly. Off changes everything at once.");
            Sidebar = config.Bind(Section, "Sidebar", AppSidebarStyle.Full, "Show names in the sidebar, or only icons.");
            SidebarWidth = Slider(config, "Sidebar Width", 200f, NarrowestSidebar, WidestSidebar, "How wide the sidebar is when it shows names.");
            MapCamera = config.Bind(Section, "Map Camera", true, "Film the map you are in from its best angles at the top of Home. Off shows your own view there.");
            Frame = config.Bind(PlaceSection, "App Window", string.Empty, "Saved position and size of the app window. Empty puts it in the middle of the screen.");
            Maximized = config.Bind(PlaceSection, "App Maximized", false, "Whether the app window fills the screen.");
            Folded = config.Bind(PlaceSection, "App Folded", false, "Whether the app is folded down to the bar with your players, camera and recording.");
            Deck = config.Bind(PlaceSection, "App Folded Place", string.Empty, "Saved position of the folded app. Empty puts it at the bottom of the screen.");
            Page = config.Bind(PlaceSection, "App Page", string.Empty, "The page the app window was last on.");
        }

        internal ConfigEntry<DesktopInterface> Interface { get; }

        internal ConfigEntry<AppPalette> Palette { get; }

        internal ConfigEntry<AppAccent> Accent { get; }

        internal ConfigEntry<float> AccentRed { get; }

        internal ConfigEntry<float> AccentGreen { get; }

        internal ConfigEntry<float> AccentBlue { get; }

        internal ConfigEntry<float> Gloss { get; }

        internal ConfigEntry<bool> Glass { get; }

        internal ConfigEntry<float> GlassBlur { get; }

        internal ConfigEntry<float> Opacity { get; }

        internal ConfigEntry<float> Dim { get; }

        internal ConfigEntry<int> Corners { get; }

        internal ConfigEntry<float> Scale { get; }

        internal float Multiplier => Scale.Value * FullSize;

        internal ConfigEntry<int> TextSize { get; }

        internal ConfigEntry<bool> Compact { get; }

        internal ConfigEntry<bool> Animations { get; }

        internal ConfigEntry<AppSidebarStyle> Sidebar { get; }

        internal ConfigEntry<float> SidebarWidth { get; }

        internal ConfigEntry<bool> MapCamera { get; }

        internal ConfigEntry<string> Frame { get; }

        internal ConfigEntry<bool> Maximized { get; }

        internal ConfigEntry<bool> Folded { get; }

        internal ConfigEntry<string> Deck { get; }

        internal ConfigEntry<string> Page { get; }

        internal bool Active => Interface.Value == DesktopInterface.App;

        internal ConfigEntryBase[] Look => new ConfigEntryBase[]
        {
            Palette, Accent, AccentRed, AccentGreen, AccentBlue, Gloss, Glass, GlassBlur, Opacity, Dim, Corners, Scale, TextSize, Compact,
            Animations, Sidebar, SidebarWidth, MapCamera
        };

        internal void LeaveFirstLook()
        {
            if (Accent.Value != AppAccent.Zetori || !Mathf.Approximately(Gloss.Value, FirstGloss) || !Mathf.Approximately(Opacity.Value, FirstOpacity)) return;
            foreach (ConfigEntryBase entry in new ConfigEntryBase[] { Accent, Gloss, Opacity }) entry.BoxedValue = entry.DefaultValue;
        }

        private static ConfigEntry<float> Slider(ConfigFile config, string key, float value, float min, float max, string description) =>
            config.Bind(Section, key, value, new ConfigDescription(description, new AcceptableValueRange<float>(min, max)));

        private static ConfigEntry<int> Number(ConfigFile config, string key, int value, int min, int max, string description) =>
            config.Bind(Section, key, value, new ConfigDescription(description, new AcceptableValueRange<int>(min, max)));
    }
}
