// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using Zetori.Hud;
using Zetori.UI.InGame;
using Zetori.UI.Toasts;
using Zetori.UI.Toasts.Spatial;

namespace Zetori.GameCamera.Vr
{
    internal sealed class VrCameraToasts : IDisposable
    {
        private const float UnitMetres = 0.0007f;
        private const float ScreenMargin = 0.006f;
        private const float UpwardStack = 1f;

        private readonly Transform anchor;
        private readonly SpatialToastStack stack;

        internal VrCameraToasts(Transform tablet, Vector2 screenCenter, Vector2 screenSize)
        {
            stack = new SpatialToastStack(false, (screenSize.x - ScreenMargin * 2f) / UnitMetres);
            anchor = new GameObject("notifications").transform;
            anchor.SetParent(tablet, false);
            float firstRow = screenCenter.y - screenSize.y * 0.5f + ScreenMargin + ToastFeed.Height * UnitMetres * 0.5f;
            anchor.localPosition = new Vector3(screenCenter.x, firstRow, InGameMetrics.TextDepth);
            anchor.localScale = Vector3.one * UnitMetres;
        }

        internal void Show()
        {
            IReadOnlyList<ToastEntry> entries = Toast.Feed.Entries;
            TMP_FontAsset? font = HudFonts.PlainFont;
            if (font == null || entries.Count == 0) stack.Clear();
            else stack.Show(anchor, font, entries, UpwardStack);
        }

        internal void Clear() => stack.Clear();

        internal void SetHidden(bool hidden) => stack.SetHidden(hidden);

        public void Dispose() => stack.Dispose();
    }
}
