// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using System.Runtime.CompilerServices;
using GorillaNetworking;
using Photon.Pun;
using Photon.Voice;
using Photon.Voice.Unity;
using UnityEngine;
using UnityEngine.XR;
using Zetori.AutoRef.Speech;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Mic.Ducking;
using Zetori.Player.Local;

namespace Zetori.Mic
{
    internal sealed class MicOutput : ObjectComponent
    {
        private const string RefereeNotice = "AutoRef is speaking.";
        private const string ListeningNotice = "Your mic is being recorded for text, so nothing else plays.";
        private const string NoRoomNotice = "You're not in a room, so nobody else will hear it.";
        private const string VoiceChatOffNotice = "The game's voice chat is off, so nobody else will hear it.";
        private const string VoiceChatOn = "TRUE";

        private static readonly MicLane[] Lanes = (MicLane[])Enum.GetValues(typeof(MicLane));
        private static MicOutput? instance;

        private readonly MicMix mix = new MicMix();
        private readonly MicHold hold = new MicHold();
        private readonly ConditionalWeakTable<LocalVoice, MicMixProcessor> attached = new ConditionalWeakTable<LocalVoice, MicMixProcessor>();
        private MicMonitor[] monitors = Array.Empty<MicMonitor>();
        private (Recorder Recorder, bool VoiceDetection)? overridden;
        private bool holdingOpenMic;

        internal static string Notice
        {
            get
            {
                if (RefereeVoice.Speaking) return RefereeNotice;
                if (RefereeVoice.Listening) return ListeningNotice;
                if (!PhotonNetwork.InRoom) return NoRoomNotice;
                GorillaComputer? computer = GorillaComputer.instance;
                return computer != null && computer.voiceChatOn != VoiceChatOn ? VoiceChatOffNotice : string.Empty;
            }
        }

        private static double Now => Time.realtimeSinceStartupAsDouble;

        internal static bool TryPlay(MicLane lane, float[] mono, int sampleRate) => instance != null && instance.Play(lane, mono, sampleRate);

        internal static void Stop(MicLane lane)
        {
            if (instance != null) instance.End(lane);
        }

        internal static bool IsPlaying(MicLane lane) => instance != null && instance.mix.IsPlaying(lane, Now);

        internal static float Progress(MicLane lane) => instance != null ? instance.mix.Progress(lane, Now) : 0f;

        internal static float TakeInputPeak() => instance != null ? instance.mix.TakeInputPeak() : 0f;

        internal static void Attach(Recorder recorder, LocalVoice voice)
        {
            if (instance != null) instance.AttachTo(recorder, voice);
        }

        protected override void Awake()
        {
            monitors = Array.ConvertAll(Lanes, _ => new MicMonitor(gameObject));
            instance = this;
            base.Awake();
        }

        internal void Update()
        {
            Recorder? recorder = FindRecorder();
            if (recorder != null) Hook(recorder);
            if (RefereeVoice.HasPriority) EndAll();
            bool playing = RefreshLanes();
            HoldOpenMic(playing);
            Engage(recorder, playing);
            OverrideVoiceDetection(recorder, playing);
        }

        private bool Play(MicLane lane, float[] mono, int sampleRate)
        {
            if (RefereeVoice.HasPriority || mono.Length == 0 || sampleRate <= 0) return false;
            Recorder? recorder = FindRecorder();
            if (recorder != null) Hook(recorder);
            Engage(recorder, true);
            mix.Play(lane, mono, sampleRate, Volume(lane), Now);
            mix.SetLooping(lane, Loops(lane), Now);
            HoldOpenMic(true);
            monitors[(int)lane].Play(mono, sampleRate, Volume(lane), HearMyself(lane), Loops(lane));
            return true;
        }

        private void End(MicLane lane)
        {
            mix.Stop(lane);
            monitors[(int)lane].Stop();
        }

        private void EndAll()
        {
            foreach (MicLane lane in Lanes) End(lane);
        }

        private bool RefreshLanes()
        {
            bool playing = false;
            foreach (MicLane lane in Lanes)
            {
                if (!mix.IsPlaying(lane, Now))
                {
                    monitors[(int)lane].Stop();
                    continue;
                }
                playing = true;
                mix.SetVolume(lane, Volume(lane));
                mix.SetLooping(lane, Loops(lane), Now);
                monitors[(int)lane].Apply(Volume(lane), HearMyself(lane), Loops(lane));
            }
            return playing;
        }

        private void Hook(Recorder recorder)
        {
            if (!recorder.TryGetComponent(out MicVoiceHook _)) recorder.gameObject.AddComponent<MicVoiceHook>();
            AttachTo(recorder, recorder.Voice);
        }

        private void AttachTo(Recorder recorder, LocalVoice? voice)
        {
            if (voice == null || attached.TryGetValue(voice, out _)) return;
            var processor = new MicMixProcessor(mix, voice.Info, !RefereeVoice.SendsFeed(recorder));
            switch (voice)
            {
                case LocalVoiceFramed<float> floats:
                    floats.AddPreProcessor(processor);
                    break;
                case LocalVoiceFramed<short> shorts:
                    shorts.AddPreProcessor(processor);
                    break;
                default:
                    return;
            }
            attached.Add(voice, processor);
        }

        private void HoldOpenMic(bool open)
        {
            if (holdingOpenMic == open) return;
            holdingOpenMic = open;
            LocalPlayerManager.HoldOpenMic(this, open);
            if (!open) LocalPlayerManager.ApplyMicrophoneMode();
        }

        private void Engage(Recorder? recorder, bool playing)
        {
            hold.Update(playing, recorder != null && recorder.TransmitEnabled, UserMicOpen());
            mix.MutesInput = hold.MutesInput;
        }

        private void OverrideVoiceDetection(Recorder? recorder, bool playing)
        {
            if (!playing || recorder == null)
            {
                RestoreVoiceDetection();
                return;
            }
            if (overridden is { } held && held.Recorder != recorder) RestoreVoiceDetection();
            overridden ??= (recorder, recorder.VoiceDetection);
            recorder.VoiceDetection = false;
        }

        private void RestoreVoiceDetection()
        {
            if (overridden is not { } held) return;
            overridden = null;
            if (held.Recorder != null) held.Recorder.VoiceDetection = held.VoiceDetection;
        }

        private static Recorder? FindRecorder() => GorillaTagger.Instance != null ? GorillaTagger.Instance.myRecorder : null;

        private static bool UserMicOpen() => LocalPlayerManager.UserOpensMic || ControllerTalkPressed();

        private static bool ControllerTalkPressed() =>
            ControllerInputPoller.instance != null
            && (ControllerInputPoller.PrimaryButtonPress(XRNode.LeftHand) || ControllerInputPoller.SecondaryButtonPress(XRNode.LeftHand)
                || ControllerInputPoller.PrimaryButtonPress(XRNode.RightHand) || ControllerInputPoller.SecondaryButtonPress(XRNode.RightHand));

        private static float Volume(MicLane lane) =>
            lane == MicLane.Speech ? CasterConfig.SpeechVolume.Value : CasterConfig.SoundboardVolume.Value * Ducker.SoundboardGain;

        private static bool HearMyself(MicLane lane) => lane == MicLane.Speech ? CasterConfig.SpeechHearMyself.Value : CasterConfig.SoundboardHearMyself.Value;

        private static bool Loops(MicLane lane) => lane == MicLane.Speech ? CasterConfig.SpeechLoop.Value : CasterConfig.SoundboardLoop.Value;

        protected override void OnDestroy()
        {
            EndAll();
            mix.MutesInput = false;
            HoldOpenMic(false);
            RestoreVoiceDetection();
            instance = null;
            base.OnDestroy();
        }
    }
}
