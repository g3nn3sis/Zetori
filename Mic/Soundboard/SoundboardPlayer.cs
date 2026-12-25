// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Networking;
using Zetori.AutoRef.Speech;
using Zetori.Base;
using Zetori.Shared.Assets;

namespace Zetori.Mic.Soundboard
{
    internal sealed class SoundboardPlayer : ObjectComponent
    {
        private static SoundboardPlayer? instance;

        private Task<(float[] Mono, int SampleRate)>? decoding;
        private UnityWebRequest? request;
        private string loadingFile = string.Empty;
        private string loadingSound = string.Empty;
        private string playingSound = string.Empty;
        private string problem = string.Empty;

        internal static bool IsBusy => instance != null && (instance.Loading || MicOutput.IsPlaying(MicLane.Sound));

        internal static string Playing => instance != null ? instance.playingSound : string.Empty;

        private bool Loading => decoding != null || request != null;

        internal static string Status
        {
            get
            {
                if (instance == null) return string.Empty;
                if (instance.Loading) return $"Loading '{instance.loadingSound}'...";
                if (instance.problem.Length > 0) return instance.problem;
                return MicOutput.IsPlaying(MicLane.Sound) ? $"Playing '{instance.playingSound}'." : string.Empty;
            }
        }

        internal static void Play(string file)
        {
            if (instance != null) instance.Load(file);
        }

        internal static void Stop()
        {
            if (instance != null)
            {
                instance.CancelLoad();
                instance.problem = string.Empty;
            }
            MicOutput.Stop(MicLane.Sound);
        }

        protected override void Awake()
        {
            instance = this;
            base.Awake();
            SoundLibrary.EnsureFolder();
        }

        internal void Update()
        {
            if (decoding is { IsCompleted: true } decoded) Finish(decoded);
            else if (request != null && request.isDone) Finish(request);
        }

        private void Load(string file)
        {
            CancelLoad();
            problem = string.Empty;
            loadingFile = file;
            loadingSound = SoundLibrary.NameOf(file);
            string path = SoundLibrary.PathOf(file);
            if (SoundDecoder.Reads(path)) decoding = SoundDecoder.Start(path);
            else Request(file);
        }

        private void Request(string file)
        {
            try
            {
                request = UnityWebRequestMultimedia.GetAudioClip(SoundFileUrl.Of(SoundLibrary.PathOf(file)), TypeOf(file));
                request.SendWebRequest();
            }
            catch (Exception e)
            {
                CancelLoad();
                Fail(e);
            }
        }

        private void Finish(Task<(float[] Mono, int SampleRate)> decoded)
        {
            decoding = null;
            if (decoded.IsFaulted || decoded.Result.Mono.Length == 0)
            {
                string reason = decoded.Exception?.GetBaseException().Message ?? "no audio found";
                Log.Info($"Reading the sound '{loadingSound}' in the background failed ({reason}); loading it on the main thread instead.");
                Request(loadingFile);
                return;
            }
            try { Send(decoded.Result.Mono, decoded.Result.SampleRate); }
            catch (Exception e) { Fail(e); }
        }

        private void Finish(UnityWebRequest finished)
        {
            request = null;
            AudioClip? clip = null;
            try
            {
                if (finished.result != UnityWebRequest.Result.Success)
                {
                    Fail(finished.error);
                    return;
                }
                clip = DownloadHandlerAudioClip.GetContent(finished);
                PlayClip(clip);
            }
            catch (Exception e) { Fail(e); }
            finally
            {
                finished.Dispose();
                if (clip != null) Destroy(clip);
            }
        }

        private void PlayClip(AudioClip clip)
        {
            var samples = new float[clip.samples * clip.channels];
            if (samples.Length == 0 || !AudioClipSamples.TryRead(clip, samples))
            {
                Fail("The file has no audio that can be read.");
                return;
            }
            Send(SoundDecoder.ToMono(samples, clip.channels), clip.frequency);
        }

        private void Send(float[] mono, int sampleRate)
        {
            if (MicOutput.TryPlay(MicLane.Sound, mono, sampleRate)) playingSound = loadingSound;
            else if (RefereeVoice.HasPriority) problem = "AutoRef was speaking, try again.";
        }

        private static AudioType TypeOf(string file) => Path.GetExtension(file).ToLowerInvariant() switch
        {
            ".wav" => AudioType.WAV,
            ".mp3" => AudioType.MPEG,
            _ => AudioType.OGGVORBIS
        };

        private void Fail(string reason)
        {
            ShowFailure();
            Log.Warning($"Loading the sound '{loadingSound}' failed: {reason}");
        }

        private void Fail(Exception e)
        {
            ShowFailure();
            Log.Exception(e, $"Loading the sound '{loadingSound}' failed");
        }

        private void ShowFailure() => problem = $"Couldn't load '{loadingSound}'.";

        private void CancelLoad()
        {
            decoding = null;
            if (request == null) return;
            UnityWebRequest pending = request;
            request = null;
            pending.Abort();
            pending.Dispose();
        }

        protected override void OnDestroy()
        {
            CancelLoad();
            instance = null;
            base.OnDestroy();
        }
    }
}
