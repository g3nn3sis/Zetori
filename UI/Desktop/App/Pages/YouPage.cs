// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class YouPage : AppPage
    {
        private const float Foot = 34;
        private readonly MovementView movement;

        internal YouPage(AppContext context) : base(context) => movement = new MovementView(context);

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            if (view == AppView.Movement)
            {
                movement.Draw(canvas);
                return;
            }
            canvas.Space(4);
            Context.Owner.Wardrobe.Room = canvas.ViewHeight - Foot;
            canvas.Form(Context.Form(PanelId.Wardrobe), rows: false);
        }
    }
}
