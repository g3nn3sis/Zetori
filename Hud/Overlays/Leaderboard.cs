// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using BepInEx.Configuration;
using Zetori.Base.Config;
using Zetori.Hud.Layout;
using Zetori.Player;
using Zetori.Player.Rig;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.Shared.Assets;
using Photon.Pun;
using UnityEngine;

namespace Zetori.Hud.Overlays
{
    internal sealed class Leaderboard : HudOverlay
    {
        internal static new bool enabled { get => CasterConfig.LeaderboardEnabled.Value; set => CasterConfig.LeaderboardEnabled.Value = value; }

        private const float SmallestFittedScale = 0.5f;
        private const string LocalKeyLabel = "0";
        private static readonly string[] KeyLabels = Enumerable.Range(1, NetworkedPlayerManager.KeyedOtherPlayers).Select(number => number.ToString()).ToArray();

        private LeaderboardView? view;

        protected override bool ShownWhileEditing => enabled;

        protected override bool Active => enabled && (PhotonNetwork.InRoom || ReplaySession.IsReplaying);

        protected override int SortingOrder => 5000;

        protected override ConfigEntry<HudStyle> Style => CasterConfig.LeaderboardStyle;

        protected override ConfigEntry<int> Font => CasterConfig.LeaderboardFont;

        protected override HudFlow Flow => HudFlow.For(HudLayout.PositionOf(HudSlot.Leaderboard));

        protected override bool Build(RectTransform canvas, HudStyle style, HudFlow flow)
        {
            view = LeaderboardView.Create(style, canvas, flow);
            Placement = new HudPlacement("Leaderboard", view.Root, CasterConfig.LeaderboardScale, CasterConfig.LeaderboardOffsetX, CasterConfig.LeaderboardOffsetY, EmptySize);
            return true;
        }

        protected override void Arrange()
        {
            RectTransform board = view!.Root;
            HudPosition position = HudLayout.PositionOf(HudSlot.Leaderboard);
            Place(board, position, EdgeInset, CasterConfig.LeaderboardScale, CasterConfig.LeaderboardOffsetX, CasterConfig.LeaderboardOffsetY, LargestScaleOnScreen(board, position));
        }

        private static float LargestScaleOnScreen(RectTransform board, HudPosition position)
        {
            float raised = CasterConfig.LeaderboardOffsetY.Value;
            float fromEdge = EdgeInset + (AnchorOf(position).y > 0.5f ? -raised : raised);
            float screenHeight = ((RectTransform)board.parent).rect.height;
            return HudFit.Scale(CasterConfig.LeaderboardScale.Value, board.rect.height, screenHeight, fromEdge, EdgeInset, SmallestFittedScale);
        }

        protected override void Idle() => view?.HideFrom(0);

        protected override void Refresh()
        {
            ApplyFontIfChanged();

            LeaderboardView board = view!;
            int rowsBefore = board.RowCount;
            bool showIcons = CasterConfig.LeaderboardPlatformIcons.Value;
            bool showFps = CasterConfig.LeaderboardFps.Value;
            int shown = ReplaySession.Player is ReplayPlayer replay
                ? ShowReplay(board, replay, showFps, showIcons)
                : ShowLive(board, showFps, showIcons);
            board.HideFrom(shown);
            if (board.RowCount != rowsBefore) InvalidateFont();
        }

        private static int ShowLive(LeaderboardView board, bool showFps, bool showIcons)
        {
            VRRig[] rigs = NetworkedPlayerManager.activeRigs ?? Array.Empty<VRRig>();
            VRRig? selected = NetworkedPlayerManager.selectedPlayer;
            int shown = 0;
            VRRig? local = NetworkedPlayerManager.LocalRig;
            if (local != null) FillLive(board, shown++, LocalKeyLabel, local, local.Creator?.NickName ?? local.playerNameVisible ?? "Player", selected, showFps, showIcons);
            int otherIndex = 0;
            for (int i = 0; i < rigs.Length; i++)
            {
                VRRig rig = rigs[i];
                if (!NetworkedPlayerManager.IsOtherPlayer(rig)) continue;
                int keyOrdinal = otherIndex++;
                if (rig.Creator == null) continue;
                FillLive(board, shown++, KeyLabel(keyOrdinal), rig, rig.Creator.NickName ?? "Player", selected, showFps, showIcons);
            }
            return shown;
        }

        private static void FillLive(LeaderboardView board, int index, string number, VRRig rig, string name, VRRig? selected, bool showFps, bool showIcons)
        {
            int fps = showFps ? Mathf.RoundToInt(NetworkedPlayerManager.GetFPS(rig)) : 0;
            int platform = showIcons ? NetworkedPlayerManager.GetPlatform(rig) : 0;
            Fill(board, index, number, name, RigTagState.IsTagged(rig), rig == selected, showFps, fps, showIcons, platform, RigSkin.Of(rig));
        }

        private static int ShowReplay(LeaderboardView board, ReplayPlayer replay, bool showFps, bool showIcons)
        {
            ReplayPuppet? selected = replay.Spectated;
            int shown = 0;
            foreach (ReplayPuppet puppet in replay.Puppets)
                if (puppet.Visible && puppet.Actor.IsLocal) FillReplay(board, shown++, LocalKeyLabel, puppet, selected, showFps, showIcons);
            int otherIndex = 0;
            foreach (ReplayPuppet puppet in replay.Puppets)
            {
                if (!puppet.IsOtherPresent) continue;
                FillReplay(board, shown++, KeyLabel(otherIndex++), puppet, selected, showFps, showIcons);
            }
            return shown;
        }

        private static void FillReplay(LeaderboardView board, int index, string number, ReplayPuppet puppet, ReplayPuppet? selected, bool showFps, bool showIcons)
        {
            ActorFrame frame = puppet.Current;
            int platform = showIcons ? puppet.Actor.Platform : 0;
            RigSkin skin = RigSkin.Of(NetworkedPlayerManager.LocalRig?.materialsToChangeTo, frame.Material, puppet.Actor.Color);
            Fill(board, index, number, puppet.Actor.Name, frame.Tag != ReplayTagState.None, puppet == selected, showFps, frame.Fps, showIcons, platform, skin);
        }

        private static void Fill(LeaderboardView board, int index, string number, string name, bool tagged, bool selected, bool showFps, int fps, bool showIcons, int platform, RigSkin skin)
        {
            Sprite? icon = platform == 1 ? AssetManager.smallMetaSprite : platform == 2 ? AssetManager.smallSteamSprite : null;
            board.Set(index, new LeaderboardRow(number, name, tagged, selected, showFps, fps, showIcons, icon, skin));
        }

        private static string KeyLabel(int otherIndex) => otherIndex < KeyLabels.Length ? KeyLabels[otherIndex] : string.Empty;
    }
}
