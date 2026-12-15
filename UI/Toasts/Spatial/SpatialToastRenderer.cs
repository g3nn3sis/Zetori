// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using TMPro;
using UnityEngine;
using Zetori.UI.Gradients;

namespace Zetori.UI.Toasts.Spatial
{
    internal sealed class SpatialToastRenderer : IDisposable
    {
        private readonly Dictionary<ToastEntry, SpatialToastView> views = new Dictionary<ToastEntry, SpatialToastView>();
        private readonly List<ToastEntry> departed = new List<ToastEntry>();
        private readonly bool drawnOnTop;
        private readonly float maximumWidth;
        private SpatialToastAssets? assets;
        private Transform? anchor;

        public SpatialToastRenderer(bool drawnOnTop, float maximumWidth)
        {
            this.drawnOnTop = drawnOnTop;
            this.maximumWidth = maximumWidth;
        }

        public void Show(Transform parent, TMP_FontAsset font, IReadOnlyList<ToastEntry> entries, float direction, Color accent, float opacity, GradientRamp? gradient = null)
        {
            if (anchor != parent || (assets != null && assets.Font != font))
            {
                Clear();
                assets?.Dispose();
                assets = null;
                anchor = parent;
            }
            assets ??= new SpatialToastAssets(font, drawnOnTop);
            RemoveDeparted(entries);
            for (int i = 0; i < entries.Count; i++)
            {
                ToastEntry entry = entries[i];
                if (!views.TryGetValue(entry, out SpatialToastView view))
                {
                    view = new SpatialToastView(parent, assets, entry, maximumWidth);
                    views.Add(entry, view);
                }
                view.Show(entry, direction, accent, opacity, gradient);
            }
        }

        public void SetHidden(bool hidden)
        {
            foreach (SpatialToastView view in views.Values) view.SetHidden(hidden);
        }

        public void Clear()
        {
            if (views.Count == 0) return;
            foreach (SpatialToastView view in views.Values) view.Dispose();
            views.Clear();
        }

        private void RemoveDeparted(IReadOnlyList<ToastEntry> entries)
        {
            departed.Clear();
            foreach (ToastEntry entry in views.Keys)
                if (!Contains(entries, entry)) departed.Add(entry);
            foreach (ToastEntry entry in departed)
            {
                views[entry].Dispose();
                views.Remove(entry);
            }
        }

        private static bool Contains(IReadOnlyList<ToastEntry> entries, ToastEntry wanted)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i] == wanted) return true;
            return false;
        }

        public void Dispose()
        {
            Clear();
            assets?.Dispose();
            assets = null;
        }
    }
}
