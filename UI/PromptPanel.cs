// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.UI.Onboarding;
using Zetori.UI.Icons;

namespace Zetori.UI
{
    internal sealed class PromptPanel : PromptWindow
    {
        internal PromptPanel(string title, bool docksBottom = false)
            : base(DesktopHost.Instance, DesktopHost.Create(Width, title, IconGlyph.Zetori, ColorSpace.Current.Color),
                docksBottom, () => ColorSpace.Current.Color, PanelOrchestrator.Cover)
        {
        }
    }
}
