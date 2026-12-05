// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Voice.Unity;
using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Player;

namespace Zetori.AutoRef.Speech
{
    internal sealed class RefereeVoice : ObjectComponent
    {
        private const int CacheLimit = 64;
        private const float Tail = 0.3f;
        private const string ClipName = "AutoRef Call";
        private const string RecorderLogKey = "autoref-recorder";
        private const string RestoreLogKey = "autoref-recorder-restore";
        private const string PlaybackLogKey = "autoref-playback";

        private static readonly Queue<string> lines = new Queue<string>();
        private static readonly Queue<string> preparing = new Queue<string>();
        private static bool busy;

        private readonly SpeechRenderer renderer = new SpeechRenderer();
        private readonly Dictionary<(string Text, int Rate), RenderedLine> cache = new Dictionary<(string Text, int Rate), RenderedLine>();
        private readonly Queue<(string Text, int Rate)> cacheOrder = new Queue<(string Text, int Rate)>();
        private readonly Dictionary<(string Text, int Rate), Task<RenderedLine?>> prepared = new Dictionary<(string Text, int Rate), Task<RenderedLine?>>();
        private Task<RenderedLine?>? pendingRender;
        private (string Text, int Rate) pendingKey;
        private AudioClip? playingClip;
        private AudioSource? fallbackSource;
        private (Recorder Recorder, Recorder.InputSourceType SourceType, AudioClip? AudioClip, bool LoopAudioClip)? savedRecorder;
        private bool lineActive;
        private float lineEndsAt;

        internal static bool Speaking => busy || lines.Count > 0;

        internal static void Say(string line)
        {
            if (!CasterConfig.AutoRefSpeech.Value || string.IsNullOrWhiteSpace(line)) return;
            lines.Enqueue(line);
        }

        internal static void Prepare(string line)
        {
            if (!CasterConfig.AutoRefSpeech.Value || string.IsNullOrWhiteSpace(line)) return;
            preparing.Enqueue(line);
        }

        internal void Update()
        {
            if (!CasterConfig.AutoRefSpeech.Value)
            {
                lines.Clear();
                preparing.Clear();
            }
            StartPreparing();
            KeepPrepared();
            if (lineActive)
            {
                if (Time.unscaledTime >= lineEndsAt) FinishLine();
                return;
            }
            if (pendingRender != null)
            {
                if (pendingRender.IsCompleted) FinishRender(pendingRender);
                return;
            }
            busy = false;
            if (lines.Count > 0) StartLine(lines.Dequeue());
        }

        private void StartLine(string text)
        {
            var key = (Text: text, Rate: CasterConfig.AutoRefVoiceRate.Value);
            busy = true;
            if (cache.TryGetValue(key, out RenderedLine rendered))
            {
                Play(rendered);
                return;
            }
            pendingKey = key;
            if (prepared.TryGetValue(key, out Task<RenderedLine?> render))
            {
                prepared.Remove(key);
                pendingRender = render;
                return;
            }
            pendingRender = renderer.Render(key.Text, key.Rate);
        }

        private void StartPreparing()
        {
            while (preparing.Count > 0)
            {
                var key = (Text: preparing.Dequeue(), Rate: CasterConfig.AutoRefVoiceRate.Value);
                bool rendering = pendingRender != null && pendingKey.Equals(key);
                if (cache.ContainsKey(key) || prepared.ContainsKey(key) || rendering) continue;
                prepared[key] = renderer.Render(key.Text, key.Rate);
            }
        }

        private void KeepPrepared()
        {
            if (prepared.Count == 0) return;
            foreach (var entry in prepared.Where(pair => pair.Value.IsCompleted).ToList())
            {
                prepared.Remove(entry.Key);
                if (entry.Value.Status == TaskStatus.RanToCompletion && entry.Value.Result is RenderedLine rendered) Remember(entry.Key, rendered);
            }
        }

        private void FinishRender(Task<RenderedLine?> render)
        {
            pendingRender = null;
            RenderedLine? rendered = render.Status == TaskStatus.RanToCompletion ? render.Result : null;
            if (rendered == null)
            {
                busy = false;
                return;
            }
            Remember(pendingKey, rendered);
            Play(rendered);
        }

        private void Remember((string Text, int Rate) key, RenderedLine rendered)
        {
            if (cache.ContainsKey(key)) return;
            while (cache.Count >= CacheLimit) cache.Remove(cacheOrder.Dequeue());
            cache[key] = rendered;
            cacheOrder.Enqueue(key);
        }

        private void Play(RenderedLine rendered)
        {
            AudioClip clip;
            try { clip = BuildClip(rendered); }
            catch (Exception e)
            {
                Log.ExceptionOnce(PlaybackLogKey, e, "Building the AutoRef call's audio failed");
                busy = false;
                return;
            }
            playingClip = clip;
            lineActive = true;
            lineEndsAt = Time.unscaledTime + clip.length + Tail;
            if (!TrySendThroughRecorder(clip)) PlayLocally(clip);
        }

        private static AudioClip BuildClip(RenderedLine rendered)
        {
            float volume = Mathf.Clamp01(CasterConfig.AutoRefVolume.Value);
            float[] samples = rendered.Samples;
            int length = rendered.FrameCount * rendered.Channels;
            int position = 0;
            return AudioClip.Create(
                ClipName, rendered.FrameCount, rendered.Channels, rendered.SampleRate, false,
                data =>
                {
                    int count = Mathf.Clamp(length - position, 0, data.Length);
                    for (int i = 0; i < count; i++) data[i] = samples[position + i] * volume;
                    Array.Clear(data, count, data.Length - count);
                    position += count;
                },
                newPosition => position = newPosition * rendered.Channels);
        }

        private bool TrySendThroughRecorder(AudioClip clip)
        {
            Recorder? recorder = GorillaTagger.Instance != null ? GorillaTagger.Instance.myRecorder : null;
            if (recorder == null)
            {
                Log.WarningOnce(RecorderLogKey, "AutoRef found no voice recorder; its calls play only on this computer.");
                return false;
            }
            try
            {
                savedRecorder = (recorder, recorder.SourceType, recorder.AudioClip, recorder.LoopAudioClip);
                recorder.AudioClip = clip;
                recorder.SourceType = Recorder.InputSourceType.AudioClip;
                recorder.LoopAudioClip = false;
                LocalPlayerManager.ForceOpenMic = true;
                recorder.RestartRecording(true);
                return true;
            }
            catch (Exception e)
            {
                Log.ExceptionOnce(RecorderLogKey, e, "Sending an AutoRef call through the microphone failed; its calls play only on this computer");
                RestoreRecorder();
                return false;
            }
        }

        private void PlayLocally(AudioClip clip)
        {
            try
            {
                AudioSource source = LocalSource();
                source.clip = clip;
                source.Play();
            }
            catch (Exception e) { Log.ExceptionOnce(PlaybackLogKey, e, "Playing the AutoRef call locally failed"); }
        }

        private AudioSource LocalSource()
        {
            if (fallbackSource != null) return fallbackSource;
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            fallbackSource = source;
            return source;
        }

        private void FinishLine()
        {
            RestoreRecorder();
            ReleaseClip();
            lineActive = false;
            busy = false;
        }

        private void RestoreRecorder()
        {
            var saved = savedRecorder;
            savedRecorder = null;
            LocalPlayerManager.ForceOpenMic = false;
            if (saved == null) return;
            var (recorder, sourceType, audioClip, loopAudioClip) = saved.Value;
            if (recorder == null) return;
            try
            {
                recorder.SourceType = sourceType;
                recorder.AudioClip = audioClip;
                recorder.LoopAudioClip = loopAudioClip;
                recorder.RestartRecording(true);
            }
            catch (Exception e) { Log.ExceptionOnce(RestoreLogKey, e, "Giving the microphone back after an AutoRef call failed"); }
        }

        private void ReleaseClip()
        {
            if (fallbackSource != null && fallbackSource.clip == playingClip)
            {
                fallbackSource.Stop();
                fallbackSource.clip = null;
            }
            if (playingClip != null) Destroy(playingClip);
            playingClip = null;
        }

        protected override void OnDestroy()
        {
            FinishLine();
            lines.Clear();
            preparing.Clear();
            base.OnDestroy();
        }
    }
}
