// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Shared.Dynamics;
using Zetori.UI.Desktop.Workspace;
using Zetori.UI.Desktop.Workspace.Drawing;

namespace Zetori.UI.Desktop.App
{
    internal sealed class AppCard
    {
        private const float OpenSeconds = 0.16f;
        private readonly Action<IPanelSurface> draw;
        private float content;

        internal AppCard(PanelId id, Panel panel, DesktopMenu menu, Action<IPanelSurface> body)
        {
            Id = id;
            Panel = panel;
            State = new PanelState(id + "-");
            draw = panel.Attach(menu, State, id.ToString(), body);
            Icon = panel.Icon != null ? PanelIcons.Register(panel.Icon) : null;
        }

        internal PanelId Id { get; }

        internal Panel Panel { get; }

        internal PanelState State { get; }

        internal int? Icon { get; }

        internal bool Open { get; set; } = true;

        internal float Openness { get; private set; } = 1;

        internal bool Measured => content > 0;

        internal bool Drawn { get; set; }

        internal int Controls { get; set; }

        internal Rect Area { get; set; }

        internal float Height(float header, float padding) => header + (Measured ? content + padding : 0) * Easing.SmoothStep(Openness);

        internal void Animate(float seconds, bool still) =>
            Openness = still ? Open ? 1 : 0 : Easing.MoveTowards(Openness, Open ? 1 : 0, seconds / OpenSeconds);

        internal void DrawBody(PanelWindow window, Rect area)
        {
            float height = window.Card(State, area, draw, Panel.Title);
            if (height > 0) content = height;
        }
    }
}
