// Copyright (c) 2026 Zetori contributors
// SPDX-License-Identifier: LicenseRef-Zetori-Source-Available
// Unauthorized use, modification, or distribution is prohibited. See LICENSE.

using Zetori.Base.Config;
using Zetori.GameCamera;
using Zetori.GameCamera.Vr;
using Zetori.Replay;
using Zetori.Replay.Timeline;
using UnityEngine;

namespace Zetori.UI.Toasts
{
    internal sealed class ToastFeed : IDisposable
    {
        internal const float Height = ToastRenderer.Height;

        private readonly ToastQueue queue = new ToastQueue();
        private readonly ToastRenderer renderer = new ToastRenderer(DesktopHost.Instance);

        internal IReadOnlyList<ToastEntry> Entries => queue.Entries;

        internal static bool ScreenMatchesHeadset => CasterConfig.ToastScreenMatchesHeadset.Value && CameraManager.FilmsVrFirstPerson;

        internal void Add(string message, ToastKind kind, float minimumSeconds = 0f) =>
            queue.Add(message, kind, Mathf.Max(CasterConfig.ToastSeconds.Value, minimumSeconds), CasterConfig.ToastLimit.Value);

        internal void Tick(float deltaTime) => queue.Tick(deltaTime);

        internal bool Contains(Vector2 screenPosition) =>
            Entries.Count > 0 && !ScreenMatchesHeadset && renderer.Contains(screenPosition);

        internal void Draw()
        {
            if (Entries.Count == 0 || ScreenMatchesHeadset) return;
            renderer.Scale = CasterConfig.ToastScale.Value;
            renderer.Corner = CasterConfig.ToastPosition.Value;
            renderer.PauseOnHover = !VrCameraRig.HeadsetActive;
            renderer.TopInset = TimelineInset(true);
            renderer.BottomInset = TimelineInset(false);
            renderer.Draw(queue);
        }

        private static float TimelineInset(bool top) =>
            ReplaySession.IsReplaying && ReplayTimeline.DockedTop == top && CoreUI.TimelineVisible ? ReplayTimeline.Reserved : 0f;

        public void Dispose() => renderer.Dispose();
    }
}
