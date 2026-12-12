// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Globalization;
using Photon.Pun;
using UnityEngine;
using Zetori.GameCamera;
using Zetori.Replay;

namespace Zetori.UI.Menus
{
    internal sealed class MenuStatus
    {
        private const float ChipHeight = 16f;
        private const float ChipGap = 4f;
        private const float ChipPadding = 7f;
        private const float DotSize = 6f;
        private const float DotGap = 4f;
        private const float TextSlack = 2f;
        private const float DimAlpha = 0.6f;
        private const float PulseSpeed = 5f;
        private const float FpsResponse = 4f;
        private const float FpsRefreshSeconds = 0.25f;
        private const string Offline = "Offline";
        private const string RecordingText = "REC";
        private const string ReplayingText = "REPLAY";
        private const string BufferingText = "INSTANT REPLAY";
        private const string FpsSuffix = " FPS";
        private const string ClockFormat = "HH:mm";

        private static readonly Color RecordColor = new Color(0.82f, 0.14f, 0.14f, 0.92f);
        private static readonly Color OnlineColor = new Color(0.3f, 0.85f, 0.4f, 1f);
        private static readonly Color OfflineColor = new Color(0.55f, 0.55f, 0.55f, 1f);

        private readonly GUIContent measured = new GUIContent();
        private readonly Chip recording = new Chip();
        private readonly Chip camera = new Chip();
        private readonly Chip room = new Chip();
        private readonly Chip fps = new Chip();
        private readonly Chip clock = new Chip();
        private float smoothedFps;
        private float nextFpsRefresh;
        private string fpsText = string.Empty;
        private int clockHour = -1;
        private int clockMinute = -1;
        private string clockText = string.Empty;
        private string roomCode = string.Empty;
        private int roomPlayers = -1;
        private int roomCapacity = -1;
        private string roomText = Offline;

        internal void Tick(float dt)
        {
            TickFps(dt);
            TickClock();
        }

        internal void Draw(PanelSkin skin, MenuStyles styles, Rect strip)
        {
            float top = strip.y + (strip.height - ChipHeight) * 0.5f;
            float right = strip.xMax - ChipGap * 2f;
            right = DrawChip(skin, styles, clock, clockText, right, top, ChipKind.Plain, null);
            right = DrawChip(skin, styles, fps, fpsText, right, top, ChipKind.Plain, null);
            right = DrawRoom(skin, styles, right, top);
            right = DrawChip(skin, styles, camera, CameraName(CameraManager.mode), right, top, ChipKind.Plain, null);
            DrawRecording(skin, styles, right, top);
        }

        private void TickFps(float dt)
        {
            if (dt > 0f)
            {
                float instant = 1f / dt;
                smoothedFps = smoothedFps <= 0f ? instant : Mathf.Lerp(smoothedFps, instant, 1f - Mathf.Exp(-dt * FpsResponse));
            }
            if (Time.unscaledTime < nextFpsRefresh) return;
            nextFpsRefresh = Time.unscaledTime + FpsRefreshSeconds;
            fpsText = Mathf.RoundToInt(smoothedFps).ToString(CultureInfo.InvariantCulture) + FpsSuffix;
        }

        private void TickClock()
        {
            DateTime now = DateTime.Now;
            if (now.Minute == clockMinute && now.Hour == clockHour) return;
            clockMinute = now.Minute;
            clockHour = now.Hour;
            clockText = now.ToString(ClockFormat, CultureInfo.InvariantCulture);
        }

        private float DrawRoom(PanelSkin skin, MenuStyles styles, float right, float top)
        {
            var current = PhotonNetwork.CurrentRoom;
            if (!PhotonNetwork.InRoom || current == null) return DrawChip(skin, styles, room, Offline, right, top, ChipKind.Plain, OfflineColor);
            string code = StreamerMode.RoomCode(current.Name);
            if (code != roomCode || current.PlayerCount != roomPlayers || current.MaxPlayers != roomCapacity)
            {
                roomCode = code;
                roomPlayers = current.PlayerCount;
                roomCapacity = current.MaxPlayers;
                roomText = $"{code} {roomPlayers}/{roomCapacity}";
            }
            return DrawChip(skin, styles, room, roomText, right, top, ChipKind.Plain, OnlineColor);
        }

        private void DrawRecording(PanelSkin skin, MenuStyles styles, float right, float top)
        {
            if (ReplaySession.IsRecording)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * PulseSpeed);
                DrawChip(skin, styles, recording, RecordingText, right, top, ChipKind.Record, new Color(1f, 1f, 1f, pulse));
            }
            else if (ReplaySession.IsReplaying) DrawChip(skin, styles, recording, ReplayingText, right, top, ChipKind.Accent, null);
            else if (ReplaySession.IsBuffering) DrawChip(skin, styles, recording, BufferingText, right, top, ChipKind.Dim, null);
        }

        private float DrawChip(PanelSkin skin, MenuStyles styles, Chip chip, string text, float right, float top, ChipKind kind, Color? dot)
        {
            chip.Fit(text, styles.Regular, measured);
            float dotWidth = dot != null ? DotSize + DotGap : 0f;
            float width = ChipPadding * 2f + dotWidth + chip.Width;
            var area = new Rect(right - width, top, width, ChipHeight);
            DrawBackground(skin, area, kind);
            float x = area.x + ChipPadding;
            if (dot is Color dotColor)
            {
                skin.DrawDisc(new Rect(x, area.y + (ChipHeight - DotSize) * 0.5f, DotSize, DotSize), dotColor);
                x += dotWidth;
            }
            styles.Label(new Rect(x, area.y, chip.Width, ChipHeight), text, styles.Regular, kind == ChipKind.Dim ? DimAlpha : 1f);
            return area.x - ChipGap;
        }

        private static void DrawBackground(PanelSkin skin, Rect area, ChipKind kind)
        {
            switch (kind)
            {
                case ChipKind.Record:
                    skin.DrawPill(area, RecordColor);
                    break;
                case ChipKind.Accent:
                    skin.DrawAccentPill(area);
                    break;
                default:
                    skin.DrawControl(area, false, 0f);
                    break;
            }
        }

        private static string CameraName(CameraMode mode) => mode switch
        {
            CameraMode.Freecam => "Freecam",
            CameraMode.Spectator => "Spectator",
            CameraMode.Web => "Web",
            CameraMode.Camera => "Camera",
            CameraMode.Path => "Path",
            _ => "Default"
        };

        private enum ChipKind { Plain, Record, Accent, Dim }

        private sealed class Chip
        {
            private string text = string.Empty;

            internal float Width { get; private set; }

            internal void Fit(string value, GUIStyle style, GUIContent content)
            {
                if (value == text) return;
                text = value;
                content.text = value;
                Width = Mathf.Ceil(style.CalcSize(content).x) + TextSlack;
            }
        }
    }
}
