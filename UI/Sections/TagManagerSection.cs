// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Player;
using Zetori.TagManager;
using UnityEngine;

namespace Zetori.UI.Sections
{
    internal sealed class TagManagerSection
    {
        private const float RefreshInterval = 0.5f;

        private VRRig[] rows = Array.Empty<VRRig>();
        private Vector2 scroll;
        private float nextRefresh;

        internal void Draw(IControlSurface surface)
        {
            surface.Label(TagManagerControl.Status);
            bool refereed = TagManagerControl.Referee != null;
            bool available = TagManagerControl.CanControl && !refereed;
            bool controlling = CasterConfig.TagManagerEnabled.Value;
            CasterConfig.TagManagerEnabled.Value = surface.Toggle("Take Control", controlling, interactable: available || (controlling && !refereed));
            surface.Hint(CasterConfig.TagManagerEnabled);
            if (!controlling) return;
            if (CasterConfig.AdvancedMode.Value) DrawControls(surface, available);
            else DrawSimple(surface, available);
        }

        private void DrawControls(IControlSurface surface, bool master)
        {
            bool localFirst = CasterConfig.TagManagerLocalFirst.Value;
            bool onlyMe = CasterConfig.TagManagerRefereeOnly.Value;
            if (surface.Fold("Rules")) surface.Indented(() => DrawRules(surface, master, localFirst, onlyMe));
            surface.Label($"Tagged: {TagManagerControl.TaggedNames}");

            bool canTag = master && (localFirst || !onlyMe);
            DrawTagButtons(surface, canTag);
            DrawPlayers(surface, canTag);
        }

        private void DrawSimple(IControlSurface surface, bool master)
        {
            bool localFirst = CasterConfig.TagManagerLocalFirst.Value;
            bool onlyMe = CasterConfig.TagManagerRefereeOnly.Value;
            bool canTag = master && (localFirst || !onlyMe);
            if (master && !canTag) surface.Label("The Only Me Tagged rule is on. Turn it off under Rules to tag others.");
            DrawPlayers(surface, canTag);
            DrawTagButtons(surface, canTag);
            if (surface.Fold("Rules")) surface.Indented(() => DrawRules(surface, master, localFirst, onlyMe));
        }

        private static void DrawTagButtons(IControlSurface surface, bool canTag)
        {
            using (surface.Row())
            {
                surface.Button("Tag Me", TagManagerControl.TagLocal, canTag && !TagManagerControl.IsTagged(TagManagerControl.LocalPlayer));
                surface.Hint("Tag yourself.");
                surface.Button("Tag Random", TagManagerControl.TagRandom, canTag && TagManagerControl.AnyoneUntagged);
                surface.Hint("Tag a random untagged player.");
                surface.Button("Clear Tags", TagManagerControl.ClearTags, canTag && TagManagerControl.AnyoneTagged);
                surface.Hint("Make everyone a runner again.");
            }
        }

        private static void DrawRules(IControlSurface surface, bool master, bool localFirst, bool onlyMe)
        {
            CasterConfig.TagManagerLocalFirst.Value = surface.Toggle("Me First Each Round", localFirst, interactable: master);
            surface.Hint(CasterConfig.TagManagerLocalFirst);
            CasterConfig.TagManagerLocalAndRandom.Value = surface.Toggle("Also Tag A Random", CasterConfig.TagManagerLocalAndRandom.Value, interactable: master && localFirst);
            surface.Hint(CasterConfig.TagManagerLocalAndRandom);
            bool manual = master && !localFirst;
            CasterConfig.TagManagerRefereeOnly.Value = surface.Toggle("Only Me Tagged", onlyMe, interactable: manual);
            surface.Hint(CasterConfig.TagManagerRefereeOnly);
            CasterConfig.TagManagerPlayerTags.Value = surface.Toggle("Player Tags", CasterConfig.TagManagerPlayerTags.Value, interactable: manual && !onlyMe);
            surface.Hint(CasterConfig.TagManagerPlayerTags);
        }

        private void DrawPlayers(IControlSurface surface, bool interactable)
        {
            RefreshRows();
            if (rows.Length == 0)
            {
                surface.Label("No players.");
                return;
            }
            scroll = surface.ScrollArea(scroll, DesktopSurface.ListHeight, rows.Length, () =>
            {
                foreach (VRRig rig in rows)
                {
                    bool tagged = TagManagerControl.IsTagged(rig);
                    if (surface.Toggle(TagManagerControl.NameOf(rig.Creator), tagged, "Tagged", "Runner", interactable) != tagged) TagManagerControl.Toggle(rig);
                    surface.Hint("Tag this player or make them a runner.");
                }
            });
        }

        private void RefreshRows()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + RefreshInterval;
            rows = LiveRoom.PlayersLocalFirst()
                .ThenBy(rig => TagManagerControl.NameOf(rig.Creator), StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
    }
}
