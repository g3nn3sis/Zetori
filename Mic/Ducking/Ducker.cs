// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Voice.Unity;
using UnityEngine;
using Zetori.AutoRef.Speech;
using Zetori.Base;
using Zetori.Base.Config;

namespace Zetori.Mic.Ducking
{
    internal sealed class Ducker : ObjectComponent
    {
        private const float TestSeconds = 2f;
        private const float FrameMemory = 0.06f;
        private const float DeviceRefreshSeconds = 3f;

        private static Ducker? instance;

        private readonly DuckingEnvelope envelope = new DuckingEnvelope();
        private readonly DeviceLevel capture = new DeviceLevel();
        private float gain = 1f;
        private float level;
        private float testUntil;
        private float voiceChatPeak;
        private float voiceChatAt;
        private string firstDevice = string.Empty;
        private float firstDeviceAt;

        private static DuckingSettings Settings => CasterConfig.Ducking;

        internal static float SoundboardGain => instance != null && Settings.Soundboard.Value ? instance.gain : 1f;

        internal static float ReplayGain => instance != null && Settings.Replay.Value ? instance.gain : 1f;

        internal static float Level => instance != null ? instance.level : 0f;

        internal static bool Ducking => instance != null && instance.envelope.Speaking;

        internal static void Test()
        {
            if (instance != null) instance.testUntil = Time.unscaledTime + TestSeconds;
        }

        internal static void ReleaseMicrophone()
        {
            if (instance != null) instance.capture.Stop();
        }

        protected override void Awake()
        {
            instance = this;
            base.Awake();
        }

        internal void Update()
        {
            if (CasterConfig.KeyPressed(Settings.ToggleKey)) Settings.Enabled.Value = !Settings.Enabled.Value;
            if (!Settings.Enabled.Value)
            {
                Restore();
                return;
            }
            try
            {
                level = Time.unscaledTime < testUntil ? 1f : Listen();
                gain = envelope.Step(level, Settings.Profile, Time.unscaledDeltaTime);
            }
            catch (Exception e)
            {
                Log.ExceptionOnce("ducking", e, "Listening for your voice failed");
                Restore();
            }
        }

        private float Listen()
        {
            float voiceChat = VoiceChatPeak();
            string name = Settings.Device.Value;
            if (RefereeVoice.Listening) return voiceChat;
            if (name.Length > 0 && !GameRecords(name)) return capture.ReadPeak(name);
            capture.Stop();
            return voiceChat;
        }

        private float VoiceChatPeak()
        {
            float heard = MicOutput.TakeInputPeak();
            if (heard > 0f)
            {
                voiceChatPeak = heard;
                voiceChatAt = Time.unscaledTime;
            }
            return Time.unscaledTime - voiceChatAt < FrameMemory ? voiceChatPeak : 0f;
        }

        private bool GameRecords(string name)
        {
            Recorder? recorder = GorillaTagger.Instance != null ? GorillaTagger.Instance.myRecorder : null;
            if (recorder == null || recorder.MicrophoneType != Recorder.MicType.Unity) return false;
            return recorder.MicrophoneDevice.IsDefault ? name == FirstDevice() : recorder.MicrophoneDevice.Name == name;
        }

        private string FirstDevice()
        {
            if (Time.unscaledTime < firstDeviceAt) return firstDevice;
            firstDeviceAt = Time.unscaledTime + DeviceRefreshSeconds;
            string[] devices = Microphone.devices;
            return firstDevice = devices.Length > 0 ? devices[0] : string.Empty;
        }

        private void Restore()
        {
            envelope.Reset();
            capture.Stop();
            gain = 1f;
            level = 0f;
            testUntil = 0f;
        }

        protected override void OnShutdown() => Restore();

        protected override void OnDestroy()
        {
            instance = null;
            base.OnDestroy();
        }
    }
}
