// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using UnityEngine.Networking;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Mic.Soundboard;
using Zetori.Shared;
using Zetori.Shared.Audio;

namespace Zetori.SoundPacks
{
    internal sealed class SoundPackPlayer : ObjectComponent
    {
        private const float PreviewVolume = 0.25f;
        private const float MaxEffectSeconds = 5f;
        private const float MaxLoopSeconds = 60f;
        private const string DefaultStatus = "Using original sounds.";

        private static SoundPackPlayer? instance;
        private readonly Dictionary<PackCue, AudioClip> clips = new Dictionary<PackCue, AudioClip>();
        private readonly Queue<(PackCue Cue, string File)> pending = new Queue<(PackCue, string)>();
        private UnityWebRequest? request;
        private AudioSource? preview;
        private PackCue[] previewCues = Array.Empty<PackCue>();
        private int skipped;

        internal static string[] Names { get; private set; } = { SoundPackFiles.Original, SoundPackFiles.Arcade };

        internal static int Selection { get; private set; }

        internal static string Status { get; private set; } = DefaultStatus;

        internal static string[] PreviewNames { get; private set; } = Array.Empty<string>();

        internal static bool Previewing => instance != null && instance.preview != null && instance.preview.isPlaying;

        internal static AudioClip? Clip(PackCue cue) => instance != null && instance.clips.TryGetValue(cue, out AudioClip clip) && clip != null ? clip : null;

        internal static void Reload()
        {
            if (instance != null) instance.Load();
        }

        internal static void StopPreview()
        {
            if (instance != null && instance.preview != null) instance.preview.Stop();
        }

        internal static void Preview(int index)
        {
            if (instance == null || index < 0 || index >= instance.previewCues.Length) return;
            AudioClip? clip = Clip(instance.previewCues[index]);
            if (clip == null) return;
            if (instance.preview == null)
            {
                instance.preview = instance.gameObject.AddComponent<AudioSource>();
                instance.preview.playOnAwake = false;
                instance.preview.spatialBlend = 0f;
            }
            instance.preview.Stop();
            instance.preview.PlayOneShot(clip, PreviewVolume);
        }

        protected override void Awake()
        {
            base.Awake();
            instance = this;
            WatchSetting(CasterConfig.SoundPack, Load);
            Load();
        }

        private void Load()
        {
            Clear();
            try
            {
                Names = SoundPackFiles.Discover(DataFolders.SoundPacks);
                Selection = SoundPackFiles.Selection(Names, CasterConfig.SoundPack.Value);
                if (Selection < 0)
                {
                    Status = "Pack missing. Using original sounds.";
                    return;
                }
                if (Selection == 0) return;
                if (Names[Selection] == SoundPackFiles.Arcade) CreateArcade();
                else
                    foreach (var entry in SoundPackFiles.Read(DataFolders.SoundPacks, Names[Selection])) pending.Enqueue(entry);
                Next();
            }
            catch (Exception e)
            {
                Clear();
                Status = "Could not open sound pack.";
                Log.Exception(e, "Opening sound pack failed");
            }
        }

        private void CreateArcade()
        {
            foreach (PackCue cue in Enum.GetValues(typeof(PackCue)))
            {
                float[] samples = ArcadeSounds.Create(cue);
                if (samples.Length == 0) continue;
                var reader = new SampleReader(samples);
                clips.Add(cue, AudioClip.Create($"Zetori Arcade {cue}", samples.Length, 1, ArcadeSounds.SampleRate, false, reader.Read, reader.Seek));
            }
        }

        private void Next()
        {
            while (pending.Count > 0)
            {
                var (cue, file) = pending.Peek();
                try
                {
                    long length = new FileInfo(file).Length;
                    if (length <= 0 || length > SoundPackFiles.MaxFileBytes) throw new InvalidDataException("Empty file or larger than 8 MiB.");
                    request = UnityWebRequestMultimedia.GetAudioClip(SoundFileUrl.Of(file), AudioFormat(file));
                    request.SendWebRequest();
                    Status = $"Loading {DisplayNames.Humanize(cue.ToString())}...";
                    return;
                }
                catch (Exception e)
                {
                    request?.Dispose();
                    request = null;
                    pending.Dequeue();
                    Skip(file, e);
                }
            }
            previewCues = clips.Keys.OrderBy(cue => cue).ToArray();
            PreviewNames = previewCues.Select(cue => DisplayNames.Humanize(cue.ToString())).ToArray();
            Status = clips.Count == 0 ? "No playable files. Using original sounds." : $"Local effects loaded: {clips.Count}";
            if (skipped > 0) Status += $" ({skipped} skipped)";
        }

        private static AudioType AudioFormat(string file) => Path.GetExtension(file).ToLowerInvariant() switch
        {
            ".wav" => AudioType.WAV,
            ".mp3" => AudioType.MPEG,
            _ => AudioType.OGGVORBIS
        };

        internal void Update()
        {
            if (request == null || !request.isDone) return;
            var (cue, file) = pending.Dequeue();
            AudioClip? clip = null;
            try
            {
                if (request.result != UnityWebRequest.Result.Success) throw new InvalidDataException(request.error);
                clip = DownloadHandlerAudioClip.GetContent(request);
                float limit = cue is PackCue.Rain or PackCue.Lava ? MaxLoopSeconds : MaxEffectSeconds;
                if (clip == null || clip.loadState == AudioDataLoadState.Failed || clip.samples == 0 || clip.length > limit)
                    throw new InvalidDataException($"Unreadable audio or longer than {limit} seconds.");
                clips.Add(cue, clip);
            }
            catch (Exception e)
            {
                if (clip != null) Destroy(clip);
                Skip(file, e);
            }
            finally
            {
                request.Dispose();
                request = null;
            }
            Next();
        }

        private void Skip(string file, Exception error)
        {
            skipped++;
            Log.Exception(error, $"Skipping sound pack file '{file}'");
        }

        private void Clear()
        {
            StopPreview();
            if (request != null)
            {
                request.Abort();
                request.Dispose();
                request = null;
            }
            pending.Clear();
            SoundPackLoops.Restore();
            foreach (AudioClip clip in clips.Values)
                if (clip != null) Destroy(clip);
            clips.Clear();
            previewCues = Array.Empty<PackCue>();
            PreviewNames = Array.Empty<string>();
            skipped = 0;
            Status = DefaultStatus;
        }

        protected override void OnShutdown()
        {
            Clear();
            if (preview != null) Destroy(preview);
            if (instance == this) instance = null;
        }
    }
}
