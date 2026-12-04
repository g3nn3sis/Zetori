// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.Player;
using Zetori.Replay;
using Zetori.Replay.Playback;
using Zetori.Shared.Assets;
using Photon.Pun;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Zetori.Hud.Overlays
{
    internal sealed class Leaderboard : HudOverlay
    {
        internal static new bool enabled { get => CasterConfig.LeaderboardEnabled.Value; set => CasterConfig.LeaderboardEnabled.Value = value; }

        private static readonly Color TaggedColor = new Color(1f, 0.33f, 0.05f, 1f);
        private static readonly Color FpsGoodColor = new Color(0.3f, 0.9f, 0.3f);
        private static readonly Color FpsWarnColor = new Color(0.95f, 0.85f, 0.3f);
        private static readonly Color FpsBadColor = new Color(0.95f, 0.3f, 0.3f);
        private const string LocalKeyLabel = "0";
        private static readonly string[] KeyLabels = { "1", "2", "3", "4", "5", "6", "7", "8", "9" };

        private sealed class Row
        {
            internal GameObject Go = null!;
            internal TMP_Text Number = null!;
            internal TMP_Text Name = null!;
            internal TMP_Text Fps = null!;
            internal Image Platform = null!;
            internal int FpsValue = int.MinValue;
        }

        private readonly List<Row> rows = new List<Row>();
        private RectTransform? root;
        private GameObject? rowTemplate;

        protected override bool ShownWhileEditing => enabled;

        protected override bool Active => enabled && (PhotonNetwork.InRoom || ReplaySession.IsReplaying);

        protected override GameObject? Prefab => HudAssets.LeaderboardPrefab;

        protected override bool Bind(GameObject canvas)
        {
            root = canvas.transform.Find("Leaderboard") as RectTransform;
            rowTemplate = root != null ? root.Find("RowTemplate")?.gameObject : null;
            if (root == null || rowTemplate == null) return false;
            Placement = new HudPlacement("Leaderboard", root, CasterConfig.LeaderboardScale, CasterConfig.LeaderboardOffsetX, CasterConfig.LeaderboardOffsetY, EmptySize);
            return true;
        }

        protected override void Arrange() =>
            Place(root!, HudLayout.PositionOf(HudSlot.Leaderboard), EdgeInset, CasterConfig.LeaderboardScale, CasterConfig.LeaderboardOffsetX, CasterConfig.LeaderboardOffsetY);

        protected override void Refresh()
        {
            ApplyFontIfChanged();

            bool showIcons = CasterConfig.LeaderboardPlatformIcons.Value;
            bool showFps = CasterConfig.LeaderboardFps.Value;
            int shown = ReplaySession.Player is ReplayPlayer replay
                ? ShowReplay(replay, showFps, showIcons)
                : ShowLive(showFps, showIcons);
            for (int i = shown; i < rows.Count; i++)
                if (rows[i].Go.activeSelf) rows[i].Go.SetActive(false);
        }

        private int ShowLive(bool showFps, bool showIcons)
        {
            VRRig[] rigs = NetworkedPlayerManager.activeRigs ?? Array.Empty<VRRig>();
            VRRig? selected = NetworkedPlayerManager.selectedPlayer;
            int shown = 0;
            VRRig? local = NetworkedPlayerManager.LocalRig;
            if (local != null) FillLive(GetRow(shown++), LocalKeyLabel, local, local.Creator?.NickName ?? local.playerNameVisible ?? "Player", selected, showFps, showIcons);
            int otherIndex = 0;
            for (int i = 0; i < rigs.Length; i++)
            {
                VRRig rig = rigs[i];
                if (!NetworkedPlayerManager.IsOtherPlayer(rig)) continue;
                int keyOrdinal = otherIndex++;
                if (rig.Creator == null) continue;
                FillLive(GetRow(shown++), KeyLabel(keyOrdinal), rig, rig.Creator.NickName ?? "Player", selected, showFps, showIcons);
            }
            return shown;
        }

        private static void FillLive(Row row, string number, VRRig rig, string name, VRRig? selected, bool showFps, bool showIcons)
        {
            int fps = showFps ? Mathf.RoundToInt(NetworkedPlayerManager.GetFPS(rig)) : 0;
            int platform = showIcons ? NetworkedPlayerManager.GetPlatform(rig) : 0;
            Fill(row, number, name, RigTagState.IsTagged(rig), rig == selected, showFps, fps, showIcons, platform);
        }

        private int ShowReplay(ReplayPlayer replay, bool showFps, bool showIcons)
        {
            ReplayPuppet? selected = replay.Spectated;
            int shown = 0;
            foreach (ReplayPuppet puppet in replay.Puppets)
                if (puppet.Visible && puppet.Actor.IsLocal) FillReplay(GetRow(shown++), LocalKeyLabel, puppet, selected, showFps, showIcons);
            int otherIndex = 0;
            foreach (ReplayPuppet puppet in replay.Puppets)
            {
                if (!puppet.IsOtherPresent) continue;
                FillReplay(GetRow(shown++), KeyLabel(otherIndex++), puppet, selected, showFps, showIcons);
            }
            return shown;
        }

        private static void FillReplay(Row row, string number, ReplayPuppet puppet, ReplayPuppet? selected, bool showFps, bool showIcons)
        {
            ActorFrame frame = puppet.Current;
            int platform = showIcons ? puppet.Actor.Platform : 0;
            Fill(row, number, puppet.Actor.Name, frame.Tag != ReplayTagState.None, puppet == selected, showFps, frame.Fps, showIcons, platform);
        }

        private static void Fill(Row row, string number, string name, bool tagged, bool selected, bool showFps, int fps, bool showIcons, int platform)
        {
            if (row.Number.text != number) row.Number.text = number;
            if (row.Name.text != name) row.Name.text = name;
            Color color = tagged ? TaggedColor : Color.white;
            if (row.Name.color != color) row.Name.color = color;
            FontStyles style = selected ? FontStyles.Bold : FontStyles.Normal;
            if (row.Name.fontStyle != style) row.Name.fontStyle = style;

            if (row.Fps.gameObject.activeSelf != showFps) row.Fps.gameObject.SetActive(showFps);
            if (showFps && fps != row.FpsValue)
            {
                row.FpsValue = fps;
                row.Fps.text = $"{fps} FPS";
                row.Fps.color = FpsColor(fps);
            }

            if (row.Platform.gameObject.activeSelf != showIcons) row.Platform.gameObject.SetActive(showIcons);
            Sprite? icon = platform == 1 ? AssetManager.smallMetaSprite : platform == 2 ? AssetManager.smallSteamSprite : null;
            if (row.Platform.sprite != icon) row.Platform.sprite = icon;
            if (row.Platform.enabled != (icon != null)) row.Platform.enabled = icon != null;
        }

        private static string KeyLabel(int otherIndex) => otherIndex < KeyLabels.Length ? KeyLabels[otherIndex] : string.Empty;

        private Row GetRow(int index)
        {
            while (rows.Count <= index)
            {
                GameObject go = Instantiate(rowTemplate!, root);
                go.name = $"Row{rows.Count}";
                TMP_Text fps = go.transform.Find("Fps").GetComponent<TMP_Text>();
                fps.textWrappingMode = TextWrappingModes.NoWrap;
                fps.overflowMode = TextOverflowModes.Overflow;
                var row = new Row
                {
                    Go = go,
                    Number = go.transform.Find("Number").GetComponent<TMP_Text>(),
                    Name = go.transform.Find("Name").GetComponent<TMP_Text>(),
                    Fps = fps,
                    Platform = go.transform.Find("Platform").GetComponent<Image>(),
                };
                rows.Add(row);
                InvalidateFont();
            }
            Row r = rows[index];
            if (!r.Go.activeSelf) r.Go.SetActive(true);
            return r;
        }

        private static Color FpsColor(int fps)
        {
            if (fps >= FrameRateThresholds.Good) return FpsGoodColor;
            if (fps >= FrameRateThresholds.Warning) return FpsWarnColor;
            return FpsBadColor;
        }
    }
}
