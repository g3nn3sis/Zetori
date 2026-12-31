// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Hud.Styles.Broadcast;
using Zetori.Hud.Styles.Classic;
using Zetori.Hud.Styles.Glass;
using Zetori.Player.Rig;
using UnityEngine;

namespace Zetori.Hud.Styles
{
    internal abstract class Pill
    {
        private string? shown;

        protected Pill(RectTransform root)
        {
            Root = root;
            Group = root.gameObject.AddComponent<CanvasGroup>();
        }

        internal RectTransform Root { get; }

        internal CanvasGroup Group { get; }

        internal abstract float Height { get; }

        internal static Pill Create(HudStyle style, PillKind kind, Transform parent, HudFlow flow) => style switch
        {
            HudStyle.Classic => new ClassicPill(kind, parent, flow),
            HudStyle.Glass => new GlassPill(kind, parent),
            _ => new BroadcastPill(kind, parent, flow)
        };

        internal void Show(string value)
        {
            if (value == shown) return;
            shown = value;
            Write(value);
        }

        internal void SetActive(bool active)
        {
            if (Root.gameObject.activeSelf != active) Root.gameObject.SetActive(active);
        }

        internal virtual void Paint(RigSkin? skin)
        {
        }

        internal virtual void Tint(Color player)
        {
        }

        protected abstract void Write(string value);
    }
}
