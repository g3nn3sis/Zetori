// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

namespace Zetori.Obs
{
    internal sealed class ObsAutomation
    {
        internal const double CooldownSeconds = 2;

        private readonly Dictionary<(ObsTrigger Trigger, string CameraMode), ObsAction> rules =
            new Dictionary<(ObsTrigger, string), ObsAction>();
        private readonly Dictionary<(ObsTrigger Trigger, string CameraMode), double> emitted =
            new Dictionary<(ObsTrigger, string), double>();
        private bool sampled;
        private bool replayWasOpen;
        private bool matchWasRunning;
        private bool wasRecording;
        private string lastCameraMode = string.Empty;

        internal void SetRule(ObsTrigger trigger, ObsAction action, string cameraMode = "")
        {
            var key = (trigger, trigger == ObsTrigger.CameraModeChanged ? cameraMode : string.Empty);
            if (action.Kind == ObsActionKind.None) rules.Remove(key);
            else rules[key] = action;
        }

        internal void Tick(bool replayOpen, bool matchRunning, string cameraMode, bool replayRecording, double now,
            ICollection<ObsAction> actions)
        {
            if (sampled)
            {
                if (replayOpen != replayWasOpen)
                    Fire(replayOpen ? ObsTrigger.ReplayOpened : ObsTrigger.ReplayClosed, string.Empty, now, actions);
                if (matchRunning != matchWasRunning)
                    Fire(matchRunning ? ObsTrigger.MatchStarted : ObsTrigger.MatchEnded, string.Empty, now, actions);
                if (!string.Equals(cameraMode, lastCameraMode, StringComparison.Ordinal))
                    Fire(ObsTrigger.CameraModeChanged, cameraMode, now, actions);
                if (replayRecording != wasRecording)
                    Fire(replayRecording ? ObsTrigger.RecordingStarted : ObsTrigger.RecordingStopped, string.Empty, now, actions);
            }
            sampled = true;
            replayWasOpen = replayOpen;
            matchWasRunning = matchRunning;
            lastCameraMode = cameraMode;
            wasRecording = replayRecording;
        }

        private void Fire(ObsTrigger trigger, string cameraMode, double now, ICollection<ObsAction> actions)
        {
            var key = (trigger, cameraMode);
            if (!rules.TryGetValue(key, out ObsAction action)) return;
            if (emitted.TryGetValue(key, out double last) && now - last < CooldownSeconds) return;
            emitted[key] = now;
            actions.Add(action);
        }
    }
}
