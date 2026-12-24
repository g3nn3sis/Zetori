// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Voice.Unity;
using UnityEngine;
using Zetori.Base;
using Zetori.Mic.Ducking;
using Zetori.Shared.Assets;

namespace Zetori.AutoRef.Speech
{
    internal sealed class Dictation
    {
        internal const int MaxDraftLength = 200;
        private const int MaxSeconds = 20;
        private const float EndSlackSeconds = 1f;
        private const string CaptureLogKey = "dictation-capture";
        private const string ListeningStatus = "Listening. Press Stop when you're done.";
        private const string TranscribingStatus = "Turning speech into text...";
        private const string NothingHeard = "Didn't catch that. Try again.";
        private const string NoMicrophone = "No microphone could be opened.";
        private const string CannotMute = "Your voice couldn't be muted, so nothing was recorded.";
        private const string MuteLost = "Stopped listening: your voice could no longer be muted.";
        private const string MicrophoneStopped = "The microphone stopped. Try again.";
        private const string NoRecognizer = "Windows has no English speech recognizer installed.";
        private const string TranscriptionFailed = "Turning speech into text failed. Try again.";

        private static Dictation? recording;

        private readonly Func<bool> allowed;
        private AudioClip? capture;
        private string? device;
        private float listenUntil;
        private Task<(bool HasRecognizer, string Text)?>? transcription;
        private string problem = string.Empty;

        internal Dictation(Func<bool> allowed) => this.allowed = allowed;

        internal string Draft { get; set; } = string.Empty;

        internal bool IsListening => capture != null;

        internal bool IsTranscribing => transcription != null;

        internal bool CanListen => recording == null && transcription == null;

        internal string Status
        {
            get
            {
                if (IsListening) return ListeningStatus;
                return IsTranscribing ? TranscribingStatus : problem;
            }
        }

        internal void Toggle()
        {
            if (IsListening) FinishListening();
            else if (CanListen) StartListening();
        }

        internal void ClearProblem() => problem = string.Empty;

        internal void Tick()
        {
            if (capture != null) Listen();
            if (transcription != null && transcription.IsCompleted) FinishTranscription(transcription);
        }

        internal void Abandon()
        {
            if (capture != null) CancelListening(string.Empty);
            transcription = null;
        }

        private void Listen()
        {
            if (!allowed())
            {
                CancelListening(string.Empty);
                return;
            }
            if (!RefereeVoice.MutedForListening)
            {
                CancelListening(MuteLost);
                return;
            }
            bool microphoneRecording = Microphone.IsRecording(device);
            if (!microphoneRecording && Time.unscaledTime < listenUntil - EndSlackSeconds) CancelListening(MicrophoneStopped);
            else if (!microphoneRecording || Time.unscaledTime >= listenUntil) FinishListening();
        }

        private void StartListening()
        {
            problem = string.Empty;
            if (Microphone.devices.Length == 0)
            {
                problem = NoMicrophone;
                return;
            }
            if (!RefereeVoice.MuteForListening())
            {
                problem = CannotMute;
                return;
            }
            capture = OpenMicrophone();
            if (capture == null)
            {
                RefereeVoice.ReleaseListeningMute();
                problem = NoMicrophone;
                return;
            }
            recording = this;
            listenUntil = Time.unscaledTime + MaxSeconds;
        }

        private AudioClip? OpenMicrophone()
        {
            try
            {
                device = RecorderDevice();
                Ducker.ReleaseMicrophone();
                AudioClip? clip = Microphone.Start(device, false, MaxSeconds, VoiceResampler.OutputRate);
                if (clip == null) Log.WarningOnce(CaptureLogKey, "The microphone could not be opened to listen.");
                return clip;
            }
            catch (Exception e)
            {
                Log.ExceptionOnce(CaptureLogKey, e, "Opening the microphone to listen failed");
                return null;
            }
        }

        private static string? RecorderDevice()
        {
            Recorder? recorder = GorillaTagger.Instance != null ? GorillaTagger.Instance.myRecorder : null;
            if (recorder == null) return null;
            string name = recorder.MicrophoneDevice.Name;
            return Array.IndexOf(Microphone.devices, name) >= 0 ? name : null;
        }

        private void FinishListening()
        {
            AudioClip clip = capture!;
            int frames = Microphone.IsRecording(device) ? Microphone.GetPosition(device) : clip.samples;
            EndCapture();
            if (frames <= 0) problem = NothingHeard;
            else if (Recorded(clip, frames) is { } samples) transcription = SpeechTranscriber.Transcribe(samples, clip.frequency, clip.channels);
            else problem = TranscriptionFailed;
            UnityEngine.Object.Destroy(clip);
        }

        private static float[]? Recorded(AudioClip clip, int frames)
        {
            try
            {
                var samples = new float[frames * clip.channels];
                if (AudioClipSamples.TryRead(clip, samples)) return samples;
                Log.WarningOnce(CaptureLogKey, "What the microphone recorded could not be read.");
            }
            catch (Exception e) { Log.ExceptionOnce(CaptureLogKey, e, "Reading what the microphone recorded failed"); }
            return null;
        }

        private void CancelListening(string reason)
        {
            AudioClip clip = capture!;
            EndCapture();
            UnityEngine.Object.Destroy(clip);
            problem = reason;
        }

        private void EndCapture()
        {
            Microphone.End(device);
            capture = null;
            recording = null;
            RefereeVoice.ReleaseListeningMute();
        }

        private void FinishTranscription(Task<(bool HasRecognizer, string Text)?> finished)
        {
            transcription = null;
            (bool HasRecognizer, string Text)? result = finished.Status == TaskStatus.RanToCompletion ? finished.Result : null;
            if (result is not { } heard) problem = TranscriptionFailed;
            else if (!heard.HasRecognizer) problem = NoRecognizer;
            else if (heard.Text.Length == 0) problem = NothingHeard;
            else Draft = heard.Text.Length > MaxDraftLength ? heard.Text.Substring(0, MaxDraftLength) : heard.Text;
        }
    }
}
