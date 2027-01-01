// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.UI.Sections;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class WardrobeView : ICompanionView
    {
        private const string Title = "Mirror";
        private const string SwipeTip = "Swipe the figure to turn it.";

        private readonly WardrobeSection wardrobe;

        internal WardrobeView(WardrobeSection wardrobe) => this.wardrobe = wardrobe;

        public float Height => 0.121f;

        public void Draw(InGameSurface surface)
        {
            surface.EnterRegion(InGameRegion.Header);
            surface.Title(Title, Color.white);
            surface.EnterRegion(InGameRegion.Body);
            wardrobe.DrawMirrorControls(surface, SwipeTip);
        }

        public void Present(InGameModel model, float deltaTime)
        {
        }

        public void Conceal()
        {
        }
    }
}
