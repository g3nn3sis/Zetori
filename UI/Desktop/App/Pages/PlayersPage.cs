// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class PlayersPage : AppPage
    {
        private readonly PlayersView players;
        private readonly AlertsView alerts;
        private readonly PlayerCard card;

        internal PlayersPage(AppContext context) : base(context)
        {
            players = new PlayersView(context);
            alerts = new AlertsView(context);
            card = new PlayerCard(context);
        }

        internal override bool HasSide(AppView view) => view == AppView.Players && Context.Roster.Chosen != null;

        internal override float SideWidth(AppView view) => PlayerCard.Width;

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            if (view == AppView.CheatAlerts) alerts.Draw(canvas);
            else players.Draw(canvas);
        }

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            if (Context.Roster.Chosen is { } player) card.Draw(canvas, player);
        }

        internal override void Tick() => card.Tick();

        internal override void Rest() => card.Rest();

        public override void Dispose() => card.Dispose();
    }
}
