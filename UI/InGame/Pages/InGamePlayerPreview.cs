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
        private Vector2 orbit;

        internal InGamePlayerPreview(InGameSurface surface) => this.surface = surface;

        internal void ResetOrbit() => orbit = default;

        internal void DrawUnlessBeside(VRRig rig)
        {
            if (CasterConfig.InGamePreviewPanel.Value) mirror.Conceal();
            else orbit = surface.Preview(mirror.Follow(rig, orbit), Height, orbit);
        }

        internal void DrawUnlessBeside(Transform body)
        {
            if (CasterConfig.InGamePreviewPanel.Value) mirror.Conceal();
            else orbit = surface.Preview(mirror.Follow(body, body.localScale.x, orbit), Height, orbit);
        }

        internal void Conceal() => mirror.Conceal();

        public void Dispose() => mirror.Dispose();
    }
}
