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
        private readonly Dictionary<ObsTrigger, (ObsTrigger Trigger, string CameraMode)> latest =
            new Dictionary<ObsTrigger, (ObsTrigger, string)>();
        private readonly (ObsTrigger Trigger, string CameraMode)?[] waiting = new (ObsTrigger, string)?[Enum.GetValues(typeof(ObsTrigger)).Length];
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
                EmitWaiting(now, actions);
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
            ObsTrigger subject = SubjectOf(trigger);
            waiting[(int)subject] = null;
            if (!rules.TryGetValue(key, out ObsAction action)) return;
            if (!CoolingDown(key, now)) Emit(subject, key, action, now, actions);
            else if (!latest[subject].Equals(key)) waiting[(int)subject] = key;
        }

        private void EmitWaiting(double now, ICollection<ObsAction> actions)
        {
            for (int i = 0; i < waiting.Length; i++)
            {
                if (waiting[i] is not { } key || CoolingDown(key, now)) continue;
                waiting[i] = null;
                if (rules.TryGetValue(key, out ObsAction action)) Emit((ObsTrigger)i, key, action, now, actions);
            }
        }

        private void Emit(ObsTrigger subject, (ObsTrigger Trigger, string CameraMode) key, ObsAction action, double now,
            ICollection<ObsAction> actions)
        {
            emitted[key] = now;
            latest[subject] = key;
            actions.Add(action);
        }

        private bool CoolingDown((ObsTrigger Trigger, string CameraMode) key, double now) =>
            emitted.TryGetValue(key, out double last) && now - last < CooldownSeconds;

        private static ObsTrigger SubjectOf(ObsTrigger trigger) => trigger switch
        {
            ObsTrigger.ReplayClosed => ObsTrigger.ReplayOpened,
            ObsTrigger.MatchEnded => ObsTrigger.MatchStarted,
            ObsTrigger.RecordingStopped => ObsTrigger.RecordingStarted,
            _ => trigger
        };
    }
}
