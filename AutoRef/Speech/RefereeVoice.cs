// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Photon.Voice;
using Photon.Voice.Unity;
using POpusCodec.Enums;
using UnityEngine;
using Zetori.AutoRef.Rules;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Player.Local;

namespace Zetori.AutoRef.Speech
{
    internal sealed class RefereeVoice : ObjectComponent
    {
        private const int CacheLimit = 64;
        private const float Tail = 0.3f;
        private const int SafeBitrate = 20000;
        private const SamplingRate SafeSamplingRate = SamplingRate.Sampling16000;
        private const string ClipName = "AutoRef Call";
        private const string RecorderLogKey = "autoref-recorder";
        private const string RestoreLogKey = "autoref-recorder-restore";
        private const string PlaybackLogKey = "autoref-playback";

        private static readonly Queue<string> calls = new Queue<string>();
        private static readonly List<(string Text, bool Directing)> lines = new List<(string Text, bool Directing)>();
        private static readonly Queue<string> preparing = new Queue<string>();
        private static readonly HashSet<string> pinned = new HashSet<string>(StringComparer.Ordinal);
        private static string? cue;
        private static bool busy;
        private static bool stopRequested;
        private static bool holdingMicrophone;
        private static RefereeVoice? instance;
        private static bool listening;
        private static bool mutedForListening;

        private readonly SpeechRenderer renderer = new SpeechRenderer();
        private readonly Dictionary<(string Text, VoiceStyle Style), RenderedLine> cache = new Dictionary<(string Text, VoiceStyle Style), RenderedLine>();
        private readonly List<(string Text, VoiceStyle Style)> cacheOrder = new List<(string Text, VoiceStyle Style)>();
        private Task<RenderedLine?>? pendingRender;
        private (string Text, VoiceStyle Style) pendingKey;
        private Task<RenderedLine?>? preparingRender;
        private (string Text, VoiceStyle Style) preparingKey;
        private AudioClip? playingClip;
        private AudioSource? fallbackSource;
        private readonly RefereeFeed feed = new RefereeFeed();
        private (Recorder Recorder, Recorder.InputSourceType SourceType, Func<IAudioDesc> InputFactory, SamplingRate SamplingRate, int Bitrate)? savedRecorder;
        private bool lineActive;
        private float lineEndsAt;

        internal static bool Speaking => busy || cue != null || calls.Count > 0 || lines.Count > 0;

        internal static bool Listening => listening;

        internal static bool HasPriority => Speaking || Listening;

        internal static bool SendsFeed(Recorder recorder) =>
            instance != null && recorder.SourceType == Recorder.InputSourceType.Factory && recorder.InputFactory == (Func<IAudioDesc>)instance.OpenFeed;

        internal static VoiceStyle CurrentStyle => new VoiceStyle(
            CasterConfig.AutoRefVoice.Value, CasterConfig.AutoRefVoiceRate.Value, CasterConfig.AutoRefVoicePitch.Value, CasterConfig.AutoRefVoiceEffect.Value);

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

        internal static void Cue(string line)
        {
            if (!Accepts(line)) return;
            lines.RemoveAll(queued => queued.Directing);
            cue = line;
        }

        internal static void Withdraw(string line) => lines.RemoveAll(queued => queued.Directing && queued.Text == line);

        internal static void Prepare(string line)
        {
            if (!Accepts(line)) return;
            pinned.Add(line);
            preparing.Enqueue(line);
        }

        internal static void Unpin() => pinned.Clear();

        internal static void HoldMicrophone(bool hold) => holdingMicrophone = hold;

        internal static bool MutedForListening => mutedForListening;

        internal static bool MuteForListening()
        {
            if (instance == null || !instance.TrySendOnlyFeed()) return false;
            listening = true;
            mutedForListening = true;
            return true;
        }

        internal static void ReleaseListeningMute()
        {
            listening = false;
            mutedForListening = false;
        }

        internal static void Clear()
        {
            ForgetQueued();
            stopRequested = true;
        }

        private static bool Accepts(string line) => !string.IsNullOrWhiteSpace(line);

        private static void ForgetQueued()
        {
            cue = null;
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

        protected override void Awake()
        {
            instance = this;
            base.Awake();
        }

        internal void Update()
        {
            if (mutedForListening) mutedForListening = TrySendOnlyFeed();
            if (stopRequested) StopLine();
            KeepPreparing();
            if (cue != null) Interrupt();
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
            else if (!holdingMicrophone && !listening) RestoreRecorder();
        }

        private void Interrupt()
        {
            string text = cue!;
            cue = null;
            pendingRender = null;
            FinishLine();
            StartLine(text);
        }

        private void StartLine(string text)
        {
            var key = (Text: text, Style: CurrentStyle);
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
            pendingRender = renderer.Render(key.Text, key.Style);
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
                var key = (Text: preparing.Dequeue(), Style: CurrentStyle);
                bool rendering = pendingRender != null && pendingKey.Equals(key);
                if (cache.ContainsKey(key) || rendering) continue;
                preparingKey = key;
                preparingRender = renderer.Render(key.Text, key.Style);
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

        private void Remember((string Text, VoiceStyle Style) key, RenderedLine rendered)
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
                int oldest = cacheOrder.FindIndex(key => !pinned.Contains(key.Text) || key.Style != CurrentStyle);
                if (oldest < 0) return;
                cache.Remove(cacheOrder[oldest]);
                cacheOrder.RemoveAt(oldest);
            }
        }

        private void Play(RenderedLine rendered)
        {
            float[] samples;
            try { samples = VoiceResampler.ToMono(rendered.Samples, rendered.SampleRate, rendered.Channels, Mathf.Clamp01(CasterConfig.AutoRefVolume.Value)); }
            catch (Exception e)
            {
                Log.ExceptionOnce(PlaybackLogKey, e, "Building the AutoRef call's audio failed");
                busy = false;
                return;
            }
            bool opening = savedRecorder == null;
            bool sending = TryUseRecorder();
            if (sending && opening) samples = VoicePadding.Pad(samples, VoiceResampler.OutputRate, 1);
            lineActive = true;
            lineEndsAt = Time.unscaledTime + (float)samples.Length / VoiceResampler.OutputRate + Tail;
            if (sending) feed.Play(samples);
            else PlayLocally(samples);
        }

        private bool TrySendOnlyFeed() => TryUseRecorder() && savedRecorder is { } held && held.Recorder.InputFactory == (Func<IAudioDesc>)OpenFeed;

        private bool TryUseRecorder()
        {
            Recorder? recorder = GorillaTagger.Instance != null ? GorillaTagger.Instance.myRecorder : null;
            if (recorder == null)
            {
                Log.WarningOnce(RecorderLogKey, "AutoRef found no voice recorder; its calls play only on this computer.");
                return false;
            }
            if (savedRecorder is { } held && held.Recorder == recorder && recorder.SourceType == Recorder.InputSourceType.Factory) return true;
            try
            {
                savedRecorder = (recorder, recorder.SourceType, recorder.InputFactory, recorder.SamplingRate, recorder.Bitrate);
                recorder.InputFactory = OpenFeed;
                recorder.SourceType = Recorder.InputSourceType.Factory;
                recorder.SamplingRate = SafeSamplingRate;
                if (recorder.Bitrate > SafeBitrate) recorder.Bitrate = SafeBitrate;
                LocalPlayerManager.HoldOpenMic(this, true);
                recorder.RestartRecording(true);
                return true;
            }
            catch (Exception e)
            {
                Log.ExceptionOnce(RecorderLogKey, e, "Sending an AutoRef call through the microphone failed; its calls play only on this computer");
                if (!listening) RestoreRecorder();
                return false;
            }
        }

        private IAudioDesc OpenFeed()
        {
            feed.Restart();
            return feed;
        }

        private void PlayLocally(float[] samples)
        {
            try
            {
                int position = 0;
                AudioClip clip = AudioClip.Create(
                    ClipName, samples.Length, 1, VoiceResampler.OutputRate, false,
                    data =>
                    {
                        int count = Mathf.Clamp(samples.Length - position, 0, data.Length);
                        Array.Copy(samples, position, data, 0, count);
                        Array.Clear(data, count, data.Length - count);
                        position += count;
                    },
                    newPosition => position = newPosition);
                playingClip = clip;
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
            feed.Silence();
            FinishLine();
        }

        private void FinishLine()
        {
            ReleaseClip();
            lineActive = false;
            busy = false;
        }

        private void RestoreRecorder()
        {
            var saved = savedRecorder;
            savedRecorder = null;
            LocalPlayerManager.HoldOpenMic(this, false);
            if (saved == null) return;
            var (recorder, sourceType, inputFactory, samplingRate, bitrate) = saved.Value;
            if (recorder == null) return;
            try
            {
                recorder.SourceType = sourceType;
                recorder.InputFactory = inputFactory;
                recorder.SamplingRate = samplingRate;
                recorder.Bitrate = bitrate;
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
            RestoreRecorder();
            ForgetQueued();
            pinned.Clear();
            holdingMicrophone = false;
            ReleaseListeningMute();
            instance = null;
            base.OnDestroy();
        }
    }
}
