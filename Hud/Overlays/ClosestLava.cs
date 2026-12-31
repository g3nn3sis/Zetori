// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.Hud.Styles;
using Zetori.Player;
using Zetori.Player.Rig;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Photon.Pun;
using UnityEngine;

namespace Zetori.Hud.Overlays
{
    internal sealed class ClosestLava : HudOverlay
    {
        internal static new bool enabled { get => CasterConfig.ClosestLavaEnabled.Value; set => CasterConfig.ClosestLavaEnabled.Value = value; }

        private const decimal NoDistance = -1m;
        private const float LargestRoundedDistance = 1e9f;

        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        private static readonly Vector2 Origin = new Vector2(0f, EdgeInset);

        private Pill? pill;
        private decimal? shownTenths;

        protected override bool ShownWhileEditing => enabled;

        protected override bool Active => enabled && (ReplaySession.Player is ReplayPlayer replay
            ? replay.Spectated != null
            : PhotonNetwork.InRoom && NetworkedPlayerManager.SelectedPlayer != null);

        protected override int SortingOrder => 5001;

        protected override ConfigEntry<HudStyle> Style => CasterConfig.ClosestLavaStyle;

        protected override ConfigEntry<int> Font => CasterConfig.ClosestLavaFont;

        protected override bool Build(RectTransform canvas, HudStyle style, HudFlow flow)
        {
            pill = Pill.Create(style, PillKind.ClosestLava, canvas, flow);
            RectTransform root = pill.Root;
            root.anchorMin = BottomCenter;
            root.anchorMax = BottomCenter;
            root.pivot = BottomCenter;
            root.anchoredPosition = Origin;
            shownTenths = null;
            Placement = new HudPlacement("Closest Lava", root, CasterConfig.ClosestLavaScale, CasterConfig.ClosestLavaOffsetX, CasterConfig.ClosestLavaOffsetY, EmptySize);
            return true;
        }

        protected override void Arrange() => Place(pill!.Root, Origin, CasterConfig.ClosestLavaScale, CasterConfig.ClosestLavaOffsetX, CasterConfig.ClosestLavaOffsetY);

        protected override void Refresh()
        {
            ApplyFontIfChanged();

            float? closest = ReplaySession.Player is ReplayPlayer replay ? ReplayClosest(replay) : LiveClosest();
            if (closest != null) ShowDistance(closest.Value);
            if (WatchedColor() is { } color) pill!.Tint(color);
        }

        private static Color? WatchedColor()
        {
            if (ReplaySession.Player is ReplayPlayer replay) return replay.Spectated?.Actor.Color;
            VRRig? target = NetworkedPlayerManager.SelectedPlayer;
            return target != null ? target.playerColor : (Color?)null;
        }

        private void ShowDistance(float distance)
        {
            decimal? tenths = Tenths(distance);
            if (tenths != null && tenths == shownTenths) return;
            shownTenths = tenths;
            pill!.Show(float.IsPositiveInfinity(distance) ? "--" : distance.ToString("0.0", CultureInfo.InvariantCulture) + "m");
        }

        private static decimal? Tenths(float distance)
        {
            if (float.IsPositiveInfinity(distance)) return NoDistance;
            if (distance >= LargestRoundedDistance) return null;
            return Math.Round((decimal)distance, 1, MidpointRounding.AwayFromZero);
        }

        private static float? LiveClosest()
        {
            VRRig? target = NetworkedPlayerManager.SelectedPlayer;
            if (target == null) return null;
            float best = float.PositiveInfinity;
            Vector3 from = target.transform.position;
            foreach (VRRig rig in NetworkedPlayerManager.ActiveRigs)
            {
                if (rig == null || rig == target || !RigTagState.IsLava(rig)) continue;
                float distance = Vector3.Distance(from, rig.transform.position);
                if (distance < best) best = distance;
            }
            return best;
        }

        private static float? ReplayClosest(ReplayPlayer replay)
        {
            ReplayPuppet? target = replay.Spectated;
            if (target == null) return null;
            float best = float.PositiveInfinity;
            Vector3 from = target.Body.position;
            foreach (ReplayPuppet puppet in replay.Puppets)
            {
                if (puppet == target || !puppet.Visible || puppet.Current.Tag != ReplayTagState.Lava) continue;
                float distance = Vector3.Distance(from, puppet.Body.position);
                if (distance < best) best = distance;
            }
            return best;
        }
    }
}
