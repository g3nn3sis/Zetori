// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared;
using Zetori.UI.InGame.Companions.Scenes;

namespace Zetori.UI.InGame.Companions.Views
{
    internal sealed class SceneWindow : IDisposable
    {
        private const float DrawsPerSecond = 36f;

        private readonly Cadence cadence = new Cadence(DrawsPerSecond);
        private readonly float height;
        private InGameElement? place;
        private SceneCanvas? canvas;
        private float waited;

        internal SceneWindow(float height) => this.height = height;

        internal SceneCanvas Canvas(InGameModel model) => canvas ??= new SceneCanvas(model);

        internal void Reserve(InGameSurface surface) => place = surface.Reserve(height);

        internal bool Due(float deltaTime, out float elapsed)
        {
            waited += deltaTime;
            elapsed = waited;
            if (!cadence.Due(Time.unscaledTime)) return false;
            waited = 0f;
            return true;
        }

        internal void Settle()
        {
            if (place != null) canvas?.Place(place.Center, place.Size.x);
        }

        internal void ShowBackdrop(Texture picture, Rect uv)
        {
            if (place != null) canvas?.ShowBackdrop(picture, uv, place.Center, place.Size);
        }

        internal void Conceal()
        {
            place = null;
            waited = 0f;
            canvas?.Hide();
        }

        public void Dispose()
        {
            canvas?.Dispose();
            canvas = null;
        }
    }
}
