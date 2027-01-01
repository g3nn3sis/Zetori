// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base.Config;
using Zetori.Obs;

namespace Zetori.UI.Sections
{
    internal sealed class ObsSection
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

        internal void Draw(IControlSurface surface)
        {
            Begin();
            Settings.Enabled.Value = surface.Toggle("Connect to OBS", Settings.Enabled.Value);
            surface.Hint(Settings.Enabled);
            surface.Label(Describe(state));
            if (error != null) surface.Label(error);
            if (ObsController.NeedsConfirmation) DrawConfirmation(surface);
            if (status is { } connected)
            {
                DrawRecording(surface, connected);
                DrawStreaming(surface, connected);
                DrawScenes(surface, connected);
            }
            if (surface.Fold("Connection")) surface.Indented(() => DrawConnection(surface));
            if (surface.Fold("Automation")) surface.Indented(() => ObsAutomationControls.Draw(surface, status));
        }

        internal void DrawSetup(IControlSurface surface)
        {
            Begin();
            if (ObsController.NeedsConfirmation) DrawConfirmation(surface);
            DrawConnection(surface);
        }

        internal void DrawAutomation(IControlSurface surface)
        {
            Begin();
            ObsAutomationControls.Draw(surface, status);
        }

        internal void DrawTransition(IControlSurface surface)
        {
            Begin();
            if (status is { } connected) DrawTransitions(surface, connected);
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

        private static void DrawConfirmation(IControlSurface surface)
        {
            string address = ObsController.Endpoint?.ToString() ?? Settings.Host.Value;
            surface.Label($"{address} is another computer. Zetori connects to it only after you allow it.");
            surface.Button("Allow This Address", () => surface.Confirm("Connect to Another Computer",
                $"Zetori will send your OBS password proof and control commands to {address}. Only allow a computer you trust.",
                ObsController.ConfirmRemote));
            surface.Hint("Allow connecting to this address.");
        }

        private void DrawRecording(IControlSurface surface, ObsStatus connected)
        {
            surface.Label(connected.Recording
                ? $"{(connected.RecordingPaused ? "Recording paused" : "Recording")} {Clock(connected.RecordDuration)}, {DisplayFormat.FileSize(connected.RecordBytes)}"
                : "Not recording");
            if (connected.AvailableDiskSpaceMegabytes is { } free) surface.Label(ObsStatusText.FreeSpace(free));
            using (surface.Row())
            {
                bool recording = connected.Recording;
                surface.Button(recording ? "Stop Recording" : "Start Recording",
                    () => ObsController.Perform(session => recording ? session.StopRecordAsync() : session.StartRecordAsync()));
                surface.Hint("Start or stop the OBS recording.");
                bool paused = connected.RecordingPaused;
                surface.Button(paused ? "Resume" : "Pause",
                    () => ObsController.Perform(session => paused ? session.ResumeRecordAsync() : session.PauseRecordAsync()), recording);
                surface.Hint("Pause or resume the OBS recording.");
            }
            bool buffering = connected.ReplayBufferActive;
            using (surface.Row())
            {
                surface.Button(buffering ? "Stop Replay Buffer" : "Start Replay Buffer",
                    () => ObsController.Perform(session => buffering ? session.StopReplayBufferAsync() : session.StartReplayBufferAsync()));
                surface.Hint("The replay buffer keeps the last moments so they can be saved.");
                surface.Button("Save Replay", () => ObsController.Perform(session => session.SaveReplayBufferAsync()), buffering);
                surface.Hint("Save what the replay buffer holds now.");
            }
            if (connected.LastSavedReplayPath is { } saved) surface.Label($"Last saved: {Path.GetFileName(saved)}");
        }

        private static void DrawStreaming(IControlSurface surface, ObsStatus connected)
        {
            if (connected.Streaming)
            {
                surface.Label($"{(connected.StreamReconnecting ? "Stream reconnecting" : "Live")} {Clock(connected.StreamDuration)}");
                surface.Label($"Dropped frames: {ObsStatusText.Dropped(connected.StreamSkippedFrames, connected.StreamTotalFrames)}");
                surface.Label($"Connection: {ObsStatusText.Quality(connected.StreamCongestion)}");
                surface.Button("Stop Streaming", () => surface.Confirm("Stop Streaming", "OBS stops broadcasting.",
                    () => ObsController.Perform(session => session.StopStreamAsync())));
                surface.Hint("End the broadcast. Asks first.");
            }
            else
            {
                surface.Label("Not streaming");
                surface.Button("Start Streaming", () => surface.Confirm("Start Streaming",
                    "OBS starts broadcasting to your streaming service straight away. Viewers can see it.",
                    () => ObsController.Perform(session => session.StartStreamAsync())));
                surface.Hint("Go live with the service set up in OBS. Asks first.");
            }
        }

        private void DrawScenes(IControlSurface surface, ObsStatus connected)
        {
            IReadOnlyList<string> scenes = connected.Scenes;
            if (scenes.Count > 0)
            {
                int current = IndexOf(scenes, connected.CurrentScene);
                int chosen = surface.Choice("Scene", current, scenes);
                surface.Hint("The scene OBS is showing.");
                if (chosen != current && chosen >= 0 && chosen < scenes.Count)
                {
                    string scene = scenes[chosen];
                    ObsController.Perform(session => session.SetSceneAsync(scene));
                }
            }
            DrawTransitions(surface, connected);
        }

        private void DrawTransitions(IControlSurface surface, ObsStatus connected)
        {
            IReadOnlyList<string> transitions = connected.Transitions;
            if (transitions.Count == 0) return;
            int active = IndexOf(transitions, connected.CurrentTransition);
            int wanted = surface.Choice("Transition", active, transitions);
            surface.Hint("How OBS moves between scenes.");
            if (wanted != active && wanted >= 0 && wanted < transitions.Count)
            {
                string transition = transitions[wanted];
                ObsController.Perform(session => session.SetTransitionAsync(transition));
            }
            if (!connected.TransitionFixed) DrawDuration(surface, connected);
        }

        private void DrawDuration(IControlSurface surface, ObsStatus connected)
        {
            int shown = duration ?? connected.TransitionDurationMilliseconds ?? DefaultTransitionMilliseconds;
            int longest = Math.Max(UsualLongestTransitionMilliseconds, shown);
            int chosen = Mathf.RoundToInt(surface.Slider("Duration", shown, ObsSession.MinimumTransitionMilliseconds, longest, "F0", "ms", 50f));
            surface.Hint("How long the transition takes.");
            if (chosen != shown) duration = chosen;
            surface.Button("Set Duration", () => pending = () =>
            {
                if (duration is not { } wanted) return;
                duration = null;
                ObsController.Perform(session => session.SetTransitionDurationAsync(wanted));
            }, duration != null);
            surface.Hint("Send the new duration to OBS.");
        }

        private void DrawConnection(IControlSurface surface)
        {
            surface.Label("Address");
            Settings.Host.Value = surface.TextField(Settings.Host.Value, HostLength);
            surface.Hint(Settings.Host);
            surface.Label("Port");
            string shown = invalidPort ?? Settings.Port.Value.ToString();
            string typed = surface.TextField(shown, PortLength);
            surface.Hint(Settings.Port);
            if (typed != shown)
            {
                bool valid = int.TryParse(typed, out int port) && port > 0 && port <= ushort.MaxValue;
                if (valid) Settings.Port.Value = port;
                invalidPort = valid ? null : typed;
            }
            if (ObsController.Endpoint == null) surface.Label("That address or port is not valid.");
            surface.Label(ObsController.HasPassword ? "A password is saved, encrypted for your Windows account." : "No password is saved.");
            password = surface.MaskedField(password, PasswordLength);
            surface.Hint("The password from OBS under Tools, WebSocket Server Settings.");
            using (surface.Row())
            {
                surface.Button("Save Password", () => pending = () =>
                {
                    ObsController.SetPassword(password);
                    password = string.Empty;
                }, password.Length > 0);
                surface.Hint("Keep this password, encrypted, on this computer.");
                surface.Button("Forget Password", () => surface.Confirm("Forget Password", "The saved OBS password is deleted.",
                    () => ObsController.SetPassword(string.Empty)), ObsController.HasPassword);
                surface.Hint("Delete the saved password.");
            }
            Settings.AutoReconnect.Value = surface.Toggle("Reconnect Automatically", Settings.AutoReconnect.Value);
            surface.Hint(Settings.AutoReconnect);
            surface.Button("Test Connection", () => pending = () =>
            {
                if (Settings.Enabled.Value) ObsController.Reconnect();
                else Settings.Enabled.Value = true;
            });
            surface.Hint("Connect now and show what happens above.");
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
