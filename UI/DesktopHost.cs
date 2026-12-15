// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Base.Config;
using Zetori.UI.Gradients;
using Zetori.UI.Icons;
using Zetori.UI.Sounds;
using UnityEngine;

namespace Zetori.UI
{
    internal static class DesktopHost
    {
        internal static readonly PanelHost Instance = new PanelHost(PanelGradient.Ramp)
        {
            ScaleProvider = () => UiScale.Factor,
            CompactProvider = () => CasterConfig.CompactPanels.Value,
            OpacityProvider = () => CasterConfig.PanelOpacity.Value,
            Tooltip = HoverHelp.Report,
            Click = alternate => InteractionSounds.Play(alternate ? InteractionCue.Alternate : InteractionCue.Tap),
            Error = (title, error) => Log.ExceptionOnce($"panel-{title}", error, $"Drawing the {title} panel failed")
        };

        internal static Panel Create(float width, string title, IconGlyph glyph, Color32 accent) =>
            new Panel(width, title, Instance, accent, (size, tint) => IconLibrary.CreateTexture(glyph, size, tint));
    }
}
