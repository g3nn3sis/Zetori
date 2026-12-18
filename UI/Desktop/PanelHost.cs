// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Rinoka.Styling;
using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.UI.Gradients;
using Zetori.UI.Sounds;

namespace Zetori.UI.Desktop
{
    internal sealed class PanelHost : IDisposable
    {
        private readonly Theme standard = new Theme();
        private readonly List<DesktopMenu> menus = new List<DesktopMenu>();
        private Theme? custom;

        internal PanelHost() => standard.ShapeText = Rendering.Display;

        internal PanelRenderContext<IPanelSurface> Rendering { get; } = new PanelRenderContext<IPanelSurface>();

        internal PanelKeyboard Keyboard { get; } = new PanelKeyboard();

        internal bool Navigating => Keyboard.Active(Time.frameCount);

        internal Theme Theme => custom ?? standard;

        internal bool Typing
        {
            get
            {
                foreach (DesktopMenu menu in menus)
                    if (menu.Typing) return true;
                return false;
            }
        }

        internal bool PointerOverUI
        {
            get
            {
                foreach (DesktopMenu menu in menus)
                    if (menu.PointerOverUI) return true;
                return false;
            }
        }

        internal float Scale => UiScale.Factor;

        internal DesktopMenu? Selected { get; set; }

        internal void Register(DesktopMenu menu)
        {
            menus.Add(menu);
            Selected ??= menu;
        }

        internal void Deselect(DesktopMenu menu)
        {
            if (Selected != menu) return;
            Selected = null;
            foreach (DesktopMenu other in menus)
                if (other != menu && other.Menu.IsVisible)
                {
                    Selected = other;
                    break;
                }
        }

        internal void Remove(DesktopMenu menu)
        {
            menus.Remove(menu);
            Deselect(menu);
        }

        internal static void Click(bool alternate) => InteractionSounds.Play(alternate ? InteractionCue.Alternate : InteractionCue.Tap);

        internal static void Error(string title, Exception error) => Log.ExceptionOnce($"panel-{title}", error, $"Drawing the {title} panel failed");

        internal void SetTheme(Theme? theme)
        {
            if (custom != theme)
            {
                if (custom != null) custom.ShapeText = null;
                custom = theme;
                if (custom != null) custom.ShapeText = Rendering.Display;
            }
            if (custom != null) return;
            standard.Compact = CasterConfig.CompactPanels.Value;
            standard.Opacity = CasterConfig.PanelOpacity.Value;
            standard.Gradient = PanelGradient.Active;
            standard.Animated = PanelGradient.Animated;
            if (standard.Gradient)
            {
                IReadOnlyList<Color> stops = PanelGradient.Stops;
                standard.Accent = stops[0];
                standard.Secondary = stops[stops.Count - 1];
            }
            else standard.Accent = ColorSpace.Current.Color;
        }

        public void Dispose()
        {
            while (menus.Count > 0) menus[menus.Count - 1].Dispose();
            standard.Dispose();
            PanelGradient.Ramp.Dispose();
        }
    }
}
