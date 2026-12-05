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

        private static readonly Queue<string> calls = new Queue<string>();
        private static readonly List<(string Text, bool Directing)> lines = new List<(string Text, bool Directing)>();
        private static readonly Queue<string> preparing = new Queue<string>();
        private static readonly HashSet<string> pinned = new HashSet<string>(StringComparer.Ordinal);
        private static bool busy;
        private static bool stopRequested;

        private readonly SpeechRenderer renderer = new SpeechRenderer();
        private readonly Dictionary<(string Text, int Rate), RenderedLine> cache = new Dictionary<(string Text, int Rate), RenderedLine>();
        private readonly List<(string Text, int Rate)> cacheOrder = new List<(string Text, int Rate)>();
        private Task<RenderedLine?>? pendingRender;
        private (string Text, int Rate) pendingKey;
        private Task<RenderedLine?>? preparingRender;
        private (string Text, int Rate) preparingKey;
        private AudioClip? playingClip;
        private AudioSource? fallbackSource;
        private (Recorder Recorder, Recorder.InputSourceType SourceType, AudioClip? AudioClip, bool LoopAudioClip)? savedRecorder;
        private bool lineActive;
        private float lineEndsAt;

        internal static bool Speaking => busy || calls.Count > 0 || lines.Count > 0;

        internal static void Say(string line)
        {
            if (Accepts(line)) lines.Add((line, false));
        }

        internal static void Direct(string line)
        {
            if (Accepts(line) && !lines.Any(queued => queued.Text == line)) lines.Add((line, true));
        }

        internal static void Call(string line)
        {
            if (!Accepts(line)) return;
            lines.RemoveAll(queued => queued.Directing);
            calls.Enqueue(line);
        }

        internal static void Withdraw(string line) => lines.RemoveAll(queued => queued.Directing && queued.Text == line);

        internal static void Prepare(string line)
        {
            if (!Accepts(line)) return;
            pinned.Add(line);
            preparing.Enqueue(line);
        }

        internal static void Unpin() => pinned.Clear();

        internal static void Clear()
        {
            ForgetQueued();
            stopRequested = true;
        }

        private static bool Accepts(string line) => CasterConfig.AutoRefSpeech.Value && !string.IsNullOrWhiteSpace(line);

        private static void ForgetQueued()
        {
            calls.Clear();
            lines.Clear();
            preparing.Clear();
        }

        private static string NextLine()
        {
            if (calls.Count > 0) return calls.Dequeue();
            string text = lines[0].Text;
            lines.RemoveAt(0);
            return text;
        }

        internal void Update()
        {
            if (!CasterConfig.AutoRefSpeech.Value) ForgetQueued();
            if (stopRequested) StopLine();
            KeepPreparing();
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
            if (calls.Count > 0 || lines.Count > 0) StartLine(NextLine());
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
            if (preparingRender != null && preparingKey.Equals(key))
            {
                pendingRender = preparingRender;
                preparingRender = null;
                return;
            }
            pendingRender = renderer.Render(key.Text, key.Rate);
        }

        private void KeepPreparing()
        {
            if (preparingRender != null)
            {
                if (!preparingRender.IsCompleted) return;
                if (preparingRender.Status == TaskStatus.RanToCompletion && preparingRender.Result is RenderedLine rendered) Remember(preparingKey, rendered);
                preparingRender = null;
            }
            while (preparing.Count > 0)
            {
                var key = (Text: preparing.Dequeue(), Rate: CasterConfig.AutoRefVoiceRate.Value);
                bool rendering = pendingRender != null && pendingKey.Equals(key);
                if (cache.ContainsKey(key) || rendering) continue;
                preparingKey = key;
                preparingRender = renderer.Render(key.Text, key.Rate);
                return;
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
            MakeRoom();
            cache[key] = rendered;
            cacheOrder.Add(key);
        }

        private void MakeRoom()
        {
            while (cache.Count >= CacheLimit)
            {
                int oldest = cacheOrder.FindIndex(key => !pinned.Contains(key.Text));
                if (oldest < 0) return;
                cache.Remove(cacheOrder[oldest]);
                cacheOrder.RemoveAt(oldest);
            }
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

        private void StopLine()
        {
            stopRequested = false;
            pendingRender = null;
            FinishLine();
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
            ForgetQueued();
            pinned.Clear();
            base.OnDestroy();
        }
    }
}
