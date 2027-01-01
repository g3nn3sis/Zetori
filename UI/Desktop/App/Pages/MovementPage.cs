// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class MovementPage : AppPage
    {
        private readonly AppForm flight, idle;
        private readonly Action<int, Rect> drawPlace;
        private readonly Action left, right;
        private AppCanvas canvas = null!;

        internal MovementPage(AppContext context) : base(context)
        {
            flight = context.Make("Fly Your Player", ViewSections.DrawFlight, AppView.Movement, SectionId.Wasd);
            idle = context.Make("While You Spectate", SetupSections.DrawAfkKick, AppView.Movement, SectionId.PlayerSettings);
            drawPlace = (place, area) => canvas.PlaceTile(area, place);
            left = () =>
            {
                canvas.Heading("Fly Your Player");
                canvas.Form(flight);
            };
            right = () =>
            {
                DrawPlaces();
                canvas.Heading("While You Spectate");
                canvas.Form(idle);
            };
        }

        internal override void Draw(AppCanvas shared, AppView view)
        {
            canvas = shared;
            canvas.Columns(left, right);
        }

        private void DrawPlaces()
        {
            if (!AppPlaces.Offered) return;
            canvas.Heading("Teleport To");
            canvas.Note("Moves your own gorilla, not the camera.");
            canvas.Space(4);
            canvas.Grid(AppPlaces.Count, AppPlaces.Count, AppCanvas.LinkHeight, 8, drawPlace);
        }
    }
}
