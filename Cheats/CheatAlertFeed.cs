// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using UnityEngine;
using Zetori.Base.Config;
using Zetori.Hud;
using Zetori.Hud.Styles;
using Zetori.Replay;

namespace Zetori.Cheats
{
    internal sealed class CheatAlertFeed : HudOverlay
    {
        private const float RowSpacing = 6f;

        private static readonly Vector2 Centre = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 TopCentre = new Vector2(0.5f, 1f);

        private readonly List<Pill> rows = new List<Pill>();

        private RectTransform? feed;
        private HudStyle rowStyle;
        private HudFlow rowFlow;

        protected override bool Active =>
            CheatAlerts.Enabled && CasterConfig.CheatAlertsOnScreen.Value && CheatAlerts.Active.Count > 0 && !ReplaySession.IsReplaying;

        protected override bool Broadcast => false;

        protected override bool ShownWhileEditing => CheatAlerts.Enabled && CasterConfig.CheatAlertsOnScreen.Value;

        protected override int SortingOrder => 5001;

        protected override ConfigEntry<HudStyle> Style => CasterConfig.CheatAlertsStyle;

        protected override ConfigEntry<int> Font => CasterConfig.CheatAlertsFont;

        protected override bool Build(RectTransform canvas, HudStyle style, HudFlow flow)
        {
            rows.Clear();
            rowStyle = style;
            rowFlow = flow;
            feed = HudBuild.Child(canvas, "Alerts");
            feed.anchorMin = Centre;
            feed.anchorMax = Centre;
            feed.pivot = TopCentre;
            feed.sizeDelta = Vector2.zero;
            Placement = new HudPlacement("Cheat Alerts", feed, CasterConfig.CheatAlertsScale, CasterConfig.CheatAlertsOffsetX, CasterConfig.CheatAlertsOffsetY, EmptySize);
            return true;
        }

        protected override void Arrange() => Place(feed!, Vector2.zero, CasterConfig.CheatAlertsScale, CasterConfig.CheatAlertsOffsetX, CasterConfig.CheatAlertsOffsetY);

        protected override void Refresh()
        {
            ApplyFontIfChanged();
            IReadOnlyList<CheatAlert> alerts = CheatAlerts.Active;
            float now = Time.unscaledTime;
            for (int i = 0; i < alerts.Count; i++)
            {
                Pill row = RowAt(i);
                SetAnchoredPosition(row.Root, new Vector2(0f, -i * (row.Height + RowSpacing)));
                row.Show(alerts[i].Text);
                float opacity = alerts[i].Opacity(now);
                if (row.Group.alpha != opacity) row.Group.alpha = opacity;
            }
            for (int i = alerts.Count; i < rows.Count; i++) rows[i].SetActive(false);
        }

        private Pill RowAt(int index)
        {
            while (rows.Count <= index) rows.Add(CreateRow());
            Pill row = rows[index];
            row.SetActive(true);
            return row;
        }

        private Pill CreateRow()
        {
            Pill pill = Pill.Create(rowStyle, PillKind.CheatAlert, feed!, rowFlow);
            pill.Root.name = $"Alert{rows.Count}";
            pill.Root.anchorMin = TopCentre;
            pill.Root.anchorMax = TopCentre;
            pill.Root.pivot = TopCentre;
            InvalidateFont();
            return pill;
        }
    }
}
