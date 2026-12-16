// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using UnityEngine;
using Zetori.Base;
using Zetori.Base.Config;
using Zetori.Shared.Assets;
using Zetori.UI;
using Zetori.UI.Loading;

namespace Zetori.Music
{
    internal sealed class WindowsMusic : ObjectComponent
    {
        private const float RefreshSeconds = 1f;
        private const string Unavailable = "Windows media unavailable";
        private const string Waiting = "Waiting for media";
        private static string? requested;
        private static string? mixer;
        private MediaBridge? bridge;
        private Task<MediaState>? pending;
        private float nextPoll;
        private float rejectedUntil;
        private bool unavailable;

        internal static MediaState Current { get; private set; } = new MediaState();

        internal static Texture2D? Cover { get; private set; }

        internal static string Title { get; private set; } = Waiting;

        internal static string Artist { get; private set; } = string.Empty;

        internal static string Timeline { get; private set; } = string.Empty;

        internal static string Volume { get; private set; } = string.Empty;

        internal static string Notice { get; private set; } = string.Empty;

        internal static bool Ready => Current.Active && requested == null;

        internal static int MixerIndex => mixer == null ? 0 : Current.Outputs.IndexOf(mixer);

        internal static void SelectMixer(int index)
        {
            if (index < 0 || index >= Current.Outputs.Count) return;
            mixer = index == 0 ? null : Current.Outputs[index];
            requested = "Read";
        }

        internal static void Previous() => Request(Current.Previous ? "Previous" : null);

        internal static void Next() => Request(Current.Next ? "Next" : null);

        internal static void Toggle() => Request(Current.PlayCommand);

        internal static void Softer() => Request(Current.Volume >= 0 ? "Softer" : null);

        internal static void Louder() => Request(Current.Volume >= 0 ? "Louder" : null);

        private static void Request(string? command)
        {
            if (CasterConfig.MusicEnabled.Value && Ready) requested = command;
        }

        protected override void Awake()
        {
            base.Awake();
            WatchSetting(CasterConfig.MusicEnabled, ResetSession);
        }

        internal void Update()
        {
            if (!CasterConfig.MusicEnabled.Value || LoadingScreen.Showing || unavailable) return;
            float now = Time.unscaledTime;
            if (pending != null)
            {
                if (!pending.IsCompleted) return;
                Complete(pending, now);
                pending = null;
                nextPoll = now + RefreshSeconds;
            }
            if (requested == null && now < nextPoll) return;
            string command = requested ?? "Read";
            requested = null;
            pending = Poll(bridge ??= new MediaBridge(), command, Current.App, mixer);
        }

        private static Task<MediaState> Poll(MediaBridge worker, string command, string app, string? output) =>
            Task.Run(() => worker.Read(command, app, output));

        private void Complete(Task<MediaState> task, float now)
        {
            if (task.IsFaulted)
            {
                Log.ExceptionOnce("music", task.Exception!.GetBaseException(), "Reading Windows media failed");
                ResetSession();
                unavailable = true;
                Title = Unavailable;
                Notice = "Toggle Windows Media to retry.";
                return;
            }
            MediaState state = task.Result;
            if (state.App != Current.App)
            {
                requested = null;
                mixer = null;
            }
            Current = state;
            if (!state.Active || state.CoverChanged) SetCover(state.Cover);
            state.Cover = null;
            if (state.Active && !state.Accepted) rejectedUntil = now + 2f;
            Notice = state.Active && now < rejectedUntil ? "Player declined the command." : string.Empty;
            Title = !state.Active ? state.Failed ? Unavailable : Waiting
                : state.Title.Length == 0 ? "Untitled" : MediaState.Caption(state.Title, 28);
            Artist = MediaState.Caption(state.Artist, 28);
            Timeline = state.HasDuration ? DisplayFormat.Clock(state.Seconds) + " / " + DisplayFormat.Clock((float)state.Duration) : string.Empty;
            Volume = state.Volume < 0 ? "No app volume" : "App " + state.Volume + "%";
        }

        private static void SetCover(byte[]? data)
        {
            if (Cover != null) Destroy(Cover);
            Cover = null;
            if (data == null || data.Length == 0) return;
            try { Cover = ImageDecoder.Decode("Zetori Cover", data); }
            catch (Exception e) { Log.ExceptionOnce("media-art", e, "Reading cover art failed"); }
        }

        private void ResetSession()
        {
            bridge?.Dispose();
            bridge = null;
            if (pending != null) _ = pending.ContinueWith(t => { _ = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
            pending = null;
            requested = null;
            mixer = null;
            unavailable = false;
            nextPoll = rejectedUntil = 0f;
            Current = new MediaState();
            Title = Waiting;
            Notice = Artist = Timeline = Volume = string.Empty;
            SetCover(null);
        }

        protected override void OnShutdown() => ResetSession();
    }
}
