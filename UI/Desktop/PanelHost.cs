// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.UI.Desktop.App;
using Zetori.UI.Desktop.Styling;
using Zetori.UI.Gradients;
using Zetori.UI.Sounds;

namespace Zetori.UI.Desktop
{
    internal sealed class PanelHost : IDisposable
    {
        private readonly Theme standard = new Theme();
        private readonly List<DesktopMenu> menus = new List<DesktopMenu>();

        internal PanelRenderContext<IPanelSurface> Rendering { get; } = new PanelRenderContext<IPanelSurface>();

        internal PanelKeyboard Keyboard { get; } = new PanelKeyboard();

        internal bool Navigating => Keyboard.Active(Time.frameCount);

        internal Theme Theme => standard;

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
                if (other != menu && other.Workspace.Visible)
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

        internal void SyncTheme()
        {
            if (CasterConfig.App.Active)
            {
                AppLooks.ApplyTo(standard, CasterConfig.App);
                return;
            }
            standard.DropGloss();
            Theme style = DesktopStyles.Reference;
            bool gradient = PanelGradient.Active;
            bool styled = !gradient && ColorSpace.IsStyle;
            standard.Compact = CasterConfig.CompactPanels.Value;
            standard.Opacity = CasterConfig.PanelOpacity.Value;
            standard.Background = style.Background;
            standard.Button = style.Button;
            standard.Field = style.Field;
            standard.Text = style.Text;
            standard.Gradient = gradient || styled && style.Gradient;
            standard.Animated = gradient ? PanelGradient.Animated : styled && style.Animated;
            if (gradient)
            {
                IReadOnlyList<Color> stops = PanelGradient.Stops;
                standard.Accent = stops[0];
                standard.Secondary = stops[stops.Count - 1];
            }
            else
            {
                standard.Accent = ColorSpace.Current.Color;
                standard.Secondary = style.Secondary;
            }
            CasterConfig.Style.ApplyTo(standard);
        }

        public void Dispose()
        {
            while (menus.Count > 0) menus[menus.Count - 1].Dispose();
            standard.Dispose();
            PanelGradient.Ramp.Dispose();
        }
    }
}
