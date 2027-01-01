// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.UI.Desktop.App;
using Zetori.UI.Sections.Controls;

namespace Zetori.UI.Sections
{
    internal sealed class AppSection
    {
        private readonly DesktopApp owner;

        internal AppSection(DesktopApp owner) => this.owner = owner;

        internal void DrawLook(IControlSurface surface)
        {
            AppSettings settings = CasterConfig.App;
            Slider(surface, "Gloss", settings.Gloss, 0f, 1f, "P0");
            Slider(surface, "Opacity", settings.Opacity, AppSettings.LeastOpacity, 1f, "P0");
            settings.Glass.Value = surface.FoldToggle("Glass", settings.Glass.Value, out bool glassOpen);
            surface.Hint(settings.Glass);
            if (glassOpen) surface.Indented(() => Slider(surface, "Blur", settings.GlassBlur, 0f, AppSettings.MostBlur, "F0"));
            Slider(surface, "Dim Game", settings.Dim, 0f, AppSettings.MostDim, "P0");
            if (surface.Fold("Size And Shape")) surface.Indented(() => DrawShape(surface, settings));
            if (surface.Fold("Sidebar")) surface.Indented(() => DrawSidebar(surface, settings));
            if (surface.Fold("Movement")) surface.Indented(() => DrawMovement(surface, settings));
        }

        private static void DrawMovement(IControlSurface surface, AppSettings settings)
        {
            Switch(surface, "Animations", settings.Animations);
            Switch(surface, "Map Camera", settings.MapCamera);
        }

        private static void DrawSidebar(IControlSurface surface, AppSettings settings)
        {
            EnumChoice.Draw(surface, "Show", settings.Sidebar);
            if (settings.Sidebar.Value == AppSidebarStyle.Full)
                Late(surface, "Sidebar Width", settings.SidebarWidth, AppSettings.NarrowestSidebar, AppSettings.WidestSidebar, "F0", " px", 5f);
        }

        private void DrawShape(IControlSurface surface, AppSettings settings)
        {
            Late(surface, "Size", settings.Scale, AppSettings.SmallestScale, AppSettings.LargestScale, "P0", string.Empty, 0.05f);
            settings.TextSize.Value = (int)Math.Round(Late(surface, "Text Size", settings.TextSize.Value, AppSettings.SmallestText, AppSettings.LargestText, "F0", string.Empty, 1f));
            surface.Hint(settings.TextSize);
            settings.Corners.Value = (int)Math.Round(Late(surface, "Corners", settings.Corners.Value, 0, AppSettings.RoundestCorners, "F0", string.Empty, 1f));
            surface.Hint(settings.Corners);
            CasterConfig.UiScale.Value = Late(surface, "Timeline And Notifications", CasterConfig.UiScale.Value, CasterConfig.MinimumUiScale, CasterConfig.MaximumUiScale, "P0", string.Empty, 0.05f);
            surface.Hint("Size of the replay timeline, notifications and tips.");
            Switch(surface, "Compact", settings.Compact);
            surface.Button("Reset Window", owner.ResetLayout);
            surface.Hint("Put the window back in the middle of the screen at its usual size.");
        }

        private static void Switch(IControlSurface surface, string label, ConfigEntry<bool> entry)
        {
            entry.Value = surface.Toggle(label, entry.Value);
            surface.Hint(entry);
        }

        private static void Slider(IControlSurface surface, string label, ConfigEntry<float> entry, float min, float max, string format)
        {
            entry.Value = surface.Slider(label, entry.Value, min, max, format);
            surface.Hint(entry);
        }

        private static void Late(IControlSurface surface, string label, ConfigEntry<float> entry, float min, float max, string format, string unit, float step)
        {
            entry.Value = Late(surface, label, entry.Value, min, max, format, unit, step);
            surface.Hint(entry);
        }

        private static float Late(IControlSurface surface, string label, float value, float min, float max, string format, string unit, float step) =>
            surface is DesktopSurface desktop ? desktop.LateSlider(label, value, min, max, format, unit, step) : surface.Slider(label, value, min, max, format, unit, step);
    }
}
