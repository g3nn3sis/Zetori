// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base;
using Zetori.Shared.Audio;
using Photon.Voice.Unity;
using UnityEngine;

namespace Zetori.Player.Voice
{
    internal sealed class MicrophoneDeviceWatcher : ObjectComponent
    {
        private const float PollInterval = 1f;

        private float nextPollTime;
        private string? knownDeviceId;
        private bool restartPending;
        private bool readOnMainThread;
        private Task<string?>? pendingRead;

        internal void Update()
        {
            if (pendingRead != null)
            {
                if (pendingRead.IsCompleted) FinishBackgroundRead(pendingRead);
                return;
            }
            if (Time.unscaledTime < nextPollTime) return;
            nextPollTime = Time.unscaledTime + PollInterval;
            if (readOnMainThread) ReadOnMainThread();
            else pendingRead = Task.Run(AudioEndpoint.CaptureId);
        }

        private void FinishBackgroundRead(Task<string?> read)
        {
            pendingRead = null;
            if (read.IsFaulted)
            {
                Log.Info($"Reading the default microphone in the background failed ({read.Exception?.GetBaseException().Message}); reading it on the main thread instead.");
                readOnMainThread = true;
                ReadOnMainThread();
                return;
            }
            Observe(read.Result);
        }

        private void ReadOnMainThread()
        {
            string? deviceId;
            try { deviceId = AudioEndpoint.CaptureId(); }
            catch (Exception e)
            {
                Log.Exception(e, "Reading the default microphone failed");
                enabled = false;
                return;
            }
            Observe(deviceId);
        }

        private void Observe(string? deviceId)
        {
            if (deviceId != knownDeviceId)
            {
                if (knownDeviceId != null) restartPending = true;
                knownDeviceId = deviceId;
            }
            if (restartPending) TryRestartRecorder();
        }

        private void TryRestartRecorder()
        {
            Recorder? recorder = GorillaTagger.Instance != null ? GorillaTagger.Instance.myRecorder : null;
            if (recorder == null) return;
            restartPending = false;
            if (!recorder.IsRecording) return;
            try
            {
                recorder.RestartRecording(true);
                Log.Info("Default microphone changed; voice recording restarted.");
            }
            catch (Exception e) { Log.Exception(e, "Restarting voice recording failed"); }
        }
    }
}
