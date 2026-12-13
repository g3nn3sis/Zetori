// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef.Rules;
using Zetori.AutoRef.Speech;
using Zetori.Base;
using Zetori.Base.Config;

namespace Zetori.Mic.TextToSpeech
{
    internal sealed class TypedSpeech : ObjectComponent
    {
        private const float FullVolume = 1f;
        private const float PauseSeconds = 0.4f;
        private const string PreparingStatus = "Preparing the voice...";
        private const string SpeakingStatus = "Speaking...";
        private const string FailedStatus = "Windows couldn't speak that.";
        private const string InterruptedStatus = "AutoRef was speaking, try again.";

        private static TypedSpeech? instance;

        private readonly SpeechRenderer renderer = new SpeechRenderer();
        private Task<RenderedLine?>? rendering;
        private string problem = string.Empty;

        internal static Dictation Line { get; } = new Dictation(() => true);

        internal static bool IsBusy => instance != null && (instance.rendering != null || MicOutput.IsPlaying(MicLane.Speech));

        internal static string Status
        {
            get
            {
                if (instance == null) return string.Empty;
                if (instance.rendering != null) return PreparingStatus;
                if (instance.problem.Length > 0) return instance.problem;
                return MicOutput.IsPlaying(MicLane.Speech) ? SpeakingStatus : string.Empty;
            }
        }

        private static VoiceStyle Style => new VoiceStyle(
            CasterConfig.SpeechVoice.Value, CasterConfig.SpeechRate.Value, CasterConfig.SpeechPitch.Value, CasterConfig.SpeechEffect.Value);

        internal static void Say()
        {
            if (instance == null || string.IsNullOrWhiteSpace(Line.Draft)) return;
            instance.problem = string.Empty;
            Line.ClearProblem();
            instance.rendering = instance.renderer.Render(Line.Draft.Trim(), Style);
        }

        internal static void Talk()
        {
            if (!Line.CanListen) return;
            StopSpeaking();
            Line.Toggle();
        }

        internal static void Stop()
        {
            if (Line.IsListening) Line.Toggle();
            else StopSpeaking();
        }

        private static void StopSpeaking()
        {
            if (instance != null)
            {
                instance.rendering = null;
                instance.problem = string.Empty;
            }
            MicOutput.Stop(MicLane.Speech);
        }

        protected override void Awake()
        {
            instance = this;
            base.Awake();
        }

        internal void Update()
        {
            Line.Tick();
            if (rendering != null && rendering.IsCompleted) Finish(rendering);
        }

        private void Finish(Task<RenderedLine?> finished)
        {
            rendering = null;
            RenderedLine? rendered = finished.Status == TaskStatus.RanToCompletion ? finished.Result : null;
            if (rendered == null)
            {
                problem = FailedStatus;
                return;
            }
            float[] mono = VoiceResampler.ToMono(rendered.Samples, rendered.SampleRate, rendered.Channels, FullVolume);
            Array.Resize(ref mono, mono.Length + (int)(VoiceResampler.OutputRate * PauseSeconds));
            if (!MicOutput.TryPlay(MicLane.Speech, mono, VoiceResampler.OutputRate) && RefereeVoice.HasPriority) problem = InterruptedStatus;
        }

        protected override void OnDestroy()
        {
            Line.Abandon();
            rendering = null;
            instance = null;
            base.OnDestroy();
        }
    }
}
