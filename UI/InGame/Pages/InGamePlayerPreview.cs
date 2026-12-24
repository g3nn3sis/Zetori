// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;

namespace Zetori.UI.InGame.Pages
{
    internal sealed class InGamePlayerPreview : IDisposable
    {
        private const float Height = 0.18f;

        private readonly InGameSurface surface;
        private readonly InGameMirror mirror = new InGameMirror();
        private readonly Action drawRow;
        private Texture? view;
        private Vector2 orbit;
        private string details = string.Empty;

        internal InGamePlayerPreview(InGameSurface surface)
        {
            this.surface = surface;
            drawRow = DrawRow;
        }

        internal void ResetOrbit() => orbit = default;

        internal void Draw(VRRig rig, string description)
        {
            if (!DrawBeside(description)) Draw(mirror.Follow(rig, orbit), description);
        }

        internal void Draw(Transform body, string description)
        {
            if (!DrawBeside(description)) Draw(mirror.Follow(body, body.localScale.x, orbit), description);
        }

        private bool DrawBeside(string description)
        {
            if (!CasterConfig.InGamePreviewPanel.Value) return false;
            mirror.Conceal();
            surface.Block(description, Height);
            return true;
        }

        private void Draw(Texture texture, string description)
        {
            view = texture;
            details = description;
            surface.HorizontalArea(drawRow);
        }

        private void DrawRow()
        {
            orbit = surface.Preview(view!, Height, orbit);
            surface.Block(details, Height);
        }

        internal void Conceal() => mirror.Conceal();

        public void Dispose() => mirror.Dispose();
    }
}
