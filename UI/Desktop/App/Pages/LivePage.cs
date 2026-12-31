// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.GameCamera;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class LivePage : AppPage
    {
        private readonly StageView stage;
        private readonly PlayerCard card;

        internal LivePage(AppContext context, SpotList spots) : base(context)
        {
            stage = new StageView(context, spots);
            card = new PlayerCard(context);
        }

        internal override bool ShowsScreen(AppView view) => true;

        internal override bool HasSide(AppView view) => Context.Roster.Chosen != null;

        internal override float SideWidth(AppView view) => PlayerCard.Width;

        internal override void Actions(AppView view, List<AppAction> actions) =>
            actions.Add(new AppAction("Camera Settings", () => Context.Route.Open(CameraPage.SettingsOf(CameraManager.ActiveMode))));

        internal override void Draw(AppCanvas canvas, AppView view) => stage.Draw(canvas);

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            if (Context.Roster.Chosen is { } player) card.Draw(canvas, player);
        }

        internal override void Tick() => card.Tick();

        internal override void Rest() => card.Rest();

        public override void Dispose() => card.Dispose();
    }
}
