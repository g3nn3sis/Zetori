// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class LivePage : AppPage
    {
        private const float PictureWidth = 340;
        private readonly StageView stage;
        private readonly CameraView camera;
        private readonly FramingView framing;
        private readonly PlayerCard card;

        internal LivePage(AppContext context) : base(context)
        {
            var spots = new SpotList();
            stage = new StageView(context, spots);
            camera = new CameraView(context, spots);
            framing = new FramingView(context);
            card = new PlayerCard(context);
        }

        internal override bool ShowsScreen(AppView view) => true;

        internal override bool HasSide(AppView view) => view == AppView.Camera || view == AppView.Stage && Context.Roster.Chosen != null;

        internal override float SideWidth(AppView view) => view == AppView.Stage ? PlayerCard.Width : PictureWidth;

        internal override void Seek(AppForm form) => camera.Seek(form);

        internal override void Actions(AppView view, List<AppAction> actions)
        {
            if (view == AppView.Camera) AddReset(actions, camera.Panel);
            else base.Actions(view, actions);
        }

        internal override void Draw(AppCanvas canvas, AppView view)
        {
            switch (view)
            {
                case AppView.Stage:
                    stage.Draw(canvas);
                    break;
                case AppView.Camera:
                    camera.DrawSettings(canvas);
                    break;
                default:
                    framing.Draw(canvas);
                    break;
            }
        }

        internal override void DrawSide(AppCanvas canvas, AppView view)
        {
            if (view == AppView.Camera) camera.DrawSpots(canvas);
            else if (Context.Roster.Chosen is { } player) card.Draw(canvas, player);
        }

        internal override void Tick() => card.Tick();

        internal override void Rest() => card.Rest();

        public override void Dispose() => card.Dispose();
    }
}
