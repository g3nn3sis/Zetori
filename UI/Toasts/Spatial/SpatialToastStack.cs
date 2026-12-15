// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using Zetori.Base.Config;
using Zetori.UI.Gradients;

namespace Zetori.UI.Toasts.Spatial
{
    internal sealed class SpatialToastStack : IDisposable
    {
        private readonly FluxUI.VR.Toasts.SpatialToastStack stack;

        internal SpatialToastStack(bool drawnOnTop, float maximumWidth) =>
            stack = new FluxUI.VR.Toasts.SpatialToastStack(drawnOnTop, maximumWidth);

        internal void Show(Transform parent, TMP_FontAsset font, IReadOnlyList<ToastEntry> entries, float direction) =>
            stack.Show(parent, font, entries, direction, ColorSpace.Current.Color, CasterConfig.PanelOpacity.Value, PanelGradient.Ramp);

        internal void SetHidden(bool hidden) => stack.SetHidden(hidden);

        internal void Clear() => stack.Clear();

        public void Dispose() => stack.Dispose();
    }
}
