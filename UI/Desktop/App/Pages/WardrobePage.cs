// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class WardrobePage : AppPage
    {
        private const float Foot = 34;

        internal WardrobePage(AppContext context) : base(context)
        {
        }

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            canvas.Space(4);
            if (view != AppView.Wardrobe)
            {
                base.Draw(canvas, view);
                return;
            }
            Context.Owner.Wardrobe.Room = canvas.ViewHeight - Foot;
            canvas.Form(Context.Form(PanelId.Wardrobe), rows: false);
        }
    }
}
