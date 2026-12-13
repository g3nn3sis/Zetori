// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.TagManager;
using UnityEngine;

namespace Zetori.UI.Panels
{
    internal sealed class TagManagerPanel
    {
        private const float RefreshInterval = 0.5f;

        private VRRig[] rows = Array.Empty<VRRig>();
        private Vector2 scroll;
        private float nextRefresh;

        internal void Draw(IPanelSurface panel)
        {
            panel.Label(TagManagerControl.Status);
            bool refereed = TagManagerControl.Referee != null;
            bool available = TagManagerControl.CanControl && !refereed;
            bool controlling = CasterConfig.TagManagerEnabled.Value;
            CasterConfig.TagManagerEnabled.Value = panel.Toggle("Take Control", controlling, interactable: available || (controlling && !refereed));
            panel.Hint(CasterConfig.TagManagerEnabled);
            if (controlling) DrawControls(panel, available);
        }

        private void DrawControls(IPanelSurface panel, bool master)
        {
            bool localFirst = CasterConfig.TagManagerLocalFirst.Value;
            bool onlyMe = CasterConfig.TagManagerRefereeOnly.Value;
            if (panel.Fold("Rules")) panel.Indented(() => DrawRules(panel, master, localFirst, onlyMe));
            panel.Label($"Tagged: {TagManagerControl.TaggedNames}");

            bool canTag = master && (localFirst || !onlyMe);
            panel.HorizontalArea(() =>
            {
                panel.Button("Tag Me", TagManagerControl.TagLocal, canTag && !TagManagerControl.IsTagged(TagManagerControl.LocalPlayer));
                panel.Hint("Tag yourself.");
                panel.Button("Tag Random", TagManagerControl.TagRandom, canTag && TagManagerControl.AnyoneUntagged);
                panel.Hint("Tag a random untagged player.");
                panel.Button("Clear Tags", TagManagerControl.ClearTags, canTag && TagManagerControl.AnyoneTagged);
                panel.Hint("Make everyone a runner again.");
            });
            DrawPlayers(panel, canTag);
        }

        private static void DrawRules(IPanelSurface panel, bool master, bool localFirst, bool onlyMe)
        {
            CasterConfig.TagManagerLocalFirst.Value = panel.Toggle("Me First Each Round", localFirst, interactable: master);
            panel.Hint(CasterConfig.TagManagerLocalFirst);
            CasterConfig.TagManagerLocalAndRandom.Value = panel.Toggle("Also Tag A Random", CasterConfig.TagManagerLocalAndRandom.Value, interactable: master && localFirst);
            panel.Hint(CasterConfig.TagManagerLocalAndRandom);
            bool manual = master && !localFirst;
            CasterConfig.TagManagerRefereeOnly.Value = panel.Toggle("Only Me Tagged", onlyMe, interactable: manual);
            panel.Hint(CasterConfig.TagManagerRefereeOnly);
            CasterConfig.TagManagerPlayerTags.Value = panel.Toggle("Player Tags", CasterConfig.TagManagerPlayerTags.Value, interactable: manual && !onlyMe);
            panel.Hint(CasterConfig.TagManagerPlayerTags);
        }

        private void DrawPlayers(IPanelSurface panel, bool interactable)
        {
            RefreshRows();
            if (rows.Length == 0)
            {
                panel.Label("No players.");
                return;
            }
            scroll = panel.ScrollArea(scroll, Panel.ListHeight, rows.Length, () =>
            {
                foreach (VRRig rig in rows)
                {
                    bool tagged = TagManagerControl.IsTagged(rig);
                    if (panel.Toggle(TagManagerControl.NameOf(rig.Creator), tagged, "Tagged", "Runner", interactable) != tagged) TagManagerControl.Toggle(rig);
                    panel.Hint("Tag this player or make them a runner.");
                }
            });
        }

        private void RefreshRows()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + RefreshInterval;
            rows = VRRigCache.ActiveRigs
                .Where(rig => rig != null && rig.Creator != null && rig.Creator.InRoom)
                .OrderBy(rig => rig.isOfflineVRRig ? 0 : 1)
                .ThenBy(rig => TagManagerControl.NameOf(rig.Creator), StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
    }
}
