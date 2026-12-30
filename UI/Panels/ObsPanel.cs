// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Obs;

namespace Zetori.UI.Panels
{
    internal sealed class ObsPanel
    {
        private const int HostLength = 253;
        private const int PortLength = 5;
        private const int PasswordLength = 128;
        private const int DefaultTransitionMilliseconds = 300;
        private const int UsualLongestTransitionMilliseconds = 3000;

        private string password = string.Empty;
        private string? invalidPort;
        private int frame = -1;
        private ObsConnectionState state;
        private string? error;
        private ObsStatus? status;
        private int? duration;
        private Action? pending;

        private static ObsSettings Settings => CasterConfig.Obs;

        internal void Draw(IPanelSurface panel)
        {
            Begin();
            Settings.Enabled.Value = panel.Toggle("Connect to OBS", Settings.Enabled.Value);
            panel.Hint(Settings.Enabled);
            panel.Label(Describe(state));
            if (error != null) panel.Label(error);
            if (ObsController.NeedsConfirmation) DrawConfirmation(panel);
            if (status is { } connected)
            {
                DrawRecording(panel, connected);
                DrawStreaming(panel, connected);
                DrawScenes(panel, connected);
            }
            if (panel.Fold("Connection")) panel.Indented(() => DrawConnection(panel));
            if (panel.Fold("Automation")) panel.Indented(() => ObsAutomationControls.Draw(panel, status));
        }

        internal void DrawSetup(IPanelSurface panel)
        {
            Begin();
            if (ObsController.NeedsConfirmation) DrawConfirmation(panel);
            DrawConnection(panel);
        }

        internal void DrawAutomation(IPanelSurface panel)
        {
            Begin();
            ObsAutomationControls.Draw(panel, status);
        }

        internal void DrawTransition(IPanelSurface panel)
        {
            Begin();
            if (status is { } connected) DrawTransitions(panel, connected);
        }

        private void Begin()
        {
            Action? action = pending;
            pending = null;
            action?.Invoke();
            Snapshot();
        }

        private void Snapshot()
        {
            if (Time.frameCount == frame) return;
            frame = Time.frameCount;
            state = ObsController.State;
            error = ObsController.LastError;
            status = ObsController.Status;
        }

        internal static string Describe(ObsConnectionState state) => state switch
        {
            ObsConnectionState.Connected => "Connected to OBS",
            ObsConnectionState.Connecting => "Connecting to OBS...",
            ObsConnectionState.Reconnecting => "Connection lost, trying again...",
            ObsConnectionState.Failed => "Not connected",
            _ => Settings.Enabled.Value ? "Not connected" : "OBS connection is off"
        };

        private static void DrawConfirmation(IPanelSurface panel)
        {
            string address = ObsController.Endpoint?.ToString() ?? Settings.Host.Value;
            panel.Label($"{address} is another computer. Zetori connects to it only after you allow it.");
            panel.Button("Allow This Address", () => panel.Confirm("Connect to Another Computer",
                $"Zetori will send your OBS password proof and control commands to {address}. Only allow a computer you trust.",
                ObsController.ConfirmRemote));
            panel.Hint("Allow connecting to this address.");
        }

        private void DrawRecording(IPanelSurface panel, ObsStatus connected)
        {
            panel.Label(connected.Recording
                ? $"{(connected.RecordingPaused ? "Recording paused" : "Recording")} {Clock(connected.RecordDuration)}, {DisplayFormat.FileSize(connected.RecordBytes)}"
                : "Not recording");
            if (connected.AvailableDiskSpaceMegabytes is { } free) panel.Label(ObsStatusText.FreeSpace(free));
            using (panel.Row())
            {
                bool recording = connected.Recording;
                panel.Button(recording ? "Stop Recording" : "Start Recording",
                    () => ObsController.Perform(session => recording ? session.StopRecordAsync() : session.StartRecordAsync()));
                panel.Hint("Start or stop the OBS recording.");
                bool paused = connected.RecordingPaused;
                panel.Button(paused ? "Resume" : "Pause",
                    () => ObsController.Perform(session => paused ? session.ResumeRecordAsync() : session.PauseRecordAsync()), recording);
                panel.Hint("Pause or resume the OBS recording.");
            }
            bool buffering = connected.ReplayBufferActive;
            using (panel.Row())
            {
                panel.Button(buffering ? "Stop Replay Buffer" : "Start Replay Buffer",
                    () => ObsController.Perform(session => buffering ? session.StopReplayBufferAsync() : session.StartReplayBufferAsync()));
                panel.Hint("The replay buffer keeps the last moments so they can be saved.");
                panel.Button("Save Replay", () => ObsController.Perform(session => session.SaveReplayBufferAsync()), buffering);
                panel.Hint("Save what the replay buffer holds now.");
            }
            if (connected.LastSavedReplayPath is { } saved) panel.Label($"Last saved: {Path.GetFileName(saved)}");
        }

        private static void DrawStreaming(IPanelSurface panel, ObsStatus connected)
        {
            if (connected.Streaming)
            {
                panel.Label($"{(connected.StreamReconnecting ? "Stream reconnecting" : "Live")} {Clock(connected.StreamDuration)}");
                panel.Label($"Dropped frames: {ObsStatusText.Dropped(connected.StreamSkippedFrames, connected.StreamTotalFrames)}");
                panel.Label($"Connection: {ObsStatusText.Quality(connected.StreamCongestion)}");
                panel.Button("Stop Streaming", () => panel.Confirm("Stop Streaming", "OBS stops broadcasting.",
                    () => ObsController.Perform(session => session.StopStreamAsync())));
                panel.Hint("End the broadcast. Asks first.");
            }
            else
            {
                panel.Label("Not streaming");
                panel.Button("Start Streaming", () => panel.Confirm("Start Streaming",
                    "OBS starts broadcasting to your streaming service straight away. Viewers can see it.",
                    () => ObsController.Perform(session => session.StartStreamAsync())));
                panel.Hint("Go live with the service set up in OBS. Asks first.");
            }
        }

        private void DrawScenes(IPanelSurface panel, ObsStatus connected)
        {
            IReadOnlyList<string> scenes = connected.Scenes;
            if (scenes.Count > 0)
            {
                int current = IndexOf(scenes, connected.CurrentScene);
                int chosen = panel.Choice("Scene", current, scenes);
                panel.Hint("The scene OBS is showing.");
                if (chosen != current && chosen >= 0 && chosen < scenes.Count)
                {
                    string scene = scenes[chosen];
                    ObsController.Perform(session => session.SetSceneAsync(scene));
                }
            }
            DrawTransitions(panel, connected);
        }

        private void DrawTransitions(IPanelSurface panel, ObsStatus connected)
        {
            IReadOnlyList<string> transitions = connected.Transitions;
            if (transitions.Count == 0) return;
            int active = IndexOf(transitions, connected.CurrentTransition);
            int wanted = panel.Choice("Transition", active, transitions);
            panel.Hint("How OBS moves between scenes.");
            if (wanted != active && wanted >= 0 && wanted < transitions.Count)
            {
                string transition = transitions[wanted];
                ObsController.Perform(session => session.SetTransitionAsync(transition));
            }
            if (!connected.TransitionFixed) DrawDuration(panel, connected);
        }

        private void DrawDuration(IPanelSurface panel, ObsStatus connected)
        {
            int shown = duration ?? connected.TransitionDurationMilliseconds ?? DefaultTransitionMilliseconds;
            int longest = Math.Max(UsualLongestTransitionMilliseconds, shown);
            int chosen = Mathf.RoundToInt(panel.Slider("Duration", shown, ObsSession.MinimumTransitionMilliseconds, longest, "F0", "ms", 50f));
            panel.Hint("How long the transition takes.");
            if (chosen != shown) duration = chosen;
            panel.Button("Set Duration", () => pending = () =>
            {
                if (duration is not { } wanted) return;
                duration = null;
                ObsController.Perform(session => session.SetTransitionDurationAsync(wanted));
            }, duration != null);
            panel.Hint("Send the new duration to OBS.");
        }

        private void DrawConnection(IPanelSurface panel)
        {
            panel.Label("Address");
            Settings.Host.Value = panel.TextField(Settings.Host.Value, HostLength);
            panel.Hint(Settings.Host);
            panel.Label("Port");
            string shown = invalidPort ?? Settings.Port.Value.ToString();
            string typed = panel.TextField(shown, PortLength);
            panel.Hint(Settings.Port);
            if (typed != shown)
            {
                bool valid = int.TryParse(typed, out int port) && port > 0 && port <= ushort.MaxValue;
                if (valid) Settings.Port.Value = port;
                invalidPort = valid ? null : typed;
            }
            if (ObsController.Endpoint == null) panel.Label("That address or port is not valid.");
            panel.Label(ObsController.HasPassword ? "A password is saved, encrypted for your Windows account." : "No password is saved.");
            password = panel.MaskedField(password, PasswordLength);
            panel.Hint("The password from OBS under Tools, WebSocket Server Settings.");
            using (panel.Row())
            {
                panel.Button("Save Password", () => pending = () =>
                {
                    ObsController.SetPassword(password);
                    password = string.Empty;
                }, password.Length > 0);
                panel.Hint("Keep this password, encrypted, on this computer.");
                panel.Button("Forget Password", () => panel.Confirm("Forget Password", "The saved OBS password is deleted.",
                    () => ObsController.SetPassword(string.Empty)), ObsController.HasPassword);
                panel.Hint("Delete the saved password.");
            }
            Settings.AutoReconnect.Value = panel.Toggle("Reconnect Automatically", Settings.AutoReconnect.Value);
            panel.Hint(Settings.AutoReconnect);
            panel.Button("Test Connection", () => pending = () =>
            {
                if (Settings.Enabled.Value) ObsController.Reconnect();
                else Settings.Enabled.Value = true;
            });
            panel.Hint("Connect now and show what happens above.");
        }

        private static int IndexOf(IReadOnlyList<string> names, string? wanted)
        {
            for (int i = 0; i < names.Count; i++)
                if (names[i] == wanted) return i;
            return -1;
        }

        private static string Clock(TimeSpan time) => DisplayFormat.Clock((float)time.TotalSeconds);
    }
}
