// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.AutoRef;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Player;
using Zetori.Replay.CameraPaths;
using Zetori.Replay.Playback;
using Zetori.Replay.Recording;
using Zetori.Replay.Storage;
using Zetori.Shared;
using Zetori.Shared.Importing;
using Zetori.UI.Toasts;
using UnityEngine;

namespace Zetori.Replay
{
    internal sealed class ReplaySession : ObjectComponent
    {
        private const string ClipPrefix = "Clip ";
        private const float ForgetInterval = 5f;
        private const float BufferMargin = ForgetInterval;

        private static readonly TimeSpan QuitSavePatience = TimeSpan.FromSeconds(30);

        private static ReplayRecorder? recorder;
        private static ReplayRecorder? buffer;
        private static float nextForget;
        private static ReplayPlayer? player;
        private static readonly ReplaySaveQueue saves = new ReplaySaveQueue(ReplayFile.Exists);
        private static Task<LoadedReplay>? loading;
        private static string? loadingName;
        private static string[] savedReplays = Array.Empty<string>();
        private static bool listDirty = true;
        private static readonly DiskChangeCheck replaysFolder = new DiskChangeCheck(() => DataFolders.Replays);

        internal static bool IsRecording => recorder != null;
        internal static bool IsBuffering => buffer != null;
        internal static bool IsCapturing => recorder != null || buffer != null;
        internal static bool IsReplaying => player != null;
        internal static bool IsSaving => saves.IsSaving;
        internal static bool IsLoading => loading != null;
        internal static string? LoadingName => loadingName;
        internal static FileImport<string> Importer { get; } = new FileImport<string>("Import Replay", "Zetori replays", ReplayFile.Extension, source => ReplayFile.Import(source, saves), Imported);
        internal static ReplayPlayer? Player => player;
        internal static bool CanPlay => !IsRecording && !IsReplaying && !IsLoading && !AutoRefController.IsRunning;
        internal static float RecordedSeconds => recorder?.Elapsed ?? 0f;
        internal static float MaxSeconds => ReplayRecorder.MaxDuration;
        internal static float ClipSeconds => CasterConfig.ClipLength.Value;
        internal static float BufferedSeconds => buffer != null ? Mathf.Min(buffer.Elapsed, ClipSeconds) : 0f;
        internal static string? LastSaved { get; private set; }
        internal static int LastMarker { get; private set; }

        internal static string[] SavedReplays
        {
            get
            {
                if (!listDirty && !replaysFolder.Changed()) return savedReplays;
                listDirty = false;
                savedReplays = ReplayFile.Names();
                return savedReplays;
            }
        }

        internal static void StartRecording()
        {
            if (IsRecording || IsReplaying || IsLoading) return;
            StopBuffer();
            recorder = new ReplayRecorder();
            LastMarker = 0;
            Log.Info("Replay recording started.");
            Toast.Show(ToastTopic.Recording, "Recording started", ToastKind.Recording);
        }

        internal static void RecordHandTap(VRRig rig, bool isLeftHand, int surface, float volume, bool isDownTap, bool overridesSound, string overrideClip) =>
            (recorder ?? buffer)?.RecordHandTap(rig, isLeftHand, surface, volume, isDownTap, overridesSound, overrideClip);

        internal static void StopRecording()
        {
            ReplayRecording? recording = FinishRecording();
            if (recording == null) return;
            QueueSave(recording, ReplayFile.NewName());
            Toast.Show(ToastTopic.Recording, "Recording stopped");
        }

        internal static void SaveClip()
        {
            ReplayRecorder? source = recorder ?? buffer;
            if (source == null) return;
            ReplayRecording? clip = null;
            try { clip = source.Snapshot(ClipSeconds); }
            catch (Exception e) { Log.Exception(e, "Copying the instant replay failed"); }
            if (clip == null || clip.Actors.Count == 0) return;
            QueueSave(clip, ClipPrefix + ReplayFile.NewName());
            Log.Info("Saving a replay clip.");
        }

        internal static void AddMarker()
        {
            ReplayRecorder? target = recorder ?? buffer;
            if (target == null) return;
            LastMarker = target.Mark();
            Toast.Show(ToastTopic.Recording, $"Marker {LastMarker} added");
        }

        internal static void RecordRefereeMark(int value)
        {
            recorder?.Record(ReplayEventKind.Referee, value);
            buffer?.Record(ReplayEventKind.Referee, value);
        }

        internal static void SaveSelection()
        {
            if (player == null || IsSaving || !player.Edit.CanSave || player.Edit.InReel) return;
            float from = player.Edit.Start;
            float to = player.Edit.End;
            ReplayRecording source = player.Recording;
            CameraPath path = player.Path.Slice(from, to);
            saves.Enqueue(ClipPrefix + ReplayFile.NewName(), name =>
            {
                ReplayRecording clip = source.Slice(from, to);
                if (clip.Actors.Count == 0) throw new InvalidDataException("No players were recorded in the selected range.");
                ReplayFile.Save(clip, name, saves.ReportProgress);
            }, path.IsEmpty ? null : name => CameraPathFile.Write(name, path, overwrite: false));
        }

        private static void QueueSave(ReplayRecording recording, string name) =>
            saves.Enqueue(name, target => ReplayFile.Save(recording, target, saves.ReportProgress));

        internal static void Play(string name)
        {
            if (!CanPlay || saves.Contains(name)) return;
            loadingName = name;
            loading = Task.Run(() => LoadedReplay.Load(name));
        }

        internal static bool Busy(string name) => saves.Contains(name)
            || string.Equals(name, loadingName, StringComparison.OrdinalIgnoreCase)
            || string.Equals(name, player?.Name, StringComparison.OrdinalIgnoreCase);

        internal static void Delete(string name)
        {
            if (Busy(name)) return;
            ReplayFile.Delete(name);
            listDirty = true;
        }

        internal static bool Rename(string name, string newName)
        {
            if (Busy(name) || Busy(newName)) return false;
            if (!ReplayFile.Rename(name, newName)) return false;
            listDirty = true;
            return true;
        }

        internal static void ExitReplay()
        {
            if (player == null) return;
            try { player.Dispose(); }
            catch (Exception e) { Log.Exception(e, "Leaving the replay failed"); }
            player = null;
            FrozenRigPatch.Thaw();
            ReplayScoreboard.RestoreLive();
            Toast.Show(ToastTopic.Replays, "Replay closed");
        }

        internal void Update()
        {
            PollSaving();
            PollLoading();
            if (player == null)
            {
                ReadCaptureKeys();
                return;
            }
            try
            {
                ReadKeys(player);
                player.Tick(Time.unscaledDeltaTime);
            }
            catch (Exception e) { Log.ExceptionOnce("replay-play", e, "Playing the replay failed"); }
            ReplayScoreboard.Refresh(player);
        }

        internal void LateUpdate()
        {
            if (recorder == null)
            {
                KeepBuffer();
                return;
            }
            try
            {
                recorder.Tick();
                if (recorder.Full) StopRecording();
            }
            catch (Exception e) { Log.ExceptionOnce("replay-record", e, "Recording the replay failed"); }
        }

        private static void ReadCaptureKeys()
        {
            if (CasterConfig.KeyPressed(CasterConfig.ClipKey)) SaveClip();
            if (CasterConfig.KeyPressed(CasterConfig.MarkerKey)) AddMarker();
        }

        private static void KeepBuffer()
        {
            if (!CasterConfig.InstantReplay.Value || player != null || loading != null)
            {
                StopBuffer();
                return;
            }
            if (buffer == null)
            {
                buffer = new ReplayRecorder();
                nextForget = Time.unscaledTime + ForgetInterval;
                LastMarker = 0;
            }
            try
            {
                buffer.Tick();
                if (Time.unscaledTime < nextForget) return;
                nextForget = Time.unscaledTime + ForgetInterval;
                buffer.ForgetOlderThan(CasterConfig.MaximumClipLength + BufferMargin);
            }
            catch (Exception e) { Log.ExceptionOnce("replay-buffer", e, "Keeping the instant replay failed"); }
        }

        private static void StopBuffer()
        {
            if (buffer == null) return;
            try { buffer.Finish(); }
            catch (Exception e) { Log.Exception(e, "Stopping the instant replay failed"); }
            buffer = null;
        }

        private static ReplayRecording? FinishRecording()
        {
            if (recorder == null) return null;
            ReplayRecording? recording = null;
            try { recording = recorder.Finish(); }
            catch (Exception e) { Log.Exception(e, "Finishing the replay recording failed"); }
            recorder = null;
            return recording;
        }

        private static void PollSaving(bool notify = true)
        {
            while (saves.TryTake(out string name, out Exception? error, out Exception? cameraError))
            {
                listDirty = true;
                bool clip = name.StartsWith(ClipPrefix, StringComparison.Ordinal);
                if (error != null)
                {
                    Log.Exception(error, $"Saving replay '{name}' failed");
                    if (notify) Toast.Show(ToastTopic.Recording, clip ? "Could not save the clip" : "Could not save the replay", ToastKind.Warning);
                }
                else if (cameraError != null)
                {
                    LastSaved = name;
                    Log.Exception(cameraError, $"Saved clip '{name}' but failed to save its camera path");
                    if (notify) Toast.Show(ToastTopic.Recording, "Clip saved without its camera path", ToastKind.Warning);
                }
                else
                {
                    Log.Info($"Saved replay '{name}'.");
                    LastSaved = name;
                    if (notify) Toast.Show(ToastTopic.Recording, clip ? "Clip saved" : "Replay saved", ToastKind.Success);
                }
            }
        }

        private static string Imported(string name)
        {
            listDirty = true;
            return $"replay '{name}'";
        }

        private static void PollLoading()
        {
            if (loading == null || !loading.IsCompleted) return;
            Task<LoadedReplay> finished = loading;
            string? name = loadingName;
            loading = null;
            loadingName = null;
            if (finished.IsFaulted)
            {
                Log.Exception(finished.Exception!.GetBaseException(), $"Loading replay '{name}' failed");
                ReportLoadFailure(name);
                return;
            }
            if (IsRecording || IsReplaying || AutoRefController.IsRunning) return;
            try
            {
                player = new ReplayPlayer(finished.Result);
                Toast.Show(ToastTopic.Replays, $"Replay loaded: {name}", ToastKind.Success);
            }
            catch (Exception e)
            {
                Log.Exception(e, $"Starting replay '{name}' failed");
                ReportLoadFailure(name);
            }
        }

        private static void ReportLoadFailure(string? name) =>
            Toast.Show(ToastTopic.Replays, $"Could not load replay {name}", ToastKind.Warning);

        private static void ReadKeys(ReplayPlayer replay)
        {
            if (CasterConfig.KeyPressed(CasterConfig.ReplayPauseKey)) replay.TogglePlaying();
            if (CasterConfig.KeyPressed(CasterConfig.FrameBackKey)) replay.StepFrame(-1);
            else if (CasterConfig.KeyPressed(CasterConfig.FrameForwardKey)) replay.StepFrame(1);
            if (SpectatorKeys.TryRead(out int otherIndex))
            {
                if (otherIndex == SpectatorKeys.LocalPlayerKey) replay.SpectateLocal();
                else replay.SpectateOther(otherIndex);
            }
            if (CasterConfig.KeyPressed(CasterConfig.NextPlayerKey)) replay.SpectateNext(1);
            else if (CasterConfig.KeyPressed(CasterConfig.PreviousPlayerKey)) replay.SpectateNext(-1);
        }

        protected override void OnShutdown()
        {
            ExitReplay();
            StopRecording();
            StopBuffer();
            if (!saves.Wait(QuitSavePatience)) Log.Warning("Saving the replay stopped making progress and was abandoned on quitting.");
            PollSaving(notify: false);
        }
    }
}
