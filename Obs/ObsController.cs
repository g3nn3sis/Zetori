// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.AutoRef;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.Replay;
using Zetori.Replay.Export;
using Zetori.UI.Toasts;

namespace Zetori.Obs
{
    internal sealed class ObsController : ObjectComponent
    {
        private const float ReconnectDelaySeconds = 1f;
        private const float RefreshSeconds = 1f;

        private static readonly string[] cameraModes = Enum.GetNames(typeof(CameraMode));
        private static ObsController? instance;

        private readonly ObsAutomation automation = new ObsAutomation();
        private readonly List<ObsAction> actions = new List<ObsAction>();
        private readonly List<Task<ObsResponse>> pending = new List<Task<ObsResponse>>();
        private ObsCredentialStore credentials = null!;
        private ObsSession? session;
        private Task? refresh;
        private string confirmed = string.Empty;
        private bool hasPassword;
        private bool rulesStale = true;
        private float reconnectAt;
        private float nextRefresh;

        private static ObsSettings Settings => CasterConfig.Obs;

        private static string Folder => Path.Combine(DataFolders.Root, "Obs");
        private static string PasswordPath => Path.Combine(Folder, "Password.bin");
        private static string RemotePath => Path.Combine(Folder, "Remote.txt");

        internal static ObsConnectionState State => instance?.session?.State ?? ObsConnectionState.Stopped;

        internal static string? LastError => instance?.session?.LastError;

        internal static ObsStatus? Status => instance?.session is { State: ObsConnectionState.Connected } connected ? connected.Status : null;

        internal static bool HasPassword => instance != null && instance.hasPassword;

        internal static ObsEndpoint? Endpoint => ObsEndpoint.Create(Settings.Host.Value.Trim(), Settings.Port.Value);

        internal static bool NeedsConfirmation => instance != null && Endpoint is { } endpoint && !ObsRemote.Allows(endpoint, instance.confirmed);

        internal static void ConfirmRemote()
        {
            if (instance == null || Endpoint is not { } endpoint) return;
            instance.confirmed = endpoint.ToString();
            instance.Persist(() => ObsRemote.Save(RemotePath, endpoint));
            instance.Restart();
        }

        internal static void SetPassword(string password)
        {
            if (instance == null) return;
            instance.Persist(() =>
            {
                instance.credentials.Save(password);
                instance.hasPassword = password.Length > 0;
            });
            instance.Restart();
        }

        internal static void Reconnect() => instance?.Restart();

        internal static void Perform(Func<ObsSession, Task<ObsResponse>> request)
        {
            if (instance?.session is { } current) instance.pending.Add(request(current));
        }

        protected override void Awake()
        {
            base.Awake();
            instance = this;
            credentials = new ObsCredentialStore(PasswordPath);
            Persist(() =>
            {
                confirmed = ObsRemote.Load(RemotePath);
                hasPassword = File.Exists(PasswordPath);
            });
            WatchSetting(Settings.Enabled, Restart);
            WatchSetting(Settings.Host, RestartSoon);
            WatchSetting(Settings.Port, RestartSoon);
            WatchSetting(Settings.AutoReconnect, RestartSoon);
            for (int i = 0; i < ObsSettings.Triggers.Length; i++)
            {
                WatchSetting(Settings.Action(i), ForgetRules);
                WatchSetting(Settings.Scene(i), ForgetRules);
            }
            foreach (CameraMode mode in Enum.GetValues(typeof(CameraMode))) WatchSetting(Settings.CameraScene(mode), ForgetRules);
            Restart();
        }

        internal void Update()
        {
            if (reconnectAt > 0f && Time.unscaledTime >= reconnectAt) Connect();
            if (session != null)
            {
                Drain(session);
                Refresh(session);
            }
            Automate();
            Report();
        }

        protected override void OnShutdown()
        {
            session?.Dispose();
            session = null;
        }

        private void Restart()
        {
            reconnectAt = 0f;
            Connect();
        }

        private void RestartSoon() => reconnectAt = Time.unscaledTime + ReconnectDelaySeconds;

        private void ForgetRules() => rulesStale = true;

        private void Connect()
        {
            reconnectAt = 0f;
            session?.Dispose();
            session = null;
            refresh = null;
            if (!Settings.Enabled.Value || Endpoint is not { } endpoint) return;
            ObsCredentialStore store = credentials;
            session = new ObsSession(
                endpoint, () => store.TryLoad(out string password) ? password : null,
                Settings.AutoReconnect.Value, ObsRemote.Allows(endpoint, confirmed));
            session.Start();
        }

        private void Drain(ObsSession current)
        {
            while (current.DequeueEvent() is { } received)
                if (received.Type == ObsEventType.ReplayBufferSaved)
                    Toast.Show(ToastTopic.Recording, "OBS saved the replay buffer", ToastKind.Success);
        }

        private void Refresh(ObsSession current)
        {
            if (current.State != ObsConnectionState.Connected || Time.unscaledTime < nextRefresh || refresh is { IsCompleted: false }) return;
            nextRefresh = Time.unscaledTime + RefreshSeconds;
            refresh = current.RefreshAsync();
        }

        private void Automate()
        {
            if (rulesStale) ApplyRules();
            actions.Clear();
            automation.Tick(
                ReplaySession.IsReplaying, AutoRefController.IsRunning, cameraModes[(int)CameraManager.ActiveMode],
                ReplaySession.IsRecording, Time.unscaledTimeAsDouble, actions);
            if (!Settings.Automation.Value || RenderService.Running || session is not { State: ObsConnectionState.Connected } connected) return;
            for (int i = 0; i < actions.Count; i++) pending.Add(connected.PerformAsync(actions[i]));
        }

        private void ApplyRules()
        {
            rulesStale = false;
            for (int i = 0; i < ObsSettings.Triggers.Length; i++)
            {
                ObsAction action = Settings.Action(i).Value switch
                {
                    ObsActionKind.StartRecord => ObsAction.StartRecord,
                    ObsActionKind.StopRecord => ObsAction.StopRecord,
                    ObsActionKind.SaveReplayBuffer => ObsAction.SaveReplayBuffer,
                    ObsActionKind.SwitchScene => ObsAction.SwitchScene(Settings.Scene(i).Value),
                    _ => ObsAction.None
                };
                automation.SetRule(ObsSettings.Triggers[i], action);
            }
            foreach (CameraMode mode in Enum.GetValues(typeof(CameraMode)))
                automation.SetRule(ObsTrigger.CameraModeChanged, ObsAction.SwitchScene(Settings.CameraScene(mode).Value), cameraModes[(int)mode]);
        }

        private void Report()
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                Task<ObsResponse> request = pending[i];
                if (!request.IsCompleted) continue;
                pending.RemoveAt(i);
                if (request.Status != TaskStatus.RanToCompletion)
                {
                    Log.Warning($"An OBS request failed: {request.Exception?.GetBaseException().Message ?? "cancelled"}");
                    continue;
                }
                ObsResponse response = request.Result;
                if (!response.Succeeded)
                    Toast.Show(ToastTopic.Recording, $"OBS: {response.RequestType} failed. {response.Comment ?? response.Outcome.ToString()}", ToastKind.Warning);
            }
        }

        private void Persist(Action change)
        {
            try { change(); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException or System.Security.Cryptography.CryptographicException)
            {
                Log.Exception(e, "Saving the OBS connection details failed");
            }
        }
    }
}
