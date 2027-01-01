// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Obs;
using Zetori.UI.Icons;
using Zetori.UI.Sections;

namespace Zetori.UI.Desktop.App.Pages
{
    internal sealed class StreamingPage : AppPage
    {
        private const float StatusHeight = 44, TileHeight = 118, SceneHeight = 38, SceneRoom = 150, Lamp = 12, PictureShare = 0.46f;
        private const string SceneMark = "scenes";
        private static readonly Color Ready = new Color32(56, 190, 120, 255), Waiting = new Color32(240, 180, 41, 255), Live = new Color32(235, 48, 54, 255);
        private readonly AppForm setup, automation, transition, privacy;
        private readonly Action left, right, drawPicture, drawScenes;
        private readonly Action<int, Rect> drawTile, drawScene;
        private AppCanvas canvas = null!;
        private ObsStatus? status;
        private IReadOnlyList<string> scenes = Array.Empty<string>();

        internal StreamingPage(AppContext context) : base(context)
        {
            ObsSection section = context.Content.Obs;
            setup = context.Make("OBS Connection", section.DrawSetup, AppView.Streaming, SectionId.Obs);
            automation = context.Make("OBS Automation", section.DrawAutomation, AppView.Streaming, SectionId.Obs);
            transition = context.Make("OBS Transition", section.DrawTransition);
            privacy = context.Make("What Others See", SetupSections.DrawPrivacy, AppView.Streaming, SectionId.PlayerSettings);
            left = () => DrawForm("Connection", setup);
            right = () => DrawForm("Automation", automation);
            drawPicture = DrawPicture;
            drawScenes = () =>
            {
                DrawScenes();
                DrawForm("What Others See", privacy);
            };
            drawTile = DrawTile;
            drawScene = DrawScene;
        }

        internal override bool ShowsScreen(AppView view) => true;

        internal override void Draw(AppCanvas shared, AppView view)
        {
            canvas = shared;
            if (Event.current.type == EventType.Layout)
            {
                status = ObsController.Status;
                if (status is { Scenes: { Count: > 0 } known }) scenes = known;
            }
            DrawStatus();
            canvas.Grid(3, 3, TileHeight, 10, drawTile);
            canvas.Split(PictureShare, drawPicture, drawScenes);
            canvas.Split(0.46f, left, right);
        }

        private void DrawStatus()
        {
            ObsConnectionState state = ObsController.State;
            Rect area = canvas.Take(StatusHeight);
            bool enabled = CasterConfig.Obs.Enabled.Value;
            Color lamp = state switch
            {
                ObsConnectionState.Connected => Ready,
                ObsConnectionState.Connecting or ObsConnectionState.Reconnecting => Waiting,
                _ => new Color(0.45f, 0.47f, 0.52f)
            };
            canvas.Window.Dot(new Rect(area.x, area.center.y - Lamp / 2, Lamp, Lamp), lamp);
            var line = new Rect(area.x, area.center.y - canvas.Line / 2, area.width, canvas.Line);
            if (canvas.ButtonFromRight(ref line, enabled ? "Disconnect" : "Connect", !enabled)) CasterConfig.Obs.Enabled.Value = !enabled;
            string about = ObsController.LastError ?? (state == ObsConnectionState.Connected ? "Record, stream and switch scenes from here." : "Turn on the WebSocket server in OBS under Tools, then connect.");
            canvas.Pair(new Rect(area.x + Lamp + 12, area.y, line.width - Lamp - 12, area.height), ObsSection.Describe(state), about);
        }

        private void DrawTile(int index, Rect area)
        {
            canvas.Window.Painter.DrawTile(area, 0);
            switch (index)
            {
                case 0:
                    DrawRecording(area);
                    break;
                case 1:
                    DrawStream(area);
                    break;
                default:
                    DrawBuffer(area);
                    break;
            }
        }

        private void DrawRecording(Rect area)
        {
            bool on = status is { Recording: true }, paused = status is { RecordingPaused: true };
            string about = status == null ? "Records your screen in OBS" : on ? $"{(paused ? "Paused at" : "Recording")} {Clock(status.RecordDuration)}, {DisplayFormat.FileSize(status.RecordBytes)}"
                : status.AvailableDiskSpaceMegabytes is { } free ? ObsStatusText.FreeSpace(free) : "Not recording";
            Rect line = Describe(area, IconGlyph.Record, "Recording", about, on);
            if (on && canvas.ButtonFromRight(ref line, paused ? "Resume" : "Pause")) ObsController.Perform(session => paused ? session.ResumeRecordAsync() : session.PauseRecordAsync());
            if (canvas.ButtonFromRight(ref line, on ? "Stop" : "Start", !on, status != null)) ObsController.Perform(session => on ? session.StopRecordAsync() : session.StartRecordAsync());
        }

        private void DrawStream(Rect area)
        {
            bool on = status is { Streaming: true };
            string about = status == null ? "Goes live with the service set up in OBS" : on
                ? $"{(status.StreamReconnecting ? "Reconnecting" : "Live")} {Clock(status.StreamDuration)}, {ObsStatusText.Dropped(status.StreamSkippedFrames, status.StreamTotalFrames)} dropped" : "Not streaming";
            Rect line = Describe(area, IconGlyph.Broadcast, "Stream", about, on);
            if (!canvas.ButtonFromRight(ref line, on ? "End" : "Go Live", !on, status != null)) return;
            if (on) canvas.Confirm("Stop Streaming", "OBS stops broadcasting.", () => ObsController.Perform(session => session.StopStreamAsync()));
            else canvas.Confirm("Start Streaming", "OBS starts broadcasting to your streaming service straight away. Viewers can see it.", () => ObsController.Perform(session => session.StartStreamAsync()));
        }

        private void DrawBuffer(Rect area)
        {
            bool on = status is { ReplayBufferActive: true };
            string about = status?.LastSavedReplayPath is { } saved ? $"Last saved: {Path.GetFileName(saved)}" : "Keeps the last moments so you can save them";
            Rect line = Describe(area, IconGlyph.Clock, "Replay Buffer", about, on);
            if (canvas.ButtonFromRight(ref line, on ? "Stop" : "Start", !on, status != null)) ObsController.Perform(session => on ? session.StopReplayBufferAsync() : session.StartReplayBufferAsync());
            if (on && canvas.ButtonFromRight(ref line, "Save", true)) ObsController.Perform(session => session.SaveReplayBufferAsync());
        }

        private Rect Describe(Rect area, IconGlyph icon, string title, string about, bool on)
        {
            float amount = canvas.Window.Eased(on);
            canvas.Icon(new Rect(area.x + 14, area.y + 16, 14, 14), IconLibrary.Graphic(icon), Color.Lerp(canvas.Theme.Text, Live, amount));
            canvas.Text(new Rect(area.x + 36, area.y + 12, area.width - 46, 22), title, bold: true);
            canvas.Text(new Rect(area.x + 14, area.y + 38, area.width - 24, 18), canvas.Window.Shortened(about, area.width - 28), opacity: 0.6f, growth: -1);
            return new Rect(area.x + 14, area.yMax - canvas.Line - 12, area.width - 26, canvas.Line);
        }

        private void DrawPicture()
        {
            canvas.Heading("Your Picture");
            canvas.Window.Photo(canvas.Take(Mathf.Floor(canvas.Width * Screen.height / Mathf.Max(1, Screen.width))), canvas.Window.ScreenPicture, canvas.Corner);
        }

        private void DrawScenes()
        {
            canvas.Heading("Scenes");
            if (status is not { Scenes: { Count: > 0 } })
            {
                canvas.Note(status == null ? "Your OBS scenes show up here as buttons once you are connected." : "This OBS collection has no scenes yet.");
                return;
            }
            canvas.Mark(SceneMark);
            canvas.Grid(scenes.Count, Mathf.Max(2, Mathf.FloorToInt(canvas.Width / SceneRoom)), SceneHeight, 8, drawScene);
            canvas.Form(transition);
        }

        private void DrawScene(int index, Rect area)
        {
            string scene = scenes[index];
            bool chosen = status?.CurrentScene == scene;
            if (chosen) canvas.Window.AimMark(SceneMark, index, area);
            if (canvas.Window.ChipButton(area, scene, chosen) && !chosen) ObsController.Perform(session => session.SetSceneAsync(scene));
        }

        private void DrawForm(string title, AppForm form)
        {
            canvas.Heading(title);
            canvas.Form(form);
        }

        private static string Clock(TimeSpan time) => DisplayFormat.Clock((float)time.TotalSeconds);
    }
}
